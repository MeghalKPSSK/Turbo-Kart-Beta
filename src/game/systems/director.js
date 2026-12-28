import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { clone as cloneSkeleton } from 'three/examples/jsm/utils/SkeletonUtils.js';
import { once } from '../effects/cityLook.js';
import { lookFor, paintRacer, prepareRacer } from '../effects/racerPaint.js';

// Stages the story in the race scene itself: the grid, the crowd, the machines and the people
// standing by them. Each spoken line names a shot; the director sets the camera and lens for
// it and moves the cast. Everyone keeps their helmet on, so a performance is posture, gesture
// and where the head turns.

const HEAD = 1.66;
const STAGE_S = 9;              // where the cast stands, metres past the line
const ease = (t) => t * t * (3 - 2 * t);

const BASE = import.meta.env.BASE_URL || '/';
const load = (key, file) => once(key, () => new GLTFLoader().loadAsync(`${BASE}models/kit/${file}`).then((gltf) => prepareRacer(gltf.scene)));
export const loadFigure = () => load('figure', 'racer.glb');        // for close-ups in the story
export const loadRider = () => load('rider', 'rider.glb');          // the same person, lighter, for races

// How each person stands when they are not talking: [upper arm forward, out, forearm bend] for
// the left and right arm, and how far the weight sits over one leg.
const STANCES = {
    easy: { L: [0.06, 0.02, 0.28], R: [0.02, 0.03, 0.22], weight: 0.05 },
    hip: { L: [-0.28, 0.62, 1.5], R: [0.05, 0.02, 0.3], weight: -0.09 },
    square: { L: [0.1, 0.14, 0.42], R: [0.1, 0.14, 0.42], weight: 0 },
    proud: { L: [-0.3, 0.6, 1.5], R: [-0.3, 0.6, 1.5], weight: 0.03 }
};
const MANNER = { juniper: 'hip', rex: 'square', ivy: 'easy', niko: 'proud', mara: 'easy', brass: 'square', sable: 'easy', kade: 'hip' };

const CHIEFS = {
    dell: { paint: 0xb5531f, stance: 'hip', build: 1.13, height: 0.985 },
    wren: { paint: 0x1f7a6a, stance: 'easy', build: 0.95, height: 0.955 }
};

const _q = new THREE.Quaternion();
const _e = new THREE.Euler();

class Actor {
    constructor(source, paint, scene, { who = null, stance = 'easy', build = 1, height = 1, crew = false } = {}) {
        const figure = cloneSkeleton(source);
        this.stance = STANCES[stance];
        this.materials = [];
        const made = new Map();
        const look = lookFor(who);
        const dress = (material) => {
            if (made.has(material)) return made.get(material);
            const own = paintRacer(material, paint, look);
            this.materials.push(own);
            made.set(material, own);
            return own;
        };
        this.root = new THREE.Group();
        this.root.add(figure);
        this.root.updateMatrixWorld(true);
        // Each bone's rest pose, so poses can be written in the figure's own axes (x left,
        // y up, z forward) whatever way the exporter turned the bones.
        this.bones = {};
        figure.traverse((child) => {
            if (child.isBone) {
                const parent = child.parent.getWorldQuaternion(new THREE.Quaternion());
                this.bones[child.name] = { bone: child, rest: child.quaternion.clone(), parent, back: parent.clone().invert(), now: new THREE.Vector3() };
            }
            if (!child.isMesh) return;
            // Two heads: a race helmet, or a crew chief's pit helmet, goggles and radio.
            if (/^Crew/.test(child.name) !== crew && !/Body/.test(child.name)) { child.visible = false; return; }
            child.castShadow = true;
            child.receiveShadow = true;
            child.frustumCulled = false;
            child.material = Array.isArray(child.material) ? child.material.map(dress) : dress(child.material);
        });
        figure.scale.set(build, height, build);
        scene.add(this.root);
        this.visible(false);
        this.seed = Math.random() * 100;
        this.talk = 0;
    }

    visible(on) { this.root.visible = on; }

