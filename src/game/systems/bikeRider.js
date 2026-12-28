import * as THREE from 'three';
import { clone as cloneSkeleton } from 'three/examples/jsm/utils/SkeletonUtils.js';
import { lookFor, paintRacer } from '../effects/racerPaint.js';

// The person on a bike: the racer figure (tools/blender/build_racer_figure.py), seated with
// both hands on the bars and both boots on the pegs however the body moves, and on foot after
// a crash.
//
// Poses are written as turns about the figure's own axes (x left, y up, z forward), measured
// from the standing rest pose. Joint positions follow from them, so a hand or a boot can be
// put exactly where it belongs with two-bone inverse kinematics.

const SCALE = 1.07;
// Where hands, hips and boots go on each machine, metres from the middle of the wheelbase.
const SEATS = {
    sport: { hips: [0, 1.055, -0.4], lean: 0.98, grip: [0.29, 1.03, 0.285], peg: [0.2, 0.475, -0.24], knee: 0.3 },
    upright: { hips: [0, 1.055, -0.33], lean: 0.36, grip: [0.385, 1.185, 0.27], peg: [0.21, 0.475, -0.16], knee: 0.42 }
};
const MACHINES = { bike_nightjar: ['upright'], bike_driftwood: ['upright', { grip: [0.385, 1.275, 0.27], lean: 0.26 }], bike_vector: ['sport'], bike_solstice: ['sport', { grip: [0.29, 1.08, 0.285], lean: 0.86 }] };

const PARENT = { Spine: 'Hips', Chest: 'Spine', Neck: 'Chest', Head: 'Neck' };
for (const side of ['L', 'R']) Object.assign(PARENT, { [`UpperArm_${side}`]: 'Chest', [`ForeArm_${side}`]: `UpperArm_${side}`, [`Hand_${side}`]: `ForeArm_${side}`, [`Thigh_${side}`]: 'Hips', [`Shin_${side}`]: `Thigh_${side}`, [`Foot_${side}`]: `Shin_${side}` });
const ORDER = ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'UpperArm_L', 'ForeArm_L', 'Hand_L', 'UpperArm_R', 'ForeArm_R', 'Hand_R', 'Thigh_L', 'Shin_L', 'Foot_L', 'Thigh_R', 'Shin_R', 'Foot_R'];

const _e = new THREE.Euler();
const _q = new THREE.Quaternion();
const _v = new THREE.Vector3();
const _t = new THREE.Vector3();
const _p = new THREE.Vector3();
const _x = new THREE.Vector3();
const _y = new THREE.Vector3();
const _z = new THREE.Vector3();
const _m = new THREE.Matrix4();
const _from = new THREE.Quaternion();
const _foot = new THREE.Vector3();
const _pole = new THREE.Vector3();
const _seat = new THREE.Vector3();
const _t2 = new THREE.Vector3();
const _climb = new THREE.Matrix4();
const FRONT = new THREE.Vector3(0, 0, 1);
const BACK = new THREE.Vector3(0, 0, -1);
const TRUNK = ['Hips', 'Spine', 'Chest', 'Neck', 'Head'];
const SIDES = [['L', 1], ['R', -1]];
const clamp = THREE.MathUtils.clamp;

// How far two steps carry a runner (metres), and the share of that each foot is on the ground.
export const strideOf = (effort) => 1.35 + 2.05 * effort;
const contactOf = (effort) => 0.58 - 0.3 * effort;

// A smooth path through evenly spaced points (Catmull-Rom), t 0..1.
function curve(t, points) {
    const at = clamp(t, 0, 0.9999) * (points.length - 1);
    const i = Math.floor(at), f = at - i;
    const p = (k) => points[clamp(k, 0, points.length - 1)];
    return points[0].map((_, n) => {
        const a = p(i - 1)[n], b = p(i)[n], c = p(i + 1)[n], d = p(i + 2)[n];
        return b + 0.5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)));
    });
}

// A rotation whose y axis runs along `dir` and whose z axis leans toward `pole`.
function frameOf(dir, pole, out) {
    _y.copy(dir).normalize();
    _z.copy(pole).addScaledVector(_y, -pole.dot(_y)).normalize();
    _x.crossVectors(_y, _z);
    return out.setFromRotationMatrix(_m.makeBasis(_x, _y, _z));
}