    stand(position, facing) {
        this.root.position.copy(position);
        this.root.rotation.y = Math.atan2(facing.x, facing.z);
        this.visible(true);
    }

    // Eases a bone toward a turn about the figure's axes.
    turn(name, x, y, z, k) {
        const item = this.bones[name];
        if (!item) return;
        item.now.x += (x - item.now.x) * k;
        item.now.y += (y - item.now.y) * k;
        item.now.z += (z - item.now.z) * k;
        _q.setFromEuler(_e.set(item.now.x, item.now.y, item.now.z, 'YXZ'));
        item.bone.quaternion.copy(item.back).multiply(_q).multiply(item.parent).multiply(item.rest);
    }

    update(dt, time, talking, lookAt) {
        this.talk += ((talking ? 1 : 0) - this.talk) * Math.min(1, dt * 4);
        const t = time + this.seed;
        const speak = this.talk;
        // An uneven, speech-like rhythm for the head, and slower phrases for the hands.
        const beat = Math.sin(t * 5.3) * 0.5 + Math.sin(t * 8.1) * 0.3 + Math.sin(t * 3.1) * 0.4;
        const phrase = Math.sin(t * 0.83);
        const breath = Math.sin(t * 1.55);
        const k = this.settled ? Math.min(1, dt * 6) : 1;
        this.settled = true;
        let yaw = 0;
        if (lookAt) {
            const to = Math.atan2(lookAt.x - this.root.position.x, lookAt.z - this.root.position.z) - this.root.rotation.y;
            yaw = THREE.MathUtils.clamp(Math.atan2(Math.sin(to), Math.cos(to)), -1.1, 1.1);
        }
        const lean = this.stance.weight + Math.sin(t * 0.31) * 0.018;
        this.turn('Hips', 0, Math.sin(t * 0.21) * 0.04, 0, k);
        this.turn('Spine', 0.015 + speak * 0.03, yaw * 0.15, lean * 0.5, k);
        this.turn('Chest', -0.02 - breath * 0.012 + beat * 0.012 * speak, yaw * 0.2 + phrase * 0.06 * speak, -lean * 0.7, k);
        this.turn('Neck', 0.04, yaw * 0.25, 0, k);
        this.turn('Head', 0.02 + beat * 0.06 * speak + Math.sin(t * 0.7) * 0.02, yaw * 0.4 + Math.sin(t * 0.43) * 0.05 + beat * 0.04 * speak, Math.sin(t * 1.3) * 0.03 * (0.4 + speak) - lean * 0.4, k);
        this.turn('Thigh_L', -0.02, 0.1, 0.03, k);
        this.turn('Thigh_R', 0.03, -0.12, -0.035, k);
        this.turn('Shin_L', 0.03, 0, 0, k);
        for (const [side, sign] of [['L', 1], ['R', -1]]) {
            const [forward, out, bend] = this.stance[side];
            // One hand does most of the talking; at the end of a phrase, both open.
            const lead = Math.max(0, Math.sin(t * 0.9 + (sign > 0 ? 0 : 2.3))) ** 0.7;
            const lift = speak * lead;
            const chop = beat * 0.16 * lift;
            const f = THREE.MathUtils.lerp(forward, 0.42, lift);
            const o = THREE.MathUtils.lerp(out, 0.16, lift);
            const b = THREE.MathUtils.lerp(bend, 1.35, lift) + chop;
            this.turn(`UpperArm_${side}`, -f, -sign * 0.25 * lift, sign * (o - 0.13 + breath * 0.008), k);
            // A hand on the hip folds inward; a talking hand comes up in front.
            const fold = out > 0.4 ? 1 - lift : 0;
            this.turn(`ForeArm_${side}`, -b * (1 - fold * 0.55), 0, -sign * fold * 1.15, k);
            this.turn(`Hand_${side}`, -0.1 - chop * 0.8, sign * 0.5 * lift, -sign * (0.12 + fold * 0.3), k);
        }
    }

    dispose(scene) {
        scene.remove(this.root);
        for (const material of this.materials) material.dispose();
    }
}

export class Director {
    // cast: [{ who, paint }] in order of importance; the first is the rival, `player` the paint of the player.
    constructor({ scene, camera, model, figure, player, cast, mentor = 'dell', film, light }) {
        Object.assign(this, { scene, camera, model, film, light, mentor });
        this.actors = new Map();
        for (const member of cast) this.actors.set(member.who, new Actor(figure, member.paint, scene, { who: member.who, stance: MANNER[member.who], build: ['brass', 'rex'].includes(member.who) ? 1.1 : 1 }));
        this.playerActor = new Actor(figure, player, scene);
        // The crew chief, in team overalls and a pit helmet.
        const chief = CHIEFS[mentor] || CHIEFS.dell;
        this.chief = new Actor(figure, chief.paint, scene, { who: mentor, crew: true, ...chief });
        this.rivals = cast.map((member) => member.who);
        this.time = 0;
        this.shotTime = 0;
        this.active = false;
        this.look = new THREE.Vector3();
        this.v = new THREE.Vector3();
    }

    frame(s, lane = 0) {
        const p = this.model.roadPoint(s, lane, {});
        return { at: new THREE.Vector3(p.x, p.y, p.z), forward: new THREE.Vector3(p.tx, 0, p.tz).normalize(), left: new THREE.Vector3(p.lx, 0, p.lz).normalize() };
    }

    begin({ playerRacer, rivalRacer }) {
        this.active = true;
        this.playerRacer = playerRacer;
        this.rivalRacer = rivalRacer || playerRacer;
        const stage = this.frame(STAGE_S);
        this.stage = stage;
        this.playerSpot = stage.at.clone().addScaledVector(stage.left, -0.75);
        this.rivalSpot = stage.at.clone().addScaledVector(stage.left, 0.75);
        this.playerActor.stand(this.playerSpot, stage.left);
        this.lastRival = null;
        // The chief waits beside the player's machine, just ahead of the front wheel.
        const ahead = playerRacer.vehicle.forward;
        this.chiefFacing = new THREE.Vector3(ahead.x, 0, ahead.z).normalize();
        this.chiefSide = new THREE.Vector3(this.chiefFacing.z, 0, -this.chiefFacing.x);
        const reach = playerRacer.info.type === 'BIKE' ? 0.95 : 1.55;
        this.chiefSpot = new THREE.Vector3(playerRacer.pos.x, playerRacer.pos.y, playerRacer.pos.z).addScaledVector(this.chiefSide, reach).addScaledVector(this.chiefFacing, 0.9);
        const road = this.model.project(this.chiefSpot.x, this.chiefSpot.z, -1, {});
        if (road) this.chiefSpot.y = road.y;
    }

    // Moves to the shot for a line. `who` speaks it.
    cut(shot, who, seconds) {
        this.shot = shot;
        this.who = who;
        this.shotTime = 0;
        this.length = Math.max(2.5, seconds);
        this.flip = Math.random() < 0.5 ? -1 : 1;
        if (this.actors.has(who)) this.lastRival = who;
        const shown = this.lastRival || this.rivals[0];
        for (const [name, actor] of this.actors) {
            if (name === shown && ['face', 'faceplayer', 'two', 'rival'].includes(shot)) actor.stand(this.rivalSpot, this.stage.left.clone().negate());
            else actor.visible(false);
        }
        const talking = this.actors.has(shown);
        // The crew chief is there in person until a rival walks up; after that, a voice on the radio.
        const chief = who === this.mentor && !this.lastRival;
        if (chief && (shot === 'player' || shot === 'low')) this.shot = 'chief';
        if (chief && (shot === 'faceplayer' || shot === 'two')) this.shot = shot === 'two' ? 'two' : 'face';
        shot = this.shot;
        this.facing = chief && (shot === 'face' || shot === 'two') ? this.chief : this.actors.get(shown);
        if (chief && this.facing === this.chief) {
            for (const actor of this.actors.values()) actor.visible(false);
            this.chief.stand(this.rivalSpot, this.stage.left.clone().negate());
        } else if (shot === 'chief') this.chief.stand(this.chiefSpot, this.chiefSide.clone().multiplyScalar(0.55).addScaledVector(this.chiefFacing, 0.8));
        else this.chief.visible(false);
        this.playerActor.visible(['face', 'faceplayer', 'two'].includes(shot));
        // Over-the-shoulder shots need somebody to look at.
        if (shot === 'face' && !talking && !chief) this.shot = 'player';
        if (shot === 'rival' && this.rivalRacer === this.playerRacer) this.shot = talking ? 'two' : 'orbit';
        this.film?.cut();
    }