export class BikeRider {
    constructor(source, { paint, who = null, vehicleId = 'bike_nightjar', castShadow = true, simple = false } = {}) {
        const [kind, changes] = MACHINES[vehicleId] || ['upright'];
        this.seat = { ...SEATS[kind], ...changes };
        this.materials = [];
        this.root = new THREE.Group();
        this.root.name = 'Rider';
        const figure = cloneSkeleton(source);
        this.root.add(figure);
        this.root.updateMatrixWorld(true);
        const look = lookFor(who);
        const made = new Map();
        figure.traverse((child) => {
            if (!child.isMesh) return;
            child.castShadow = castShadow;
            child.receiveShadow = true;
            child.frustumCulled = false;
            if (!made.has(child.material)) {
                const own = paintRacer(child.material, paint, look, { simple });
                made.set(child.material, own);
                this.materials.push(own);
            }
            child.material = made.get(child.material);
        });
        // Rest pose of every bone in the figure's axes.
        this.bones = {};
        figure.traverse((child) => {
            if (!child.isBone) return;
            this.bones[child.name] = {
                bone: child, at: child.getWorldPosition(new THREE.Vector3()), rest: child.getWorldQuaternion(new THREE.Quaternion()),
                turn: new THREE.Quaternion(), now: new THREE.Vector3(), full: new THREE.Quaternion(), local: new THREE.Quaternion()
            };
        });
        const hips = this.bones.Hips;
        this.hipsRest = hips.at.clone();
        this.hipsBack = hips.bone.parent.getWorldQuaternion(new THREE.Quaternion()).invert();
        this.hipsParent = hips.bone.parent;
        // Distances between joints.
        this.size = (a, b) => this.bones[a].at.distanceTo(this.bones[b].at);
        this.root.scale.setScalar(SCALE);
        this.hips = new THREE.Vector3(...this.seat.hips);
        this.mode = 'seated';
        this.blend = 1;
        this.gait = 0;
        this.sit({}, 1);
    }

    // Sets a joint's turn, measured from its parent.
    bend(name, x, y = 0, z = 0) {
        const item = this.bones[name];
        const parent = this.bones[PARENT[name]];
        item.turn.setFromEuler(_e.set(x, y, z, 'YXZ'));
        if (parent) item.turn.premultiply(parent.turn);
        return item.turn;
    }

    // Where a joint is, given the turns above it.
    joint(name) {
        const item = this.bones[name];
        const parent = PARENT[name];
        if (!parent) return item.now.copy(this.hipsNow);
        const up = this.bones[parent];
        return item.now.copy(item.at).sub(up.at).applyQuaternion(up.turn).add(up.now);
    }

    // Reaches `target` with a limb, bending its middle joint toward `pole`.
    reach(upper, lower, end, target, pole, restPole) {
        const root = this.joint(upper);
        const a = this.size(upper, lower);
        const b = this.size(lower, end);
        _t.copy(target).sub(root);
        const far = clamp(_t.length(), Math.abs(a - b) + 0.01, a + b - 0.004);
        _t.normalize();
        const along = (a * a - b * b + far * far) / (2 * far);
        const out = Math.sqrt(Math.max(0, a * a - along * along));
        _p.copy(pole).addScaledVector(_t, -pole.dot(_t)).normalize();
        const middle = this.bones[lower].now.copy(root).addScaledVector(_t, along).addScaledVector(_p, out);
        const tip = _v.copy(root).addScaledVector(_t, far);
        for (const [name, next, from, to] of [[upper, lower, root, middle], [lower, end, middle, tip]]) {
            const item = this.bones[name];
            const rest = this.restDir || (this.restDir = new THREE.Vector3());
            const dir = this.poseDir || (this.poseDir = new THREE.Vector3());
            rest.copy(this.bones[next].at).sub(item.at);
            dir.copy(to).sub(from);
            frameOf(rest, restPole, _from).invert();
            frameOf(dir, _p, item.turn).multiply(_from);
        }
        this.bones[end].now.copy(tip);
    }

    // Copies the pose to the skeleton, easing by `k`.
    apply(k) {
        const hips = this.bones.Hips.bone;
        _v.copy(this.hipsNow);
        this.hipsParent.worldToLocal(this.root.localToWorld(_v));
        hips.position.lerp(_v, k);
        for (const name of ORDER) {
            const item = this.bones[name];
            const parent = this.bones[PARENT[name]];
            item.full.copy(item.turn).multiply(item.rest);
            if (parent) item.local.copy(parent.full).invert().multiply(item.full);
            else item.local.copy(this.hipsBack).multiply(item.full);
            item.bone.quaternion.slerp(item.local, k);
        }
    }