    // The nearest edge of the machine to where the camera wants to be.
    around(racer, angle, distance, height, target = 0.6) {
        const forward = racer.vehicle.forward;
        const yaw = Math.atan2(forward.x, forward.z) + angle;
        this.camera.position.set(racer.pos.x + Math.sin(yaw) * distance, racer.pos.y + height, racer.pos.z + Math.cos(yaw) * distance);
        // A rider sits well above the machine: aim higher so the helmet stays in the frame.
        this.look.set(racer.pos.x, racer.pos.y + target + (racer.info.type === 'BIKE' ? 0.32 : 0), racer.pos.z);
    }

    update(dt) {
        if (!this.active) return;
        this.time += dt;
        this.shotTime += dt;
        const t = Math.min(1, this.shotTime / this.length);
        const u = ease(t);
        const { camera, stage, flip } = this;
        const lens = { fov: 38, focus: 10, aperture: 0, blur: 0.35, near: 0 };
        const shown = this.facing;
        const headOf = (spot) => this.v.copy(spot).setY(spot.y + HEAD);
        const small = this.playerRacer?.info.type === 'BIKE' ? 0.86 : 1;
        switch (this.shot) {
            case 'face': case 'faceplayer': {
                // Over one shoulder, onto the other's visor, creeping closer.
                const other = this.shot === 'face' ? this.rivalSpot : this.playerSpot;
                const from = this.shot === 'face' ? this.playerSpot : this.rivalSpot;
                const back = from.clone().sub(other).setY(0).normalize();
                camera.position.copy(from).addScaledVector(back, 0.7 - u * 0.22).addScaledVector(stage.forward, 0.56).setY(from.y + HEAD + 0.06);
                this.look.copy(headOf(other)).addScaledVector(stage.forward, -0.12);
                Object.assign(lens, { fov: 34, focus: camera.position.distanceTo(this.look), aperture: 0.85 });
                break;
            }
            case 'two':
                camera.position.copy(stage.at).addScaledVector(stage.forward, 3.5 - u * 0.35).addScaledVector(stage.left, flip * (0.9 - u * 1.1)).setY(stage.at.y + 1.42);
                this.look.copy(stage.at).setY(stage.at.y + 1.28);
                Object.assign(lens, { fov: 40, focus: 3.4, aperture: 0.55 });
                break;
            case 'rival':
                this.around(this.rivalRacer, flip * (0.55 + u * 0.35), 5.4 * small, 0.95, 0.62);
                Object.assign(lens, { fov: 36, focus: 5.2 * small, aperture: 0.4 });
                break;
            case 'player':
                this.around(this.playerRacer, -0.75 + u * 0.5, (5.8 - u * 0.7) * small, 1.1 - u * 0.25, 0.6);
                Object.assign(lens, { fov: 36, focus: 5.4 * small, aperture: 0.4 });
                break;
            case 'chief': {
                // Beside the machine, with the grid soft behind.
                camera.position.copy(this.chiefSpot).addScaledVector(this.chiefFacing, 2.75 - u * 0.35).addScaledVector(this.chiefSide, 1.0 - u * 0.5).setY(this.chiefSpot.y + 1.45);
                this.look.copy(this.chiefSpot).addScaledVector(this.chiefSide, -0.35).setY(this.chiefSpot.y + 1.28);
                Object.assign(lens, { fov: 38, focus: 2.7, aperture: 0.6 });
                break;
            }
            case 'low':
                this.around(this.playerRacer, 0.42 - u * 0.2, (4.0 - u * 0.5) * small, 0.36, 0.62);
                Object.assign(lens, { fov: 44, focus: 3.4 * small, aperture: 0.5 });
                break;
            case 'orbit':
                this.around(this.playerRacer, 2.5 + flip * u * 1.1, 6.0 * small, 1.5 + u * 0.5, 0.65);
                Object.assign(lens, { fov: 38, focus: 5.8 * small, aperture: 0.35 });
                break;
            case 'grid': {
                const at = this.frame(-6 - u * 26, 7.2);
                camera.position.copy(at.at).setY(at.at.y + 1.0);
                this.look.copy(at.at).addScaledVector(at.left, -6).addScaledVector(at.forward, 7).setY(at.at.y + 0.8);
                Object.assign(lens, { fov: 42, focus: 8, aperture: 0.25 });
                break;
            }
            case 'crane': {
                const at = this.frame(34 - u * 8, 5 * flip);
                camera.position.copy(at.at).setY(at.at.y + 1.6 + u * 11.5);
                const to = this.frame(-14);
                this.look.copy(to.at).setY(to.at.y + 2.5 - u * 1.5);
                lens.fov = 46;
                break;
            }
            case 'sky': {
                const at = this.frame(20);
                const angle = 0.5 + u * 0.55;
                camera.position.copy(at.at).addScaledVector(at.forward, Math.cos(angle) * 85).addScaledVector(at.left, Math.sin(angle) * 85 * flip).setY(at.at.y + 46 - u * 6);
                this.look.copy(at.at).addScaledVector(at.forward, -10).setY(at.at.y);
                lens.fov = 44;
                break;
            }
            default: {
                // 'track': a drone run down the road.
                const s = this.model.length * 0.32 + this.shotTime * 27;
                const at = this.frame(s, Math.sin(this.shotTime * 0.5) * 4);
                const to = this.frame(s + 26);
                camera.position.copy(at.at).setY(at.at.y + 2.5 + u * 2.6);
                this.look.copy(to.at).setY(to.at.y + 1.4);
                Object.assign(lens, { fov: 58, blur: 0.8 });
            }
        }
        // A breath of hand-held movement.
        const sway = this.shot === 'face' || this.shot === 'faceplayer' ? 0.006 : 0.014;
        camera.position.x += Math.sin(this.time * 0.9) * sway;
        camera.position.y += Math.sin(this.time * 1.3 + 1) * sway;
        camera.up.set(0, 1, 0);
        camera.lookAt(this.look);
        if (Math.abs(camera.fov - lens.fov) > 0.01) { camera.fov = lens.fov; camera.updateProjectionMatrix(); }
        if (this.film) Object.assign(this.film.state, { focus: lens.focus, aperture: lens.aperture, blur: lens.blur * this.film.motion, near: lens.near });
        if (this.light) {
            const close = ['face', 'faceplayer', 'two', 'chief'].includes(this.shot);
            const target = this.shot === 'chief' ? this.chiefSpot : close ? stage.at : this.look;
            this.light.position.copy(target).addScaledVector(stage.forward, 5.5).addScaledVector(stage.left, 2.5 * flip).setY(target.y + 5);
            this.light.target.position.copy(target).setY(target.y + 1.1);
            this.light.target.updateMatrixWorld();
            this.light.intensity = this.light.userData.level;
        }
        this.playerActor.update(dt, this.time, false, this.rivalSpot);
        if (this.chief.root.visible) this.chief.update(dt, this.time, this.who === this.mentor, this.shot === 'chief' ? this.camera.position : this.playerSpot);
        for (const [who, actor] of this.actors) if (actor.root.visible) actor.update(dt, this.time, who === this.who, shown === actor ? this.playerSpot : null);
    }

    end() {
        this.active = false;
        this.playerActor.visible(false);
        this.chief.visible(false);
        for (const actor of this.actors.values()) actor.visible(false);
        if (this.light) this.light.intensity = 0;
        if (this.film) { Object.assign(this.film.state, { aperture: 0, blur: this.film.motion, near: 13 }); this.film.cut(); }
    }

    dispose() {
        this.playerActor.dispose(this.scene);
        this.chief.dispose(this.scene);
        for (const actor of this.actors.values()) actor.dispose(this.scene);
    }
}