    // On the bike. bank: how far the machine leans (radians, + is left), steer -1..1,
    // accel m/s², tuck 0..1 down behind the screen at speed.
    sit({ bank = 0, steer = 0, accel = 0, tuck = 0 }, dt) {
        const { seat } = this;
        this.mode = 'seated';
        this.blend = Math.min(1, this.blend + dt * 2.5);
        const hang = clamp(bank, -0.8, 0.8);
        const drive = clamp(accel * 0.006, -0.12, 0.07);
        const lean = seat.lean + tuck * (seat.lean > 0.6 ? 0.2 : 0.36) + drive;
        // The hips slide to the inside of the corner and the shoulders lead the bike in.
        this.hipsNow = (this.hipsNow || new THREE.Vector3()).copy(this.hips).multiplyScalar(1 / SCALE);
        this.hipsNow.x += hang * 0.14;
        this.hipsNow.z -= drive * 0.2;
        this.bend('Hips', lean * 0.42, hang * 0.1, -hang * 0.16);
        this.bend('Spine', lean * 0.34, hang * 0.05, -hang * 0.1);
        this.bend('Chest', lean * 0.24, hang * 0.06 + steer * 0.03, -hang * 0.08);
        // The head stays level with the horizon and looks through the corner.
        this.bend('Neck', -lean * 0.42 + 0.05, hang * 0.22 + steer * 0.08, hang * 0.3);
        this.bend('Head', -lean * 0.46 + 0.05, hang * 0.25 + steer * 0.08, hang * 0.38);
        for (const name of TRUNK) this.joint(name);
        for (const [side, sign] of SIDES) {
            const grip = (this.grip || (this.grip = new THREE.Vector3())).set(sign * seat.grip[0], seat.grip[1], seat.grip[2] - sign * steer * 0.02).multiplyScalar(1 / SCALE);
            // The wrist sits behind and above the grip the fingers close on.
            grip.y += 0.03; grip.z -= 0.075;
            const pole = (this.pole || (this.pole = new THREE.Vector3())).set(sign * (seat.lean > 0.6 ? 0.75 : 0.9), -0.45, -0.45);
            this.reach(`UpperArm_${side}`, `ForeArm_${side}`, `Hand_${side}`, grip, pole, BACK);
            // Hands flat over the bars, fingers forward and down.
            const hand = this.bones[`Hand_${side}`];
            hand.turn.setFromEuler(_e.set(-1.12, 0, 0, 'YXZ'));
            hand.turn.premultiply(_q.setFromEuler(_e.set(0, -sign * 0.2, sign * 1.15, 'YXZ')));
            const inside = Math.max(0, hang * sign);
            const peg = this.grip.set(sign * seat.peg[0], seat.peg[1], seat.peg[2]).multiplyScalar(1 / SCALE);
            pole.set(sign * (seat.knee + inside * 1.5), 0.42, 1);
            this.reach(`Thigh_${side}`, `Shin_${side}`, `Foot_${side}`, peg, pole, FRONT);
            this.bones[`Foot_${side}`].turn.setFromEuler(_e.set(0.22, sign * 0.12, 0, 'YXZ'));
        }
        this.apply(this.blend);
    }

    // Off the bike after a crash: thrown, sliding, lying winded, getting up, then sprinting back.
    // The group's origin is on the ground at the feet.
    fall(state, dt, { getUp = 0.9, runSpeed = 7 } = {}) {
        this.mode = 'fallen';
        this.blend = 0;
        const { phase, elapsed } = state;
        if (phase === 'running') return this.run(state.gaitPhase, Math.min(1, (state.pace || 0) / runSpeed), dt);
        const sliding = phase === 'sliding';
        // Getting up: gather the legs under the body, then stand out of the crouch.
        const up = phase === 'rising' ? clamp(state.phaseTime / getUp, 0, 1) : 0;
        const crouch = phase === 'rising' ? Math.sin(Math.min(1, up * 1.08) * Math.PI) ** 0.8 : 0;
        this.hipsNow.copy(this.hipsRest);
        this.hipsNow.y -= crouch * 0.47;
        this.hipsNow.z -= crouch * 0.16;
        this.bend('Hips', crouch * 0.55, 0, 0);
        this.bend('Spine', crouch * 0.4 + (sliding ? Math.sin(elapsed * 6) * 0.15 : 0), 0, 0);
        this.bend('Chest', crouch * 0.25, 0, sliding ? Math.sin(elapsed * 5) * 0.12 : 0);
        this.bend('Neck', phase === 'lying' ? 0.15 : -crouch * 0.4);
        this.bend('Head', phase === 'lying' ? 0.15 : -crouch * 0.4);
        for (const name of TRUNK) this.joint(name);
        for (const [side, sign] of SIDES) {
            let arm = [-0.2, 0.55, 0.5];
            let leg = [-0.12 - sign * 0.12, 0.12, 0.3 + sign * 0.2];
            if (phase === 'thrown') { arm = [-1.7, 0.75, 0.7]; leg = [-0.5 * sign - 0.3, 0.2, 0.8]; }
            else if (sliding) { arm = [-0.7 + Math.sin(elapsed * 9 + sign) * 0.5, 0.8, 0.7]; leg = [Math.sin(elapsed * 7 - sign) * 0.4 - 0.2, 0.2, 0.5 + Math.sin(elapsed * 8 + sign) * 0.3]; }
            else if (phase === 'rising') arm = [-0.75 * crouch, 0.22, 0.35 + crouch * 0.25];
            this.bend(`UpperArm_${side}`, arm[0], 0, sign * arm[1]);
            this.bend(`ForeArm_${side}`, -arm[2], 0, 0);
            this.bend(`Hand_${side}`, -0.15);
            if (phase === 'rising') {
                this.step(side, sign, _foot.set(sign * 0.15, 0.1 + crouch * 0.05, sign * 0.12 * crouch), crouch * 0.35, 0.35);
                continue;
            }
            this.bend(`Thigh_${side}`, leg[0], 0, sign * leg[1]);
            this.bend(`Shin_${side}`, leg[2]);
            this.bend(`Foot_${side}`, 0.5);
        }
        this.apply(Math.min(1, dt * 10));
    }

    // Puts an ankle at `at` (the figure's own axes and scale); `pitch` points the toes down.
    step(side, sign, at, pitch, splay = 0.12) {
        this.reach(`Thigh_${side}`, `Shin_${side}`, `Foot_${side}`, at, _pole.set(sign * splay, 0.25, 1), FRONT);
        this.bones[`Foot_${side}`].turn.setFromEuler(_e.set(pitch, sign * 0.1, 0, 'YXZ'));
    }

    // A sprint. `phase` advances one turn per two steps; `effort` 0 is a walk, 1 flat out. A foot
    // on the ground travels back exactly as fast as the body goes forward, so it does not skate.
    run(phase, effort, dt) {
        const turn = phase / (Math.PI * 2);
        const planted = contactOf(effort);
        const length = strideOf(effort) * planted / SCALE;                // ground covered while a foot is down
        const swing = Math.sin(phase - planted * Math.PI);
        // Two bounces a stride: lowest as each foot takes the weight, highest in flight.
        const bounce = Math.cos((turn - planted * 0.5) * Math.PI * 4);
        this.hipsNow.copy(this.hipsRest);
        this.hipsNow.y -= 0.045 + 0.035 * effort + bounce * (0.012 + 0.024 * effort);
        const lean = 0.05 + 0.27 * effort;
        this.bend('Hips', lean * 0.7, -swing * 0.16 * effort, 0);
        this.bend('Spine', lean * 0.4, swing * 0.16 * effort, 0);
        this.bend('Chest', lean * 0.25 + bounce * 0.02, swing * (0.1 + 0.2 * effort), 0);
        this.bend('Neck', -lean * 0.6, -swing * 0.12 * effort);
        this.bend('Head', -lean * 0.6 - bounce * 0.02, -swing * 0.1 * effort);
        for (const name of TRUNK) this.joint(name);
        for (const [side, sign] of SIDES) {
            const cycle = (((turn + (sign > 0 ? 0 : 0.5)) % 1) + 1) % 1;
            const front = length * 0.42;
            let pitch;
            if (cycle < planted) {
                const t = cycle / planted;
                const off = Math.max(0, (t - 0.5) / 0.5);
                pitch = -0.18 * Math.max(0, 1 - t * 5) + 0.95 * off * off;
                _foot.set(sign * 0.085, 0.1 + 0.13 * off * off, front - length * t);
            } else {
                // Heel up behind, knee through, foot reaching out for the next step.
                const t = (cycle - planted) / (1 - planted);
                const heel = 0.16 + 0.44 * effort;
                const [y, z, tilt] = curve(t, [
                    [0.23, front - length, 0.95], [0.12 + heel, front - length * (0.98 + 0.04 * effort), 1.25],
                    [0.12 + heel * 0.92, 0.02 + 0.1 * effort, 0.75], [0.14 + heel * 0.52, front + 0.12 * effort, 0.05], [0.1, front, -0.18]]);
                pitch = tilt;
                _foot.set(sign * 0.085, y, z);
            }
            this.step(side, sign, _foot, pitch, 0.06);
            // Arms drive opposite the legs, elbows bent, hands from the hip to the chin.
            const drive = swing * sign * (0.3 + 0.6 * effort);
            this.bend(`UpperArm_${side}`, drive + 0.12, 0, sign * 0.1);
            this.bend(`ForeArm_${side}`, -(0.6 + 0.95 * effort) + drive * 0.45, 0, -sign * 0.25 * effort);
            this.bend(`Hand_${side}`, -0.1);
        }
        this.apply(Math.min(1, dt * 26));
    }

    // Hauling the fallen bike up by the bars (lift 0..1), then a leg over the seat and away
    // (mount 0..1). `bike` is the leaning machine's object; `side` is the side the rider is on.
    climb({ lift, mount, bike, side }, dt) {
        this.mode = 'fallen';
        this.blend = 0.3;
        const { seat } = this;
        this.root.updateWorldMatrix(true, false);
        bike.updateWorldMatrix(true, false);
        const here = _climb.copy(this.root.matrixWorld).invert().multiply(bike.matrixWorld);
        const ride = THREE.MathUtils.smoothstep(mount, 0.15, 0.95);
        const crouch = (1 - THREE.MathUtils.smoothstep(lift, 0.1, 0.95)) * (1 - ride);
        const mix = (a, b) => a + (b - a) * ride;
        _seat.set(...seat.hips).applyMatrix4(here);
        this.hipsNow.copy(this.hipsRest);
        this.hipsNow.y -= crouch * 0.38 + 0.03;
        this.hipsNow.z -= crouch * 0.16 + 0.05;
        this.hipsNow.lerp(_seat, ride);
        this.hipsNow.y += Math.sin(ride * Math.PI) * 0.1;
        this.bend('Hips', mix(0.25 + crouch * 0.6, seat.lean * 0.42), 0, Math.sin(ride * Math.PI) * 0.2 * side);
        this.bend('Spine', mix(0.15 + crouch * 0.35, seat.lean * 0.34));
        this.bend('Chest', mix(0.1 + crouch * 0.2, seat.lean * 0.24));
        this.bend('Neck', mix(-crouch * 0.3, -seat.lean * 0.42 + 0.05));
        this.bend('Head', mix(-crouch * 0.2, -seat.lean * 0.46 + 0.05));
        for (const name of TRUNK) this.joint(name);
        for (const [limb, sign] of SIDES) {
            // One hand on the near grip and one on the tail while lifting; both grips to mount.
            const near = sign === side;
            _foot.set(sign * seat.grip[0], seat.grip[1] + 0.03, seat.grip[2] - 0.07);
            if (!near) _foot.lerp(_pole.set(side * 0.16, 0.99, -0.62), 1 - THREE.MathUtils.smoothstep(mount, 0.1, 0.5));
            _foot.applyMatrix4(here);
            this.reach(`UpperArm_${limb}`, `ForeArm_${limb}`, `Hand_${limb}`, _foot, _pole.set(sign * 0.8, -0.5, -0.4), BACK);
            this.bones[`Hand_${limb}`].turn.setFromEuler(_e.set(-1.0, 0, 0, 'YXZ')).premultiply(_q.setFromEuler(_e.set(0, -sign * 0.2, sign * mix(0.3, 1.15), 'YXZ')));
            // The near leg stays on the road until the rider is seated; the other goes over the tail.
            const peg = _t2.set(sign * seat.peg[0], seat.peg[1], seat.peg[2]).applyMatrix4(here);
            const ground = _foot.set(sign * 0.17, 0.1, sign * 0.1);
            const own = near ? THREE.MathUtils.smoothstep(mount, 0.62, 1) : THREE.MathUtils.smoothstep(mount, 0.08, 0.92);
            ground.lerp(peg, own);
            if (!near) {
                const over = Math.sin(own * Math.PI);
                ground.y += over * 0.72;
                ground.addScaledVector(_pole.set(0, 0, -1).transformDirection(here), over * 0.42);
            }
            this.step(limb, sign, ground, near ? 0 : Math.sin(own * Math.PI) * 0.6, seat.knee);
        }
        this.apply(Math.min(1, dt * 16));
    }

    dispose() { for (const material of this.materials) material.dispose(); }
}
