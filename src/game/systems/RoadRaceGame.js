import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { GRADE_PACE, RIVAL_PROFILES, ROAD_RIVALS, ROAD_VEHICLES } from '../data/roadRacing';
import { TrackModel } from '../physics/trackModel.js';
import { PhysicsWorld, FIXED_DT } from '../physics/trackWorld.js';
import { Vehicle } from '../physics/vehicle.js';
import { buildVehicleSpec } from '../physics/specs.js';
import { ProgressTracker } from '../physics/progress.js';
import { AIDriver } from '../ai/driver.js';
import { CollisionSystem } from './collisions.js';
import { gridSlot, placeOnRoad, recoverVehicle, needsRecovery } from './raceRules.js';
import { contactShadow } from '../effects/contactShadow.js';
import { loadVehicle } from './vehicleAssets.js';
import { createVehicleVisual, updateVehicleVisual } from './vehicleModel.js';
import { graphicsSupport, limitTextures, pictureIsBlack } from '../graphics/support.js';
import { strideOf } from './bikeRider.js';
import { NearMisses, PERFECT_START, updateDraft } from './racecraft.js';
import { hasTraffic } from '../data/career.js';
import { CoinField, NitroPickups } from './pickups.js';
import { CameraRig } from './cameraRig.js';
import { ParticlePool } from '../effects/particles.js';
import { NitroEffect, glowTexture } from '../effects/nitroFx.js';
import { SkidMarks } from '../effects/skidMarks.js';
import { GameAudio } from '../audio/gameAudio.js';
import { createCityLook } from '../effects/cityLook.js';
import { SCENIC_THEMES, createScenicLook } from '../effects/scenicLook.js';
import { TrafficSystem, TRAFFIC_MODELS, stalledVehicles } from './traffic.js';
import { WreckFx } from '../effects/wreckFx.js';
import { conditionFor } from '../data/conditions.js';
import { clearForCrowd, createTrackside } from '../effects/trackside.js';
import { createRain } from '../effects/rain.js';
import { createProbes } from '../effects/probes.js';
import { Director, loadFigure, loadRider } from './director.js';
import { RaceRadio } from '../audio/raceRadio.js';
import { voice } from '../audio/voice.js';
import { buildAssist } from '../physics/assist.js';
import { loadProgress } from '../loadProgress.js';

const loader = new GLTFLoader();
const modelBase = `${import.meta.env.BASE_URL || '/'}models/blender/`;
const modelCache = new Map();
// Longest frame the loop will simulate in one go (slower machines slow down below 10 fps).
const MAX_FRAME_TIME = 0.1;
const SHADOW_EXTENT = 70;    // half-width in metres of the area around the player that gets sun shadows
const _sunDir = new THREE.Vector3();
const _sunRight = new THREE.Vector3();
const _sunUp = new THREE.Vector3();
const _sunAnchor = new THREE.Vector3();
const _worldUp = new THREE.Vector3(0, 1, 0);
const HEADLIGHT = 95;
// A bike crash (see startRiderFall). Distances in metres, times in seconds.
const RIDER_SLIDE_FRICTION = 15;   // m/s² a tumbling, rolling, sliding rider loses on the road
const RIDER_LYING_HEIGHT = 0.3;    // the rider node's height above the road when lying down (half the body's depth, plus camber)
const RIDER_STANDING_HEIGHT = 0;   // ... and when standing (the node sits at the hips' seated height)
const RIDER_WINDED = 0.55;         // how long the rider lies still before moving
const RIDER_GET_UP = 0.9;
const RIDER_RUN_SPEED = 6.8;       // a hard sprint in boots and leathers
const RIDER_REACH = 0.12;          // close enough to grab the bars
const RIDER_RUN_LIMIT = 9;         // a racer is never left running for longer than this
const RIDER_MAX_GAP = 26;          // furthest a thrown rider ends up from the bike
const RIDER_LIFT = 0.7;            // hauling the bike upright
const RIDER_MOUNT = 0.75;          // ... and a leg over
const BIKE_LYING_ANGLE = 1.38;     // a bike on its side rests on the bars and footpeg, not flat
const _riderSpin = new THREE.Quaternion();
const _riderEuler = new THREE.Euler();
const _riderTarget = new THREE.Quaternion();
const _riderSeat = new THREE.Vector3();
const _riderGrip = new THREE.Vector3();
const _worldUpRider = new THREE.Vector3(0, 1, 0);
const _flatYaw = new THREE.Quaternion();
const _flatPitch = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), Math.PI / 2);
const _flatRoll = new THREE.Quaternion();
const _flatPose = new THREE.Quaternion();
// A body lying flat on the road, head toward `heading`, turned `roll` about its own length
// (0 face down, π face up).
function flatPose(heading, roll) {
    _flatYaw.setFromAxisAngle(_worldUpRider, heading);
    _flatRoll.setFromAxisAngle(_worldUpRider, roll);
    return _flatPose.copy(_flatYaw).multiply(_flatPitch).multiply(_flatRoll);
}
const _riderNear = {};
const _riderEdge = {};        // candela of the player's headlight beam
const MAX_STEPS_PER_FRAME = Math.ceil(MAX_FRAME_TIME / FIXED_DT);

function loadAsset(filename) {
    if (/^(car_|bike_|traffic_)/.test(filename)) return loadVehicle(filename);
    if (!modelCache.has(filename)) {
        const pending = loader.loadAsync(`${modelBase}${filename}`).then((result) => result.scene);
        // A failed download must not be remembered, or every later race would fail the same way.
        pending.catch(() => modelCache.delete(filename));
        modelCache.set(filename, pending);
    }
    return modelCache.get(filename);
}

let rapierPromise = null;
function loadRapier() {
    if (!rapierPromise) {
        rapierPromise = import('@dimforge/rapier3d-compat').then(async (module) => {
            const RAPIER = module.default ?? module;
            await RAPIER.init();
            return RAPIER;
        });
    }
    return rapierPromise;
}

// Road, ramp and ramp-sidewall triangles of the Blender export become the collision mesh.
function extractRoadGeometry(root) {
    root.updateMatrixWorld(true);
    const positions = [];
    const indices = [];
    const v = new THREE.Vector3();
    root.traverse((object) => {
        if (!object.isMesh) return;
        const materials = Array.isArray(object.material) ? object.material : [object.material];
        if (!materials.some((m) => /Track_Asphalt|JumpRamp_Sidewall/.test(m?.name || ''))) return;
        const geometry = object.geometry;
        const attribute = geometry.attributes.position;
        const offset = positions.length / 3;
        for (let i = 0; i < attribute.count; i += 1) {
            v.fromBufferAttribute(attribute, i).applyMatrix4(object.matrixWorld);
            positions.push(v.x, v.y, v.z);
        }
        if (geometry.index) {
            for (let i = 0; i < geometry.index.count; i += 1) indices.push(geometry.index.getX(i) + offset);
        } else {
            for (let i = 0; i < attribute.count; i += 1) indices.push(i + offset);
        }
    });
    if (!positions.length) throw new Error('The track model has no road surface to collide with.');
    return { positions: new Float32Array(positions), indices: new Uint32Array(indices) };
}

const PLAYER_GRID_SLOT = 6;
const DAY_SUN_OFFSET = new THREE.Vector3(-110, 180, 70);
const NITRO_PICKUP_GAIN = 0.35;

// Starts downloads before a race is entered, so the loading screen is short or skipped:
// the physics engine, vehicle models and, when known, the route.
export function preloadRace({ trackId = null, vehicles = false } = {}) {
    const loads = [loadRapier()];
    if (vehicles) {
        for (const vehicle of ROAD_VEHICLES) loads.push(loadAsset(vehicle.model));
    }
    if (trackId) loads.push(loadAsset(`${trackId}.glb`));
    return Promise.allSettled(loads);
}

export class RoadRaceGame {
    constructor(container, { track, vehicle, paint, upgrades, event = null, condition = null, quality, volume = 1, assist = true, haptics = false, story = null, mentor = 'dell', onReady, onProgress, onHUD, onFinish, onError, onPictureLost, onPictureTrouble, resume = null }) {
        this.container = container;
        this.trackInfo = track;
        this.vehicleInfo = vehicle;
        this.paint = paint;
        this.upgrades = upgrades || {};
        // Career event rules (see data/career.js eventRace). null is a plain race against the default field.
        this.event = event;
        // An open road with other people on it, or a closed circuit with only the racers. The race
        // definition decides (data/career.js); a closed event builds no traffic of any kind.
        this.openRoad = hasTraffic(event);
        this.traffic = null;
        // The state of a race whose picture was lost, to carry on from (see snapshot()).
        this.resume = resume;
        this.condition = conditionFor(track.id, condition || event?.condition);
        // The people who appear in this race's scenes: { cast: [{ who, paint }] } or null.
        this.story = story;
        this.mentor = mentor;
        this.driftPoints = 0;
        // Brake assist for the player (a setting): see physics/assist.js.
        this.assistOn = assist;
        this.assist = null;
        this.wrecks = 0;
        this.busted = false;
        this.timedOut = false;
        this.nextCut = event?.interval || 0;
        this.quality = { pixelRatio: 1.75, antialias: true, shadows: 2048, particles: 1, ...(quality || {}) };
        this.onReady = onReady;
        this.onProgress = onProgress;
        this.onHUD = onHUD;
        this.onFinish = onFinish;
        this.onError = onError;
        this.onPictureLost = onPictureLost;
        this.onPictureTrouble = onPictureTrouble;

        this.racers = [];
        this.player = null;
        this.paused = false;
        this.started = false;
        this.finished = false;
        this.ready = false;
        this.disposed = false;
        this.disposeDone = false;
        this.elapsed = 0;
        this.clock = 0;
        this.accumulator = 0;
        this.stepCount = 0;
        this.hudTimer = 0;
        this.lastFrame = 0;
        this.toast = { text: '', kind: 'info', timer: 0 };
        this.banner = { text: '', sub: '', kind: '', timer: 0 };
        this.finishOrder = [];
        this.input = { accelerate: false, brake: false, left: false, right: false, boost: false, drift: false };
        // Analogue input from a gamepad, added to the digital keys above.
        this.analog = { steer: 0, throttle: 0, brake: 0 };
        this.steerInput = 0;
        this.resetCooldown = 0;
        this.stuckTime = 0;
        this.score = 0;
        this.coins = 0;
        this.takedowns = 0;
        this.bestLap = null;
        this.lapStart = 0;
        this.driftScore = 0;
        this.damageFlash = 0;
        this.autopilot = null;
        this.eventLog = [];
        this.nearMisses = this.openRoad ? new NearMisses() : null;
        this.missChain = 0;
        this.missTime = 0;
        this.audio = new GameAudio(volume, { bike: vehicle.type === 'BIKE', city: Boolean(track.city), haptics });
        this.frame = this.frame.bind(this);
        this.resize = this.resize.bind(this);
        this.init().catch((error) => {
            console.error('Road race could not be created.', error);
            this.onError?.(error);
        });
    }

    // ------------------------------------------------------------------------------ setup
    async init() {
        const info = this.trackInfo;
        loadProgress.begin((fraction) => { if (!this.disposed) this.onProgress?.(fraction); });
        const wait = (promise) => loadProgress.track(promise);
        // Only the vehicles that are in this race: a time trial needs one model, not eight.
        const needed = ROAD_VEHICLES.filter((v) => this.vehiclesInRace().has(v.id));
        const trafficFiles = this.openRoad ? TRAFFIC_MODELS : [];
        const [meta, trackScene, RAPIER, vehicleAssets, trafficAssets, riderFigure] = await Promise.all([
            wait(fetch(`${modelBase}${info.id}.track.json`).then((response) => {
                if (!response.ok) throw new Error(`Track data unavailable for ${info.name}.`);
                return response.json();
            })),
            wait(loadAsset(`${info.id}.glb`)),
            wait(loadRapier()),
            Promise.all(needed.map(async (v) => [v.id, await wait(loadAsset(v.model))])),
            Promise.all(trafficFiles.map(async (item) => [item.kind, await wait(loadAsset(item.file))])),
            needed.some((v) => v.type === 'BIKE') ? wait(loadRider()) : null
        ]);
        if (this.disposed) return;
        if (!meta.route || meta.version < 2) throw new Error(`${info.name} needs its Blender track data rebuilt.`);

        this.riderFigure = riderFigure;
        this.vehicleAssets = new Map(vehicleAssets);
        this.trafficAssets = new Map(trafficAssets);
        // On an open road the track's fixed hazards are stalled cars. A closed circuit is swept clean.
        meta.hazards = this.openRoad ? stalledVehicles(meta.hazards) : [];
        this.model = new TrackModel(meta);
        this.track = this.model;
        this.trackScene = trackScene.clone(true);
        const coinTemplate = this.removeCoinTemplate(this.trackScene);
        const roadGeometry = extractRoadGeometry(this.trackScene);
        this.physics = new PhysicsWorld(RAPIER, this.model, roadGeometry);
        this.collisions = new CollisionSystem(this.physics);
        this.raceLength = this.event?.laps || info.laps || 3;

        this.createRenderer();
        const shadows = this.quality.shadows > 0;
        this.trackScene.traverse((child) => {
            if (!child.isMesh) return;
            // The crates, rocks and barriers baked into the model are replaced by vehicles.
            if (/_Hazard_/.test(child.material?.name || child.name)) { child.visible = false; return; }
            child.castShadow = shadows;
            child.receiveShadow = shadows;
        });
        const maxAnisotropy = Math.min(8, this.renderer.capabilities.getMaxAnisotropy());
        this.trackScene.traverse((object) => {
            if (!object.isMesh) return;
            for (const material of Array.isArray(object.material) ? object.material : [object.material]) {
                for (const key of ['map', 'normalMap', 'roughnessMap', 'metalnessMap']) {
                    if (material?.[key]) material[key].anisotropy = maxAnisotropy;
                }
            }
        });
        this.scene.add(this.trackScene);
        if (!this.openRoad) clearForCrowd(meta, this.model);
        // City routes get their textures, sky and trees at load time (see cityLook.js).
        if (meta.theme === 'city') {
            this.look = await createCityLook({
                renderer: this.renderer, scene: this.scene, camera: this.camera, trackScene: this.trackScene,
                meta, quality: this.quality, condition: this.condition, sun: this.sun, hemisphere: this.hemisphere, fill: this.fill
            });
            if (this.disposed) { this.look.dispose(); return; }
        }
        // Scenic circuits that have been brought up to the same standard (see scenicLook.js).
        if (SCENIC_THEMES[meta.theme] && meta.trees) {
            this.look = await createScenicLook({
                renderer: this.renderer, scene: this.scene, camera: this.camera, trackScene: this.trackScene,
                meta, quality: this.quality, condition: this.condition, sun: this.sun, hemisphere: this.hemisphere, fill: this.fill
            });
            if (this.disposed) { this.look.dispose(); return; }
        }

        this.trackside = await wait(createTrackside({
            scene: this.scene, trackScene: this.trackScene, meta, model: this.model, condition: this.condition, shadows, detail: this.quality.particles, street: this.openRoad
        }));
        if (this.disposed) { this.trackside.dispose(); this.look?.dispose(); return; }
        this.trackside.startLights(true);

        this.glow = glowTexture();
        this.particles = new ParticlePool(this.scene, { max: Math.round(1600 * this.quality.particles), additive: true });
        this.smoke = new ParticlePool(this.scene, { max: Math.round(900 * this.quality.particles), additive: false });
        this.skids = new SkidMarks(this.scene);
        this.wreckFx = new WreckFx(this.scene, { gravity: this.model.gravity });
        this.coinField = coinTemplate ? new CoinField(this.scene, this.model, coinTemplate) : null;
        this.nitroPickups = new NitroPickups(this.scene, this.model, this.glow);
        this.cameraRig = new CameraRig(this.camera);

        if (this.openRoad) this.traffic = new TrafficSystem(this.scene, this.physics, this.model, {
            simple: this.quality.simpleMaterials,
            count: Math.max(4, Math.min(16, Math.round(this.model.length / 150 * this.quality.particles))),
            models: this.trafficAssets, seed: this.model.count, shadows
        });
        this.rain = createRain(this.scene, { amount: this.condition.rain, quality: this.quality.particles });
        this.createRacers();
        for (let i = 0; i < 90; i += 1) this.physics.step(); // let the grid settle on its suspension
        for (const racer of this.racers) {
            racer.tracker.reset();
            // How high the machine rides at rest, to park it again later without the physics.
            const slot = gridSlot(this.model, this.racers.indexOf(racer));
            racer.restHeight = racer.vehicle.position.y - slot.y;
        }
        this.cameraRig.room = this.roomBehind();
        this.cameraRig.snap(this.player.vehicle.position, this.player.vehicle.forward);
        if (this.story) {
            const figure = await wait(loadFigure());
            if (this.disposed) return;
            this.director = new Director({
                scene: this.scene, camera: this.camera, model: this.model, figure,
                player: this.paint, cast: this.story.cast, mentor: this.mentor, film: this.look?.film, light: this.sceneLight
            });
        }
        this.radio = new RaceRadio(this.mentor);
        voice.onDuck = (on) => this.audio.duck(on);
        this.updateVisuals(1, 0);
        // Reflections of the real surroundings for the vehicles (needs the finished scene).
        if (this.look && this.quality.probes) {
            this.renderer.shadowMap.needsUpdate = true;
            this.probes = createProbes({ renderer: this.renderer, scene: this.scene, model: this.model, count: this.quality.probes,
                hide: [...this.racers.map((racer) => racer.visual.root), ...(this.rain ? [this.rain.mesh] : [])] });
        }

        if (this.resume) this.restore(this.resume);
        await this.firstPicture();
        if (this.disposed || this.pictureGone) return;
        // What is really on this road, for the browser tests to read off the page: counted from the
        // solid things in the physics world, not from what was asked for.
        const solid = [...this.physics.owners.values()].filter((owner) => owner.type === 'hazard').length;
        Object.assign(this.container.dataset, { eventKind: this.openRoad ? 'street' : 'closed-circuit', racers: this.racers.length, civilians: solid });
        this.resizeObserver = new ResizeObserver(this.resize);
        this.resizeObserver.observe(this.container);
        this.lastFrame = performance.now();
        this.animationFrame = requestAnimationFrame(this.frame);
        this.ready = true;
        loadProgress.end();
        if (import.meta.env.DEV && typeof window !== 'undefined') window.__trl = { game: this, THREE };
        this.onReady?.({ minimapPath: this.buildMinimapPath() });
        this.publishHUD(true);
    }

    // GLTFLoader strips dots from node names, so Blender's "CoinPickup_Template.003" loads as
    // "CoinPickup_Template003". Match both spellings (and not the "_Mesh" child node).
    removeCoinTemplate(scene) {
        let template = null;
        scene.traverse((object) => {
            if (/^CoinPickup_Template\.?\d*$/.test(object.name)) template = object;
        });
        if (template) template.removeFromParent();
        return template;
    }

    createRenderer() {
        const info = this.trackInfo;
        const width = Math.max(1, this.container.clientWidth);
        const height = Math.max(1, this.container.clientHeight);
        if (!graphicsSupport().webgl) throw Object.assign(new Error('This browser cannot draw 3D graphics.'), { no3d: true });
        if (!graphicsSupport().film) this.quality.film = false;
        this.renderer = new THREE.WebGLRenderer({ antialias: this.quality.antialias, powerPreference: 'high-performance' });
        // The canvas always has the screen's own pixels; what adapts to the machine is how large
        // the scene is drawn before the last pass sharpens it up to them (effects/film.js).
        const device = window.devicePixelRatio || 1;
        this.renderScale = this.quality.pixelRatio = Math.min(device, this.quality.pixelRatio);
        this.renderer.setPixelRatio(this.quality.film === false ? this.renderScale : Math.min(device, this.quality.canvas || 2));
        this.renderer.setSize(width, height);
        this.size = { width, height };
        limitTextures(this.renderer, this.quality.textures);
        // A phone short of memory takes the graphics away without a word. Say so, and start again lighter.
        this.renderer.domElement.addEventListener('webglcontextlost', (event) => {
            event.preventDefault();
            if (!this.disposed) this.pictureLost('lost');
        });
        this.renderer.domElement.addEventListener('webglcontextrestored', () => this.pictureBack?.(true));
        this.renderer.outputColorSpace = THREE.SRGBColorSpace;
        // Neutral tone mapping keeps saturated paint its own colour; the filmic curve turned
        // bright reds and blues pale in daylight.
        this.renderer.toneMapping = THREE.NeutralToneMapping;
        this.renderer.toneMappingExposure = 0.98;
        this.renderer.shadowMap.enabled = this.quality.shadows > 0;
        this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
        this.renderer.shadowMap.autoUpdate = false;       // see draw()
        this.container.appendChild(this.renderer.domElement);

        this.scene = new THREE.Scene();
        this.scene.background = new THREE.Color(info.sky || '#93b9c4');
        this.scene.fog = new THREE.Fog(info.sky || '#93b9c4', 170, 640);
        const room = new RoomEnvironment();
        const generator = new THREE.PMREMGenerator(this.renderer);
        this.environment = generator.fromScene(room, 0.04).texture;
        room.dispose();
        generator.dispose();
        this.scene.environment = this.environment;
        this.scene.environmentIntensity = 0.24;
        this.camera = new THREE.PerspectiveCamera(64, width / height, 0.1, 1900);
        this.hemisphere = new THREE.HemisphereLight(0xd8e8f3, 0x45483e, 1.8);
        this.scene.add(this.hemisphere);
        this.sun = new THREE.DirectionalLight(0xffe1c2, 3.1);
        this.sun.castShadow = this.quality.shadows > 0;
        this.sun.shadow.mapSize.set(this.quality.shadows || 512, this.quality.shadows || 512);
        const extent = SHADOW_EXTENT;
        Object.assign(this.sun.shadow.camera, { left: -extent, right: extent, top: extent, bottom: -extent, near: 1, far: 420 });
        this.sun.shadow.bias = -0.0003;
        this.sun.shadow.normalBias = 0.04;
        this.sun.shadow.radius = 2.2;          // softer edges
        this.scene.add(this.sun, this.sun.target);
        this.fill = new THREE.DirectionalLight(0x9bc8ea, 0.62);
        this.fill.position.set(120, 58, -130);
        this.scene.add(this.fill);
        // A key light for the actors, made now and left dark: adding a light later would make
        // the renderer rebuild every material.
        if (this.story) {
            this.sceneLight = new THREE.SpotLight(0xfff0dc, 0, 16, 0.75, 0.8, 1.6);
            this.sceneLight.userData.level = this.condition.headlights ? 90 : 26;
            this.scene.add(this.sceneLight, this.sceneLight.target);
        }
    }

    // The rivals of this race (the event's field, or the default one) with their vehicles decided.
    field() {
        if (!this.rivalField) {
            const rivals = this.event?.rivals ?? ROAD_RIVALS.map((rival, index) => ({ ...rival, profile: RIVAL_PROFILES[index % RIVAL_PROFILES.length] }));
            // A rival with no machine named gets one of the player's own class: grids are only
            // ever mixed by an event that lists the vehicles itself.
            const own = ROAD_VEHICLES.filter((item) => item.type === this.vehicleInfo.type);
            this.rivalField = rivals.map((rival, index) => ({ ...rival, vehicleId: rival.vehicleId || own[(index + 1) % own.length].id }));
        }
        return this.rivalField;
    }

    vehiclesInRace() {
        return new Set([this.vehicleInfo.id, ...this.field().map((rival) => rival.vehicleId)]);
    }

    createRacers() {
        const info = this.trackInfo;
        const config = this.event;
        const gradeIndex = Object.keys(GRADE_PACE).indexOf(info.grade);
        const pace = config?.pace ?? GRADE_PACE[info.grade] ?? 1;
        const power = config?.power ?? 0.94 + Math.max(0, gradeIndex) * 0.055;
        const rivals = this.field();
        const total = rivals.length + 1;
        const playerSlot = Math.min(config?.playerSlot ?? PLAYER_GRID_SLOT, total - 1);
        let aiIndex = 0;
        for (let slot = 0; slot < total; slot += 1) {
            const isPlayer = slot === playerSlot;
            const rival = isPlayer ? null : rivals[aiIndex];
            const vehicleInfo = isPlayer ? this.vehicleInfo
                : ROAD_VEHICLES.find((item) => item.id === rival.vehicleId);
            const spec = buildVehicleSpec(vehicleInfo, isPlayer ? this.upgrades : {}, { gravity: this.model.gravity, power: isPlayer ? 1 : power * (rival.power || 1) });
            const id = isPlayer ? 'player' : `rival_${aiIndex}`;
            const name = isPlayer ? 'YOU' : rival.name;
            const vehicle = new Vehicle(this.physics, spec, { id, name, isPlayer });
            const slotPose = gridSlot(this.model, slot);
            vehicle.place(slotPose.x, slotPose.y + 0.35, slotPose.z, slotPose.forward, 0);
            vehicle.hold = true;
            vehicle.nitro = isPlayer ? 0.3 : 0.2;
            this.physics.addVehicle(vehicle);
            const visual = createVehicleVisual(this.vehicleAssets.get(vehicleInfo.id), { paint: isPlayer ? this.paint : rival.paint, spec, castShadow: this.quality.shadows > 0, simple: this.quality.simpleMaterials,
                figure: this.riderFigure, who: isPlayer ? null : (rival.who || rival.name), vehicleId: vehicleInfo.id });
            this.scene.add(visual.root);
            const ground = contactShadow(vehicleInfo.type === 'BIKE' ? 0.75 : vehicleInfo.dims.width, vehicleInfo.dims.length || 2.4);
            visual.root.add(ground);
            const tracker = new ProgressTracker(this.model, vehicle);
            const driver = isPlayer ? null : new AIDriver({ track: this.model, vehicle, tracker, personality: rival.profile, pace, seed: slot + 3 });
            const nitroFx = new NitroEffect(this.scene, visual, { exhausts: vehicleInfo.dims.exhausts, isPlayer, glow: this.glow });
            const racer = {
                id, name, isPlayer, vehicle, visual, tracker, driver, nitroFx, spec, info: vehicleInfo,
                lap: 1, finished: false, finishTime: null, lastLapTime: 0, laps: [], rank: slot + 1,
                pos: new THREE.Vector3(), quat: new THREE.Quaternion(),
                smokeTimer: 0, wasWrecked: false, crew: isPlayer ? 'YOU' : rival.crew,
                police: Boolean(rival?.police), eliminated: false, eliminatedAt: null, beacon: null,
                paint: isPlayer ? this.paint : rival.paint, shattered: false, burning: 0, ground, riderAnimation: null
            };
            if (racer.police) racer.beacon = this.addBeacon(visual, vehicleInfo);
            if (this.condition.headlights) racer.lights = this.addLights(visual, vehicleInfo, isPlayer);
            racer.body = visual.materials.find((material) => material.userData.lamps)?.userData.lamps || null;
            this.racers.push(racer);
            if (isPlayer) this.player = racer;
            else aiIndex += 1;
        }
    }

    // Headlamps and a tail light for the dusk city routes. The player's machine also carries a
    // real spotlight, so its beam falls on the road, walls and traffic the way a headlight does.
    // The tail light brightens under braking (see updateVisuals).
    addLights(visual, vehicleInfo, isPlayer) {
        const bike = vehicleInfo.type === 'BIKE';
        const front = bike ? 1.18 : vehicleInfo.dims.length / 2 - 0.12;
        const rear = bike ? -1.2 : -vehicleInfo.dims.length / 2;
        const height = bike ? 1.02 : 0.58;
        const lamp = (color, intensity, x, y, z, width) => {
            const mesh = new THREE.Mesh(new THREE.BoxGeometry(width, 0.09, 0.06),
                new THREE.MeshStandardMaterial({ color: 0x111111, emissive: color, emissiveIntensity: intensity }));
            mesh.position.set(x, y, z);
            visual.lean.add(mesh);
            return mesh;
        };
        // A model with its own lamps (the street cars) lights those; the rest get lamp bars.
        let tail = visual.materials.filter((material) => /Lamp_Tail/.test(material.name)).map((material) => ({ material }));
        if (visual.materials.some((material) => material.userData.lamps)) tail = [];
        else if (!tail.length) {
            if (bike) lamp(0xfff1d6, 3.5, 0, height, front, 0.2);
            else for (const side of [0.5, -0.5]) lamp(0xfff1d6, 3.5, side, height, front, 0.26);
            tail = bike ? [lamp(0xff2418, 3, 0, 0.98, rear, 0.18)] : [lamp(0xff2418, 3, 0, 0.72, rear, 0.9)];
        }
        let beam = null;
        let mount = null;
        if (isPlayer) {
            // The headlight lives in the scene, not inside the car model, and is dimmed rather
            // than hidden. Hiding a light (or the model it sits in, which blinks after a respawn)
            // changes how many lights the scene has, and the renderer then rebuilds every
            // material: the game froze for a moment on each wreck and recovery.
            beam = new THREE.SpotLight(0xfff0d8, HEADLIGHT, 90, 0.5, 0.9, 1.5);
            beam.position.set(0, height + 0.15, front);
            beam.target.position.set(0, -0.4, front + 30);
            mount = new THREE.Group();
            mount.add(beam, beam.target);
            this.scene.add(mount);
        }
        return { tail, beam, mount };
    }

    // Red and blue roof lights for a pursuit unit; updateVisuals flashes them.
    addBeacon(visual, vehicleInfo) {
        const height = vehicleInfo.type === 'BIKE' ? 1.75 : 1.45;
        const make = (color, x) => {
            const light = new THREE.Mesh(new THREE.BoxGeometry(0.34, 0.14, 0.24),
                new THREE.MeshStandardMaterial({ color: 0x111111, emissive: color, emissiveIntensity: 0 }));
            light.position.set(x, height, 0.1);
            visual.lean.add(light);
            return light;
        };
        return [make(0xff2a2a, 0.22), make(0x2a6bff, -0.22)];
    }

    buildMinimapPath() {
        const track = this.model;
        const points = [];
        const step = Math.max(1, Math.floor(track.count / 110));
        let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity;
        for (let i = 0; i < track.count; i += step) {
            points.push([track.x[i], track.z[i]]);
            minX = Math.min(minX, track.x[i]); maxX = Math.max(maxX, track.x[i]);
            minZ = Math.min(minZ, track.z[i]); maxZ = Math.max(maxZ, track.z[i]);
        }
        const span = Math.max(maxX - minX, maxZ - minZ) || 1;
        this.minimap = { minX, minZ, span, cx: (minX + maxX) / 2, cz: (minZ + maxZ) / 2 };
        return points.map(([x, z]) => [0.5 + (x - this.minimap.cx) / span * 0.9, 0.5 - (z - this.minimap.cz) / span * 0.9]);
    }

    toMinimap(x, z) {
        const m = this.minimap;
        return [0.5 + (x - m.cx) / m.span * 0.9, 0.5 - (z - m.cz) / m.span * 0.9];
    }

    // ------------------------------------------------------------------------------ control
    ensureAudio() {
        this.audio.ensure();
        this.audio.resume();
    }

    setInput(name, pressed) {
        if (pressed) this.ensureAudio();
        if (name === 'reset') {
            if (pressed) this.requestReset();
            return;
        }
        if (!(name in this.input)) return;
        // A tap of nitro just as the lights go out. Holding it down beforehand does not count.
        if (name === 'boost' && pressed && this.started && !this.launchTried && this.elapsed > 0 && this.elapsed < 1.5) {
            this.launchTried = true;
            if (this.elapsed <= PERFECT_START) {
                this.player.vehicle.launchTime = 1.1;
                this.player.vehicle.nitro = Math.min(1, this.player.vehicle.nitro + 0.12);
                this.score += 250;
                this.showToast('PERFECT START', 'nitro', 1.5);
                this.audio.nitroPickup();
            }
        }
        this.input[name] = pressed;
    }

    // Analogue steering (-1 right .. 1 left) and pedals (0..1) from a gamepad.
    setAnalog({ steer = 0, throttle = 0, brake = 0 } = {}) {
        const clean = (value, lo) => (Number.isFinite(value) ? Math.min(1, Math.max(lo, value)) : 0);
        this.analog.steer = clean(steer, -1);
        this.analog.throttle = clean(throttle, 0);
        this.analog.brake = clean(brake, 0);
        if (this.analog.throttle > 0.1 || this.analog.brake > 0.1) this.ensureAudio();
    }

    // Plays scenes over the scene as it stands (before the start, or after the finish) and
    // resolves when they are over. onLine is told each line as it begins, null at the end.
    async playScene(lines, onLine) {
        if (!this.director || !lines.length || this.disposed) return;
        const rival = this.racers.find((racer) => !racer.isPlayer && racer.name === this.story.rival) || null;
        if (this.finished) this.returnToGrid(rival);
        this.cinematic = true;
        this.skipScene = false;
        this.ensureAudio();
        this.audio.setMuted(true);
        this.director.begin({ playerRacer: this.player, rivalRacer: rival });
        voice.preload(lines.map((line) => line.id));
        for (const line of lines) {
            if (this.skipScene || this.disposed) break;
            this.director.cut(line.shot, line.who, line.seconds + 0.5);
            onLine?.(line);
            await voice.say(line);
            if (this.skipScene || this.disposed) break;
            // A beat between lines, cut short by a click.
            await new Promise((resolve) => { this.nextLine = resolve; window.setTimeout(resolve, 380); });
        }
        this.nextLine = null;
        this.cinematic = false;
        if (this.disposed) return;
        this.director.end();
        onLine?.(null);
        if (!this.finished) {
            this.cameraRig.snap(this.player.vehicle.position, this.player.vehicle.forward);
            this.audio.setMuted(false);
        }
    }

    // The crew chief's last word as the results come up. It outlives the race itself.
    signOff(kind) {
        this.radio?.say(kind);
        this.radio = null;
    }

    // Click: on to the next line. Skip: straight to the race.
    advanceScene(all = false) {
        if (!this.cinematic) return;
        if (all) this.skipScene = true;
        voice.stop();
        this.nextLine?.();
    }

    // After the flag, the two rivals pull up on the grid for the closing scene.
    returnToGrid(rival) {
        for (const racer of this.racers) {
            const staged = racer === this.player || racer === rival;
            racer.offStage = !staged;
            if (!staged) continue;
            if (racer.visual.riderDetached) this.rejoinRider(racer);
            racer.bikeDown = null;
            racer.burning = 0;
            racer.visual.motion = {};
            const slot = gridSlot(this.model, racer === this.player ? 1 : 0);
            racer.vehicle.recover();
            racer.vehicle.ghostTimer = 0;
            racer.vehicle.place(slot.x, slot.y + racer.restHeight, slot.z, slot.forward, 0);
            racer.vehicle.nitroActive = false;
        }
        this.traffic?.hide();
    }

    // One beep per count of the start countdown.
    countBeep() {
        this.ensureAudio();
        this.audio.countdown(false);
    }

    setVolume(volume) {
        this.audio.setVolume(volume);
    }

    setPaused(value) {
        const paused = Boolean(value);
        if (!paused && !this.started) this.startRace();
        this.paused = paused;
        this.lastFrame = performance.now();
        if (paused) {
            Object.keys(this.input).forEach((key) => { this.input[key] = false; });
            this.setAnalog();
        }
        this.audio.setMuted(paused);
    }

    startRace() {
        this.started = true;
        for (const racer of this.racers) racer.vehicle.hold = racer.eliminated;
        this.clock = 0;
        if (this.resume) {
            // Carrying on after a lost picture: everybody gets their speed back.
            for (const saved of this.resume.racers) {
                const racer = this.racers.find((item) => item.id === saved.id);
                if (!racer || racer.eliminated) continue;
                const { position: p, forward } = racer.vehicle;
                racer.vehicle.place(p.x, p.y, p.z, forward, saved.speed);
                racer.vehicle.grantGhost(1.5);
            }
            this.showToast('CARRY ON!', 'good', 1.1);
            this.audio.countdown(true);
            return;
        }
        this.lapStart = 0;
        this.trackside?.startLights(false);
        this.showToast('GO!', 'good', 1.1);
        this.audio.countdown(true);
        this.audio.crowd(1);
    }

    // Test hook: let the AI drive the player's car (profile: aggression 0).
    setAutopilot(enabled, skill = 0.97) {
        if (!enabled) { this.autopilot = null; return; }
        const racer = this.player;
        this.autopilot = new AIDriver({
            track: this.model, vehicle: racer.vehicle, tracker: racer.tracker,
            personality: { aggression: 0, skill }, pace: 1, seed: 99
        });
    }

    requestReset() {
        if (!this.started || this.finished || this.resetCooldown > 0) return;
        this.resetCooldown = 1.5;
        const racer = this.player;
        const { vehicle, tracker } = racer;
        placeOnRoad(this.model, vehicle, tracker.s + 2, Math.max(-6, Math.min(6, tracker.lane)), 0, { ghost: 2.2 });
        tracker.relocate();
        this.showToast('BACK ON TRACK', 'info', 1.2);
    }

    showToast(text, kind = 'info', seconds = 1.4) {
        this.toast = { text, kind, timer: seconds };
    }

    showBanner(text, sub = '', kind = 'takedown', seconds = 1.8) {
        this.banner = { text, sub, kind, timer: seconds };
    }

    // ------------------------------------------------------------------------------ main loop
    frame(now) {
        if (this.disposed || this.pictureGone) return;
        this.resize();                     // costs nothing unless the space for the picture has changed
        const elapsed = Math.max(0, (now - this.lastFrame) / 1000);
        const delta = Math.min(MAX_FRAME_TIME, elapsed);
        this.lastFrame = now;
        this.tick(delta);
        this.draw();
        this.adaptResolution(elapsed);
        this.animationFrame = requestAnimationFrame(this.frame);
    }

    draw() {
        // Shadows are redrawn every other frame: at speed the difference is invisible, and the
        // shadow pass is about a third of the cost of a frame.
        this.frameCount = (this.frameCount || 0) + 1;
        this.renderer.shadowMap.needsUpdate = this.frameCount % 2 === 0;
        if (this.look) this.look.render();
        else this.renderer.render(this.scene, this.camera);
        this.drawn = (this.drawn || 0) + 1;
        this.checkPicture();
        if (this.drawWaiters?.length) this.drawWaiters.splice(0).forEach((go) => go());
    }

    // Resolves once another frame has really been drawn: the start countdown waits for this, so a
    // slow machine never counts down over a picture that is not there yet.
    nextPicture() {
        if (this.disposed || this.pictureGone) return Promise.resolve();
        return new Promise((go) => { (this.drawWaiters ||= []).push(go); });
    }

    // Everything the first frame needs, done behind the loading screen: shaders built, the canvas
    // the size of the page, and a frame drawn that has something in it.
    async firstPicture() {
        const patience = (promise, ms) => Promise.race([promise, new Promise((go) => { setTimeout(go, ms); })]);
        await patience(this.renderer.compileAsync(this.scene, this.camera).catch(() => {}), 12000);
        for (let attempt = 0; attempt < 24 && !this.disposed && !this.pictureGone; attempt += 1) {
            this.resize();
            this.updateVisuals(1, 0);
            this.renderer.shadowMap.needsUpdate = true;
            this.frameCount = 1;
            this.draw();
            const settled = this.container.clientWidth === this.size.width && this.container.clientHeight === this.size.height;
            const wide = this.size.width > 40 && this.size.height > 40;
            if (settled && wide && attempt > 0 && !pictureIsBlack(this.renderer)) break;
            await patience(new Promise((go) => { requestAnimationFrame(go); }), 120);
        }
    }

    // Is there anything to see? Looked at on the first frames and every few seconds after. If the
    // picture is black, first the film effects go, then the race is rebuilt on a lighter level.
    checkPicture() {
        const watch = this.watch || (this.watch = { frame: 0, next: 4, black: 0 });
        watch.frame += 1;
        if (watch.frame < watch.next || this.pictureGone) return;
        watch.next = watch.frame + (watch.frame < 60 ? 12 : 240);
        // Cutscenes may fade through black on purpose.
        if (this.look?.film && this.look.film.state.fade < 0.9) return;
        if (!pictureIsBlack(this.renderer)) { watch.black = 0; return; }
        watch.black += 1;
        watch.next = watch.frame + 3;
        if (watch.black < 3) return;
        watch.black = 0;
        if (this.look?.film && !this.renderer.getContext().isContextLost()) {
            console.warn('The picture is black: drawing without film effects.');
            this.look.dropFilm();
            this.quality.film = false;
            // The photographed sky and the light from it go through the same kind of buffer: use a
            // plain sky, and daylight that does not depend on it.
            const sky = this.condition.fog ?? 0x9cc3e6;
            this.scene.background = new THREE.Color(sky);
            this.scene.environment = null;
            for (const material of new Set(this.racers.flatMap((racer) => racer.visual.materials))) material.envMap = null;
            this.hemisphere.intensity = Math.max(1.6, this.hemisphere.intensity * 3);
            return;
        }
        this.pictureLost('black');
    }

    pictureLost(reason) {
        if (this.pictureGone) return;
        this.pictureGone = true;
        console.warn(`The 3D picture was ${reason === 'lost' ? 'taken away by the browser' : 'black'}.`);
        const state = this.started && !this.finished ? this.snapshot() : null;
        this.paused = true;
        this.audio.setMuted(true);
        this.drawWaiters?.splice(0).forEach((go) => go());
        // A lost context usually comes back within a second. Wait for that: a new canvas made before
        // the graphics chip is ready again would only be lost too.
        const back = new Promise((go) => { this.pictureBack = go; setTimeout(() => go(false), reason === 'lost' ? 3000 : 0); });
        this.onPictureTrouble?.();
        back.then((restored) => { if (!this.disposed) this.onPictureLost?.(reason, state, restored); });
    }

    // Where everybody is and what they have earned, so that a race can be set up again exactly
    // here on a new canvas (a graphics context that was taken away does not come back whole).
    snapshot() {
        return {
            elapsed: this.elapsed, lapStart: this.lapStart, bestLap: this.bestLap, score: this.score, coins: this.coins, takedowns: this.takedowns,
            driftPoints: this.driftPoints, wrecks: this.wrecks, nextCut: this.nextCut, launchTried: true, finishOrder: this.finishOrder.map((racer) => racer.id),
            racers: this.racers.map((racer) => ({
                id: racer.id, s: racer.tracker.s, lane: racer.tracker.lane, lapOffset: racer.tracker.lapOffset, speed: Math.max(0, racer.vehicle.speed),
                nitro: racer.vehicle.nitro, health: Math.max(0.3, racer.vehicle.health), lap: racer.lap, laps: racer.laps, finished: racer.finished, finishTime: racer.finishTime,
                eliminated: racer.eliminated, eliminatedAt: racer.eliminatedAt
            }))
        };
    }

    restore({ racers, finishOrder, ...race }) {
        Object.assign(this, race);
        for (const saved of racers) {
            const racer = this.racers.find((item) => item.id === saved.id);
            if (!racer) continue;
            const { vehicle, tracker } = racer;
            placeOnRoad(this.model, vehicle, saved.s, saved.lane, 0, { ghost: 2 });
            tracker.reset();
            tracker.lapOffset = saved.lapOffset;
            tracker.total = saved.lapOffset * this.model.length + tracker.s;
            Object.assign(vehicle, { nitro: saved.nitro, health: saved.health, hold: true });
            Object.assign(racer, { lap: saved.lap, laps: saved.laps, finished: saved.finished, finishTime: saved.finishTime, eliminated: saved.eliminated, eliminatedAt: saved.eliminatedAt });
            if (saved.eliminated) vehicle.grantGhost(1e9);
        }
        for (let i = 0; i < 60; i += 1) this.physics.step();
        this.finishOrder = finishOrder.map((id) => this.racers.find((racer) => racer.id === id)).filter(Boolean);
        this.cameraRig.snap(this.player.vehicle.position, this.player.vehicle.forward);
    }

    // Keeps the race smooth on any machine: if frames are taking too long the picture is drawn
    // at a lower resolution, and sharpened again when there is headroom.
    adaptResolution(elapsed) {
        if (this.paused || elapsed <= 0 || elapsed > 0.5 || (typeof document !== 'undefined' && document.hidden)) return;
        const perf = this.perf || (this.perf = { time: 0, frames: 0, hold: 0, good: 0 });
        perf.time += elapsed;
        perf.frames += 1;
        perf.hold = Math.max(0, perf.hold - elapsed);
        if (perf.time < 1.5) return;
        const fps = perf.frames / perf.time;
        perf.time = 0;
        perf.frames = 0;
        const highest = Math.min(window.devicePixelRatio || 1, this.quality.maxRatio || this.quality.pixelRatio, perf.ceiling || 9);
        const lowest = Math.min(highest, this.quality.minRatio || 0.8);
        const current = this.renderScale;
        let next = current;
        if (fps < 50) {
            // Remember what was too much, so the picture does not keep hunting up and down.
            perf.ceiling = Math.max(lowest, current - 0.05);
            next = Math.max(lowest, current - (fps < 36 ? 0.3 : 0.15));
            perf.hold = 12;
            perf.good = 0;
        } else if (fps > 57 && perf.hold === 0) {
            perf.good += 1;
            if (perf.good >= 3) { next = Math.min(highest, current + 0.15); perf.good = 0; perf.hold = 5; }
        } else perf.good = 0;
        if (Math.abs(next - current) < 0.01) return;
        this.renderScale = next;
        if (this.look?.film) this.look.film.setPixelRatio(next);
        else { this.renderer.setPixelRatio(next); this.size.stale = true; this.resize(); }
    }

    tick(delta) {
        this.frameTime = delta;
        this.clock += delta;
        if (!this.paused && !this.finished) {
            this.accumulator += delta;
            let steps = 0;
            while (this.accumulator >= FIXED_DT && steps < MAX_STEPS_PER_FRAME) {
                this.fixedStep();
                this.accumulator -= FIXED_DT;
                steps += 1;
            }
            if (steps === MAX_STEPS_PER_FRAME) this.accumulator = 0;
            this.afterSteps(delta);
        }
        const alpha = this.paused || this.finished ? 1 : this.accumulator / FIXED_DT;
        this.updateVisuals(alpha, this.paused ? 0 : delta);
    }

    // Test hook: simulates `seconds` of game time without requestAnimationFrame, which hidden
    // browser tabs throttle to about 1 fps.
    advance(seconds, { render = true, frameDt = 1 / 60 } = {}) {
        for (let t = 0; t < seconds - 1e-9; t += frameDt) this.tick(frameDt);
        if (render) this.draw();
    }

    fixedStep() {
        this.stepCount += 1;
        if (this.stepCount % 2 === 0) this.updateControllers(FIXED_DT * 2);
        // Traffic waits for the green light with everyone else.
        if (this.started) this.traffic?.step(FIXED_DT, this.player.tracker.s, this.racers);
        this.physics.step();
    }

    updateControllers(dt) {
        const ctx = { started: this.started, elapsed: this.elapsed, racers: this.racers, me: null, player: this.player };
        for (const racer of this.racers) racer.tracker.update(dt);
        if (this.started) updateDraft(this.racers, this.model.length, dt);
        for (const racer of this.racers) {
            if (racer.isPlayer && this.autopilot) {
                ctx.me = racer;
                this.autopilot.update(dt, ctx);
            } else if (racer.isPlayer) {
                const input = racer.vehicle.input;
                const live = this.started && !this.finished;
                const digitalSteer = (this.input.left ? 1 : 0) - (this.input.right ? 1 : 0);
                this.steerInput = Math.min(1, Math.max(-1, digitalSteer + this.analog.steer));
                input.throttle = live ? Math.max(this.input.accelerate ? 1 : 0, this.analog.throttle) : 0;
                input.brake = live ? Math.max(this.input.brake ? 1 : 0, this.analog.brake) : 0;
                input.steer = live ? this.steerInput : 0;
                // Brake assist: far too fast for the corner ahead, so lift and brake a little.
                // Never while drifting or boosting, which are the player's own decisions.
                if (live && this.assistOn && !this.input.drift && !this.input.boost && racer.vehicle.speed > 14) {
                    this.assist ??= buildAssist(this.model, racer.vehicle);
                    const help = this.assist.correct(racer.tracker.s, racer.vehicle.speed);
                    if (help.lift) { input.throttle = 0; input.brake = Math.max(input.brake, help.brake); }
                }
                input.nitro = live && this.input.boost;
                input.handbrake = live && this.input.drift;
            } else {
                ctx.me = racer;
                racer.driver.update(dt, ctx);
            }
        }
    }

    afterSteps(dt) {
        if (this.started) this.elapsed += dt;
        this.resetCooldown = Math.max(0, this.resetCooldown - dt);
        this.toast.timer = Math.max(0, this.toast.timer - dt);
        this.banner.timer = Math.max(0, this.banner.timer - dt);
        this.damageFlash = Math.max(0, this.damageFlash - dt * 2.5);
        this.handleEvents(this.collisions.update(dt));
        this.updateRecovery(dt);
        this.updatePickups();
        this.updateRaceState(dt);
        this.updatePlayerRewards(dt);
        if (this.started && !this.finished) {
            const p = this.player;
            this.radio?.update(dt, {
                elapsed: this.elapsed, rank: p.rank, total: this.racers.filter((racer) => !racer.eliminated).length, lap: p.lap, laps: this.openRoad ? 1 : this.raceLength,
                airTime: p.vehicle.airborne ? p.vehicle.airTime : 0, nitro: p.vehicle.nitro, drifting: p.vehicle.drifting,
                solo: this.racers.length < 2 || this.event?.type === 'drift' || this.event?.type === 'takedown', pursuit: this.event?.type === 'pursuit'
            });
        }
        this.nitroPickups.update(dt, this.clock);
        this.coinField?.update(dt, this.clock);
        this.hudTimer -= dt;
        if (this.hudTimer <= 0) {
            this.hudTimer = 1 / 14;
            this.publishHUD();
        }
    }

    // ------------------------------------------------------------------------------ rules
    updateRecovery(dt) {
        for (const racer of this.racers) {
            const { vehicle, tracker } = racer;
            if (racer.eliminated) continue;
            // A crashed bike stays down until its rider has run back and climbed on.
            const riderAway = racer.info.type === 'BIKE' && racer.visual.riderDetached && !racer.riderBack;
            if (riderAway && vehicle.mode === 'wrecked') vehicle.wreckTimer = Math.max(vehicle.wreckTimer, 0.05);
            if (racer.riderBack && vehicle.mode === 'wrecked') vehicle.wreckTimer = Math.min(vehicle.wreckTimer, 0);
            if (needsRecovery(vehicle)) {
                if (vehicle.invalid && import.meta.env.DEV) console.warn(`[physics] ${racer.id} had a non-finite or disabled body; repaired`);
                recoverVehicle(this.model, tracker, vehicle);
                tracker.relocate();
                if (racer.isPlayer) this.showToast('BACK IN THE RACE', 'info', 1.2);
            }
            const stranded = !riderAway && (tracker.offRoadTime > 3 || vehicle.flippedTime > 2.2);
            if (racer.isPlayer) {
                // Stuck means trying to drive and getting nowhere; a player who simply stops is left alone.
                const pushing = vehicle.input.throttle > 0.1 || vehicle.input.brake > 0.1;
                const stuck = this.started && !this.finished && pushing && vehicle.stillTime > 0 && !vehicle.hold && vehicle.mode === 'ok';
                this.stuckTime = stuck ? this.stuckTime + dt : 0;
                if (stranded || this.stuckTime > 3) { this.stuckTime = 0; this.requestReset(); }
            } else if (racer.driver.needsRespawn || stranded) {
                racer.driver.needsRespawn = false;
                placeOnRoad(this.model, vehicle, tracker.s + 6, 0, 18);
                tracker.relocate();
            }
        }
    }

    updatePickups() {
        const time = this.clock;
        for (const racer of this.racers) {
            if (racer.vehicle.mode !== 'ok') continue;
            const item = this.nitroPickups.collect(racer.vehicle.position, time);
            if (item) {
                racer.vehicle.nitro = Math.min(1, racer.vehicle.nitro + NITRO_PICKUP_GAIN);
                if (racer.isPlayer) {
                    this.showToast('NITRO CANISTER  +35%', 'nitro', 1.3);
                    this.audio.nitroPickup();
                    this.burst(item.position, 0x4db8ff, 26, 9);
                    this.score += 100;
                }
            }
        }
        if (this.coinField && this.started) {
            const taken = this.coinField.collect(this.player.vehicle.position, time);
            for (const coin of taken) {
                this.coins += 1;
                this.score += 50;
                this.audio.coin();
                this.coinTimer = 0.35;
                this.burst(coin, 0xffd25a, 14, 5);
            }
            if (taken.length) this.showToast(`ROAD COIN${this.coins > 1 ? ` ×${this.coins}` : ''}`, 'coin', 0.9);
        }
    }

    // Sparkle burst of additive particles around a point.
    burst(point, hex, count, speed) {
        const color = new THREE.Color(hex);
        const px = point.x, py = (point.y ?? 0) + (point.isVector3 ? 0 : 0), pz = point.z;
        for (let i = 0; i < count; i += 1) {
            const a = Math.random() * Math.PI * 2;
            const e = Math.random() * 1.2 - 0.2;
            const s = speed * (0.4 + Math.random() * 0.8);
            this.particles.spawn(px, py, pz, Math.cos(a) * s, 2 + e * s * 0.5, Math.sin(a) * s,
                0.5 + Math.random() * 0.4, 0.22, 0.02, 1, color.r, color.g, color.b, 7, 1.2);
        }
    }

    sparks(x, y, z, direction, count, intensity = 1) {
        for (let i = 0; i < count; i += 1) {
            const speed = (4 + Math.random() * 12) * intensity;
            const spread = 0.6;
            this.particles.spawn(x, y, z,
                direction.x * speed + (Math.random() - 0.5) * speed * spread,
                direction.y * speed + 1.5 + Math.random() * 4 * intensity,
                direction.z * speed + (Math.random() - 0.5) * speed * spread,
                0.28 + Math.random() * 0.4, 0.12 + Math.random() * 0.12, 0.02, 1,
                1, 0.55 + Math.random() * 0.4, 0.12, 14, 0.4);
        }
    }

    handleEvents(events) {
        for (const ev of events) {
            if (import.meta.env.DEV) {
                const involvesPlayer = ev.vehicle === this.player.vehicle || ev.a === this.player.vehicle || ev.b === this.player.vehicle
                    || ev.attacker === this.player.vehicle || ev.victim === this.player.vehicle;
                if (involvesPlayer) {
                    this.eventLog.push({ t: +this.elapsed.toFixed(2), type: ev.type, severity: ev.severity && +ev.severity.toFixed(2),
                        impulse: ev.impulseSpeed && +ev.impulseSpeed.toFixed(1), closing: ev.closing && +ev.closing.toFixed(1),
                        hp: +this.player.vehicle.health.toFixed(3), speed: +this.player.vehicle.speedAbs.toFixed(1) });
                    if (this.eventLog.length > 300) this.eventLog.shift();
                }
            }
            if (ev.vehicle === this.player.vehicle || ev.a === this.player.vehicle || ev.b === this.player.vehicle) { this.nearMisses?.contact(); this.missChain = 0; }
            if (ev.type === 'wall' || ev.type === 'hazard') {
                const racer = this.racers.find((r) => r.vehicle === ev.vehicle);
                if (!racer) continue;
                const v = ev.vehicle;
                const side = Math.sign(racer.tracker.lane) || 1;
                const out = { x: v.left.x * side, y: 0.1, z: v.left.z * side };
                const kind = ev.type === 'hazard' ? 1.2 : 0.8;
                this.sparks(v.position.x + out.x * 1.15, v.position.y + 0.55, v.position.z + out.z * 1.15,
                    { x: -v.forward.x * 0.4, y: 0.2, z: -v.forward.z * 0.4 }, Math.round(6 + ev.severity * 16), kind);
                if (racer.isPlayer) {
                    this.cameraRig.addShake(0.2 + ev.severity * 0.7);
                    this.damageFlash = Math.min(1, this.damageFlash + ev.severity * 0.7);
                    if (ev.severity > 0.35) this.audio.impact(ev.severity); else this.audio.scrape();
                    if (ev.type === 'hazard') this.showToast(`${ev.hazard?.style ? ev.hazard.style.toUpperCase() : 'OBSTACLE'} HIT`, 'bad', 1.2);
                }
                // A hard hit sends a moving traffic vehicle spinning out of its lane.
                if (this.traffic && ev.hazard?.style === 'traffic' && ev.impulseSpeed > 5) {
                    this.traffic.knock(ev.hazard, v.velocity);
                    this.sparks(ev.hazard.group.position.x, ev.hazard.group.position.y + 0.8, ev.hazard.group.position.z, { x: 0, y: 0.5, z: 0 }, 18, 1.2);
                }
            } else if (ev.type === 'vehicle') {
                const involvesPlayer = ev.a === this.player.vehicle || ev.b === this.player.vehicle;
                this.sparks(ev.point.x, ev.point.y, ev.point.z, { x: 0, y: 0.4, z: 0 }, Math.round(8 + ev.severity * 18), 1.1);
                if (involvesPlayer) {
                    this.cameraRig.addShake(0.15 + ev.severity * 0.6);
                    this.audio.impact(Math.min(1.2, ev.severity));
                    this.damageFlash = Math.min(1, this.damageFlash + ev.severity * 0.5);
                }
            } else if (ev.type === 'takedown') {
                this.onTakedown(ev);
            } else if (ev.type === 'destroyed') {
                const racer = this.racers.find((r) => r.vehicle === ev.vehicle);
                if (racer?.info.type !== 'BIKE') this.explosion(ev.vehicle.position);
                if (racer?.isPlayer) { this.showBanner('WRECKED', 'Your vehicle took too much damage', 'wrecked', 2); this.audio.wrecked(); this.cameraRig.addShake(1); this.countWreck(); }
            }
        }
    }

    onTakedown(ev) {
        const attacker = this.racers.find((r) => r.vehicle === ev.attacker);
        const victim = this.racers.find((r) => r.vehicle === ev.victim);
        if (victim?.info.type !== 'BIKE') this.explosion(ev.victim.position, 0.7);
        if (attacker?.isPlayer) {
            this.takedowns += 1;
            this.score += 500;
            attacker.vehicle.nitro = Math.min(1, attacker.vehicle.nitro + 0.3);
            this.showBanner('TAKEDOWN!', `${victim?.name ?? 'Rival'} wrecked  +30% nitro`, 'takedown', 2);
            this.audio.takedown();
            this.radio?.say('takedown');
            this.cameraRig.addShake(0.8);
        } else if (victim?.isPlayer) {
            this.showBanner('TAKEN DOWN', `by ${attacker?.name ?? 'a rival'}`, 'wrecked', 2);
            this.countWreck();
            this.audio.wrecked();
            this.cameraRig.addShake(1);
            this.damageFlash = 1;
        }
    }

    explosion(point, scale = 1) {
        for (let i = 0; i < 26 * scale; i += 1) {
            const a = Math.random() * Math.PI * 2;
            const s = (3 + Math.random() * 9) * scale;
            this.particles.spawn(point.x, point.y + 0.8, point.z, Math.cos(a) * s, 3 + Math.random() * 6, Math.sin(a) * s,
                0.45 + Math.random() * 0.5, 0.4, 0.04, 1, 1, 0.5 + Math.random() * 0.3, 0.1, 9, 1);
        }
        for (let i = 0; i < 14 * scale; i += 1) {
            this.smoke.spawn(point.x + (Math.random() - 0.5), point.y + 0.6, point.z + (Math.random() - 0.5),
                (Math.random() - 0.5) * 4, 1 + Math.random() * 2.5, (Math.random() - 0.5) * 4,
                1.2 + Math.random() * 0.8, 1.2, 4.5, 0.5, 0.2, 0.2, 0.22, -0.3, 0.8);
        }
    }

    updateRaceState(dt) {
        const track = this.model;
        const goal = this.raceLength * track.length;
        for (const racer of this.racers) {
            const lap = Math.min(this.raceLength, Math.max(1, Math.floor(racer.tracker.total / track.length) + 1));
            if (lap > racer.lap) {
                if (racer.isPlayer) {
                    const lapTime = this.elapsed - this.lapStart;
                    this.lapStart = this.elapsed;
                    racer.laps.push(lapTime);
                    this.bestLap = this.bestLap === null ? lapTime : Math.min(this.bestLap, lapTime);
                    if (!this.openRoad) this.showToast(`LAP ${lap}`, 'info', 1.2);
                }
                racer.lap = lap;
            }
            if (!racer.finished && racer.tracker.total >= goal && this.started) {
                racer.finished = true;
                racer.finishTime = this.elapsed;
                this.finishOrder.push(racer);
            }
        }
        this.ranking = this.computeRanking();
        if (this.player.finished && !this.finished) this.finishRace();
        if (!this.finished) this.updateEvent();
        void dt;
    }

    // Rules that end a career event some other way than crossing the line.
    updateEvent() {
        const config = this.event;
        if (!config || !this.started) return;
        if (config.timeLimit && this.elapsed >= config.timeLimit) {
            this.timedOut = true;
            this.finishRace();
            return;
        }
        if (config.interval && this.elapsed >= this.nextCut) {
            this.nextCut += config.interval;
            const running = this.ranking.filter((racer) => !racer.eliminated);
            const last = running[running.length - 1];
            if (last) this.eliminate(last);
            if (!this.finished && running.length - 1 <= 1) this.finishRace();
        }
    }

    eliminate(racer) {
        racer.eliminated = true;
        racer.eliminatedAt = this.elapsed;
        this.ranking = this.computeRanking();
        if (racer.isPlayer) {
            this.showBanner('ELIMINATED', 'You were in last place', 'wrecked', 2);
            this.finishRace();
            return;
        }
        // Parked, intangible and hidden for the rest of the event.
        racer.vehicle.hold = true;
        racer.vehicle.grantGhost(1e9);
        this.showToast(`${racer.name.toUpperCase()} IS OUT`, 'bad', 1.6);
        this.audio.countdown(false);
    }

    // Pursuit events end when the player has been wrecked three times.
    countWreck() {
        this.wrecks += 1;
        this.radio?.say('wreck');
        if (this.event?.type === 'pursuit' && this.wrecks >= 3 && !this.finished) {
            this.busted = true;
            this.finishRace();
        }
    }

    // The line under the lap counter that says how the event is going.
    objective() {
        const config = this.event;
        if (!config) return null;
        const left = (seconds) => `${Math.floor(Math.max(0, seconds) / 60)}:${String(Math.floor(Math.max(0, seconds) % 60)).padStart(2, '0')}`;
        switch (config.type) {
            case 'timeTrial': return { label: 'TARGET', value: `${config.targets[2]}s`, sub: `${config.targets[1]}s · ${config.targets[0]}s` };
            case 'drift': return { label: 'DRIFT POINTS', value: Math.round(this.driftPoints).toLocaleString(), sub: this.driftPoints < 1 && this.elapsed > 4 ? 'HOLD DRIFT WHILE STEERING' : `★ ${config.targets.join(' · ')}` };
            case 'takedown': return { label: 'TAKEDOWNS', value: String(this.takedowns), sub: `★ ${config.targets.join(' · ')} · ${left(config.timeLimit - this.elapsed)} LEFT`, urgent: config.timeLimit - this.elapsed < 15 };
            case 'elimination': return { label: 'NEXT OUT IN', value: left(this.nextCut - this.elapsed), sub: `${this.racers.filter((racer) => !racer.eliminated).length} STILL RUNNING`, urgent: this.player.rank === this.racers.filter((racer) => !racer.eliminated).length };
            case 'pursuit': return { label: 'WRECKS', value: `${this.wrecks} / 3`, sub: 'THREE AND YOU ARE BUSTED', urgent: this.wrecks >= 2 };
            case 'duel': return { label: 'DUEL', value: config.bossName.toUpperCase(), sub: this.player.rank === 1 ? 'YOU LEAD' : 'YOU TRAIL', urgent: this.player.rank !== 1 };
            default: return null;
        }
    }

    computeRanking() {
        const order = [...this.racers];
        order.sort((a, b) => {
            // Eliminated racers rank below everyone still running, latest out first.
            if (a.eliminated || b.eliminated) {
                if (a.eliminated && b.eliminated) return b.eliminatedAt - a.eliminatedAt;
                return a.eliminated ? 1 : -1;
            }
            if (a.finished && b.finished) return a.finishTime - b.finishTime;
            if (a.finished) return -1;
            if (b.finished) return 1;
            return b.tracker.total - a.tracker.total;
        });
        order.forEach((racer, index) => { racer.rank = index + 1; });
        return order;
    }

    updatePlayerRewards(dt) {
        const racer = this.player;
        const v = racer.vehicle;
        // Consume the landing latch (see Vehicle.afterStep) so no landing is missed or counted twice.
        const landed = v.landed;
        v.landed = false;
        if (!this.started || this.finished) return;
        // Threading past traffic at speed: nitro and points, more for each one in a row. Open roads only.
        this.missTime = Math.max(0, this.missTime - dt);
        if (!this.missTime) this.missChain = 0;
        for (const miss of this.nearMisses?.update(dt, racer, [...this.model.hazards, ...this.model.traffic], this.model.length) || []) {
            this.missChain = Math.min(5, this.missChain + 1);
            this.missTime = 6;
            v.nitro = Math.min(1, v.nitro + 0.05 + 0.015 * this.missChain);
            this.score += 100 * this.missChain;
            this.audio.buzz(18);
            this.showToast(`${miss.gap < 0.45 ? 'PAINT-SCRAPER' : 'NEAR MISS'}${this.missChain > 1 ? `  ×${this.missChain}` : ''}`, 'nitro', 1.1);
        }
        // A tow also trickles nitro, so sitting in it sets up the pass.
        if (v.draft > 0.35 && !v.nitroActive) v.nitro = Math.min(1, v.nitro + dt * 0.035 * v.draft);
        // Distance score and clean-driving nitro.
        this.score += Math.max(0, v.speed) * dt * 0.9;
        if (v.speed > 25 && !v.nitroActive) v.nitro = Math.min(1, v.nitro + dt * 0.006);
        if (v.drifting) {
            this.score += dt * v.speedAbs * 1.6;
            // Drift events score angle as well as speed.
            this.driftPoints += dt * v.speedAbs * (0.6 + Math.min(1, Math.abs(v.slipAngle) * 2));
        }
        else if (this.input.drift && v.speedAbs > 9 && Math.abs(v.slipAngle) > 0.09 && !v.airborne) {
            // The start and end of a slide count too, for less.
            this.driftPoints += dt * v.speedAbs * 0.5;
        }
        if (!v.drifting && this.driftWasActive && v.driftCharge > 0.12) {
            const reward = Math.min(0.32, v.driftCharge * 0.34);
            v.nitro = Math.min(1, v.nitro + reward);
            this.score += Math.round(v.driftCharge * 700);
            this.showToast(`DRIFT BONUS  +${Math.round(reward * 100)}% NITRO`, 'nitro', 1.3);
            v.driftCharge = 0;
        }
        if (!v.drifting && !this.driftWasActive) v.driftCharge = Math.max(0, v.driftCharge - dt * 0.4);
        this.driftWasActive = v.drifting;
        this.audioNitroStart = this.audioNitroStart ?? false;
        if (v.nitroActive && !this.audioNitroStart) this.audio.nitroStart();
        this.audioNitroStart = v.nitroActive;

        // Air time pays score; a landing kicks up dust and shakes the camera.
        if (landed) {
            if (v.lastAirTime > 0.45) {
                this.score += Math.round(v.lastAirTime * 220);
                this.showToast(`AIR ${v.lastAirTime.toFixed(1)}s`, 'good', 1.1);
            }
            this.audio.landing(v.landingImpact / 8);
            this.cameraRig.addShake(Math.min(0.7, v.landingImpact / 14));
            this.dust(v, Math.min(1, v.landingImpact / 9));
        }
    }

    dust(vehicle, strength) {
        for (const wheel of vehicle.wheels) {
            if (!wheel.grounded) continue;
            for (let i = 0; i < 4 * (1 + strength); i += 1) {
                this.smoke.spawn(wheel.hitPoint.x, wheel.hitPoint.y + 0.1, wheel.hitPoint.z,
                    (Math.random() - 0.5) * 6, 0.8 + Math.random() * 1.8, (Math.random() - 0.5) * 6,
                    0.8 + Math.random() * 0.5, 0.6, 2.4, 0.4, 0.75, 0.72, 0.68, -0.2, 2.2);
            }
        }
    }

    finishRace() {
        this.finished = true;
        const player = this.player;
        const position = player.rank;
        const credits = [900, 650, 480, 350, 250, 180, 120, 80, 50][position - 1] || 40;
        const health = Math.round(player.vehicle.health * 100);
        const cleanBonus = Math.round(health * 0.9);
        const placement = [1500, 1100, 800, 550, 400, 300, 200, 120, 80][position - 1] || 50;
        this.audio.setMuted(true);
        this.publishHUD();
        // The gap to the winner, for duels: positive when the player lost.
        const leader = this.ranking[0];
        const gap = leader === player ? 0 : leader.finished ? Math.max(0, this.elapsed - leader.finishTime) : null;
        this.onFinish?.({
            position,
            totalRacers: this.racers.length,
            time: player.finishTime ?? this.elapsed,
            eventType: this.event?.type || 'race',
            driftPoints: Math.round(this.driftPoints),
            wrecks: this.wrecks,
            busted: this.busted,
            timedOut: this.timedOut,
            gap,
            bestLap: this.bestLap,
            street: this.openRoad,
            credits: credits + cleanBonus + this.coins * 25 + this.takedowns * 60,
            coins: this.coins,
            takedowns: this.takedowns,
            score: Math.round(this.score + placement + cleanBonus * 4),
            damage: 100 - health,
            track: this.trackInfo,
            vehicle: this.vehicleInfo,
            standings: this.ranking.map((racer) => ({ name: racer.name, isPlayer: racer.isPlayer, time: racer.finishTime }))
        });
    }

    // ------------------------------------------------------------------------------ visuals
    updateVisuals(alpha, dt) {
        const time = this.clock;
        for (const racer of this.racers) {
            const { vehicle, visual } = racer;
            vehicle.pose(alpha, racer.pos, racer.quat);
            visual.root.position.copy(racer.pos);
            visual.root.quaternion.copy(racer.quat);
            updateVehicleVisual(visual, vehicle, dt || 0.016);
            // Ghost cars (just respawned) blink so they read as intangible.
            this.updateWreck(racer, dt);
            racer.ground.visible = !vehicle.airborne && vehicle.mode === 'ok';
            visual.root.visible = !racer.offStage && !racer.eliminated && !racer.shattered && (vehicle.ghostTimer <= 0 || Math.floor(time * 12) % 2 === 0);
            // Sculpted cars light their own lamps, day and night; brakes always show.
            if (racer.body) racer.body(this.condition.headlights ? 1 : 0.35, (this.condition.headlights ? 1 : 0.3) + (vehicle.braking ? 3 : 0));
            if (racer.lights) {
                const glow = vehicle.braking ? 14 : 3;
                for (const light of racer.lights.tail) light.material.emissiveIntensity = glow;
                if (racer.lights.beam) {
                    racer.lights.mount.position.copy(racer.pos);
                    racer.lights.mount.quaternion.copy(racer.quat);
                    racer.lights.beam.intensity = vehicle.mode === 'ok' && !racer.eliminated ? HEADLIGHT : 0;
                }
            }
            if (racer.beacon) {
                const phase = Math.floor(time * 6) % 2;
                racer.beacon[0].material.emissiveIntensity = phase ? 9 : 0.2;
                racer.beacon[1].material.emissiveIntensity = phase ? 0.2 : 9;
            }
            racer.nitroFx.update(dt, time, vehicle, this.camera, this.particles);
            if (!racer.eliminated) this.emitGroundEffects(racer, dt);
        }
        const p = this.player;
        const sun = this.sun;
        const sunOffset = this.look?.sunOffset || DAY_SUN_OFFSET;
        // The shadow follows the player in whole shadow-map texels, measured across the light.
        // Following smoothly makes every shadow edge crawl as the car moves.
        const texel = (SHADOW_EXTENT * 2) / (this.quality.shadows || 512);
        const toSun = _sunDir.copy(sunOffset).normalize();
        const across = _sunRight.crossVectors(_worldUp, toSun).normalize();
        const along = _sunUp.crossVectors(toSun, across);
        const r = Math.round(p.pos.dot(across) / texel) * texel;
        const u = Math.round(p.pos.dot(along) / texel) * texel;
        const anchor = _sunAnchor.copy(across).multiplyScalar(r).addScaledVector(along, u).addScaledVector(toSun, p.pos.dot(toSun));
        sun.position.copy(anchor).add(sunOffset);
        sun.target.position.copy(anchor);
        const speedRatio = Math.min(1, p.vehicle.speedAbs / (p.spec.engine.topSpeed * 1.2));
        const nitro = p.nitroFx.intensity;
        if (this.cinematic) this.director.update(this.frameTime || 0.016);
        else {
            this.cameraRig.room = this.roomBehind();
            this.cameraRig.update(dt || 0.016, p.vehicle, p.pos, { nitro, speedRatio });
        }
        this.look?.update();
        this.rain?.update(this.cinematic ? this.frameTime || 0.016 : dt, this.camera);
        this.trackside?.update(this.camera);
        if (this.probes) for (const racer of this.racers) this.probes.apply(racer, 1);
        this.traffic?.update(dt);
        this.wreckFx.update(dt);
        if (dt > 0) {
            this.particles.update(dt, this.camera, this.renderer.domElement.clientHeight);
            this.smoke.update(dt, this.camera, this.renderer.domElement.clientHeight);
        }
        // Engine / wind / nitro / squeal audio follows the player's car.
        const v = p.vehicle;
        const slide = Math.min(1, (Math.abs(v.slipAngle) - 0.08) * 3 + (v.drifting ? 0.35 : 0)) * (v.speedAbs > 8 ? 1 : 0);
        this.audio.update({
            rpm: v.rpm, throttle: this.started ? Math.max(0.1, v.input.throttle) : 0.1, running: !this.paused && !this.finished && this.ready,
            speedRatio, nitro, slip: Math.max(0, slide), airborne: v.airborne, gear: v.gear, siren: this.sirenLevel()
        });
    }

    // A bike crash, start to finish. The bike goes down on its side and scrapes to a stop
    // (Vehicle.afterStep). The rider is thrown clear, tumbles and slides on the leathers until
    // friction stops them, lies winded for a moment, pushes up, then runs back to wherever the
    // bike ended up, picks it up and climbs on. Only then is the bike back in the race
    // (updateRecovery waits for `racer.riderBack`).
    startRiderFall(racer) {
        const { visual, vehicle } = racer;
        const group = visual.riderGroup;
        if (!group || visual.riderDetached) return;
        group.updateWorldMatrix(true, true);
        this.scene.attach(group);
        visual.riderDetached = true;
        racer.riderBack = false;
        const v = vehicle.velocity;
        const forward = new THREE.Vector3(vehicle.forward.x, 0, vehicle.forward.z).normalize();
        const sideSign = Math.random() < 0.5 ? -1 : 1;
        const side = new THREE.Vector3(forward.z, 0, -forward.x).multiplyScalar(sideSign);
        const speed = Math.hypot(v.x, v.z);
        racer.riderAnimation = {
            phase: 'thrown',
            phaseTime: 0,
            elapsed: 0,
            gaitPhase: 0,
            side: sideSign,
            // Thrown off over the bars with nearly all of the bike's speed, and a little sideways.
            velocity: new THREE.Vector3(v.x * 0.82 + side.x * 2.2, 1.6 + Math.min(2.6, speed * 0.04), v.z * 0.82 + side.z * 2.2),
            // How the body turns while airborne and while rolling down the road.
            spin: new THREE.Vector3((Math.random() - 0.5) * 3, (Math.random() - 0.5) * 2.5, sideSign * (3 + Math.random() * 3)),
            ground: group.position.y,
            heading: Math.atan2(forward.x, forward.z),
            fallen: null
        };
        racer.bikeDown = { side: -sideSign, amount: 0 };
    }

    // Height of the ground under a point: the road surface if there is one, else the route.
    groundUnder(x, y, z, fallback) {
        const hit = this.physics.probe(x, y + 2.5, z, 0, -1, 0, 12);
        if (hit) return y + 2.5 - hit.toi;
        const near = this.model.project(x, z, -1, _riderNear);
        return near ? near.y : fallback;
    }

    updateRiderFall(racer, dt) {
        const state = racer.riderAnimation;
        const group = racer.visual.riderGroup;
        if (!state || !group || dt <= 0) return;
        state.elapsed += dt;
        state.phaseTime += dt;
        const p = group.position;
        const ground = this.groundUnder(p.x, p.y, p.z, state.ground);
        state.ground = ground;
        const flat = Math.hypot(state.velocity.x, state.velocity.z);
        const next = (phase) => { state.phase = phase; state.phaseTime = 0; };

        if (state.phase === 'thrown' || state.phase === 'sliding') {
            // Ballistic until the first impact, then tumbling and sliding: friction on the
            // leathers takes the speed off, and the body rolls slower as it slows.
            state.velocity.y -= this.model.gravity * dt;
            p.addScaledVector(state.velocity, dt);
            // Friction acts whenever the body is on or skipping just above the road.
            if (state.phase === 'sliding' && p.y <= ground + RIDER_LYING_HEIGHT + 0.35 && flat > 0) {
                const slowed = Math.max(0, flat - RIDER_SLIDE_FRICTION * dt) / flat;
                state.velocity.x *= slowed;
                state.velocity.z *= slowed;
            }
            if (p.y <= ground + RIDER_LYING_HEIGHT) {
                p.y = ground + RIDER_LYING_HEIGHT;
                if (state.phase === 'thrown') {
                    state.velocity.y = Math.max(0, -state.velocity.y * 0.25);     // a small bounce
                    next('sliding');
                    this.sparks(p.x, ground + 0.1, p.z, { x: 0, y: 0.6, z: 0 }, 6, 0.6);
                } else state.velocity.y = Math.max(0, state.velocity.y);
            }
            this.keepRiderNear(racer, state, p);
            if (state.phase === 'thrown') {
                // In the air the body turns freely.
                _riderSpin.setFromEuler(_riderEuler.set(state.spin.x * dt, state.spin.y * dt, state.spin.z * dt));
                group.quaternion.multiply(_riderSpin);
            } else {
                // On the road the body lies flat along the way it is sliding and rolls along its
                // length, slower as it slows.
                if (flat > 0.5) state.slideHeading = Math.atan2(state.velocity.x, state.velocity.z);
                state.roll = (state.roll || 0) + state.spin.z * Math.min(1, flat / 12) * dt;
                group.quaternion.slerp(flatPose(state.slideHeading ?? state.heading, state.roll), Math.min(1, dt * 10));
            }
            if (state.phase === 'sliding' && flat < 0.6 && state.phaseTime > 0.4) {
                state.velocity.set(0, 0, 0);
                // Come to rest flat on the back or the front, whichever the roll is nearer.
                const yaw = state.slideHeading ?? state.heading;
                state.fallen = flatPose(yaw, Math.round((state.roll || 0) / Math.PI) * Math.PI).clone();
                state.heading = yaw;
                next('lying');
            }
        } else if (state.phase === 'lying') {
            group.quaternion.slerp(state.fallen, Math.min(1, dt * 6));
            p.y += (ground + RIDER_LYING_HEIGHT - p.y) * Math.min(1, dt * 10);
            if (state.phaseTime > RIDER_WINDED) next('rising');
        } else if (state.phase === 'rising') {
            // Push up onto the knees, then stand: the body pivots up from the ground.
            const t = THREE.MathUtils.smoothstep(state.phaseTime / RIDER_GET_UP, 0, 1);
            const standing = _riderTarget.setFromAxisAngle(_worldUpRider, this.headingToBike(racer, p));
            group.quaternion.copy(state.fallen).slerp(standing, t);
            p.y = ground + RIDER_LYING_HEIGHT + (RIDER_STANDING_HEIGHT - RIDER_LYING_HEIGHT) * t;
            if (state.phaseTime >= RIDER_GET_UP) next('running');
        } else if (state.phase === 'running') {
            // A real run: accelerate over a few strides, ease off before reaching the bike.
            const target = this.bikeGrip(racer, 1.5);
            const dx = target.x - p.x;
            const dz = target.z - p.z;
            const distance = Math.hypot(dx, dz);
            const pace = Math.min(RIDER_RUN_SPEED, 1.6 + state.phaseTime * 6.5, 1.1 + distance * 2.4);
            if (distance > 0.05) {
                const step = Math.min(distance, pace * dt);
                p.x += (dx / distance) * step;
                p.z += (dz / distance) * step;
            }
            state.gaitPhase += (dt * pace * Math.PI * 2) / strideOf(Math.min(1, pace / RIDER_RUN_SPEED));
            const heading = distance > 0.3 ? Math.atan2(dx, dz) : this.headingToBike(racer, p);
            _riderTarget.setFromAxisAngle(_worldUpRider, heading);
            group.quaternion.slerp(_riderTarget, Math.min(1, dt * 9));
            p.y = ground + RIDER_STANDING_HEIGHT;
            state.pace = pace;
            if (distance < RIDER_REACH) next('lifting');
            if (state.phaseTime > RIDER_RUN_LIMIT) next('lifting');          // never strand a racer
        } else if (state.phase === 'lifting') {
            // Haul the bike upright, stepping in as it rises, then swing a leg over.
            const lift = THREE.MathUtils.smoothstep(state.phaseTime / RIDER_LIFT, 0, 1);
            const mount = THREE.MathUtils.clamp((state.phaseTime - RIDER_LIFT) / RIDER_MOUNT, 0, 1);
            const seated = THREE.MathUtils.smoothstep(mount, 0.35, 1);
            const beside = this.bikeGrip(racer, 1.5 - lift * 0.87);
            beside.y = ground;
            const seat = _riderSeat.copy(racer.visual.riderHomePosition || _riderSeat.set(0, 0, 0)).applyMatrix4(racer.visual.lean.matrixWorld);
            p.lerp(beside.lerp(seat, seated), Math.min(1, dt * 14));
            _riderTarget.setFromAxisAngle(_worldUpRider, this.headingToBike(racer, p)).slerp(racer.quat, THREE.MathUtils.smoothstep(mount, 0.05, 0.6));
            group.quaternion.slerp(_riderTarget, Math.min(1, dt * 10));
            if (racer.bikeDown) racer.bikeDown.lift = lift;
            if (mount >= 1) racer.riderBack = true;
            racer.visual.rider?.climb({ lift, mount, bike: racer.visual.lean, side: -(racer.bikeDown?.side || state.mountSide || 1) }, dt);
            state.mountSide = racer.bikeDown?.side || state.mountSide;
            return;
        }
        if (racer.riderAnimation) racer.visual.rider?.fall(state, dt, { getUp: RIDER_GET_UP, runSpeed: RIDER_RUN_SPEED });
    }

    // A thrown rider stays on the road (the barriers stop them) and within sight of the bike,
    // so the run back is a few seconds however hard the crash.
    keepRiderNear(racer, state, p) {
        const near = this.model.project(p.x, p.z, -1, _riderNear);
        const edge = this.model.halfWidth + 1.2;
        if (near && Math.abs(near.lane) > edge) {
            const back = this.model.roadPoint(near.s, Math.sign(near.lane) * edge, _riderEdge);
            p.x = back.x;
            p.z = back.z;
            state.velocity.x *= 0.6;
            state.velocity.z *= 0.6;
        }
        const dx = p.x - racer.pos.x;
        const dz = p.z - racer.pos.z;
        const gap = Math.hypot(dx, dz);
        if (gap > RIDER_MAX_GAP) {
            p.x = racer.pos.x + (dx / gap) * RIDER_MAX_GAP;
            p.z = racer.pos.z + (dz / gap) * RIDER_MAX_GAP;
            state.velocity.x *= 0.5;
            state.velocity.z *= 0.5;
        }
    }

    // Where the rider goes: beside the bike on the side it fell to, `out` metres from its middle.
    bikeGrip(racer, out = 0) {
        return _riderGrip.set(-(racer.bikeDown?.side || racer.riderAnimation?.mountSide || 1) * out, 0, out ? -0.02 : 0.05).applyQuaternion(racer.quat).add(racer.pos);
    }

    headingToBike(racer, from) {
        const target = this.bikeGrip(racer);
        return Math.atan2(target.x - from.x, target.z - from.z);
    }

    // The fallen bike lies on its side until the rider hauls it up.
    poseFallenBike(racer, dt) {
        const down = racer.bikeDown;
        if (!down) return;
        const lying = racer.vehicle.mode === 'wrecked' && !down.lift ? 1 : 1 - (down.lift || 0);
        down.amount += (lying - down.amount) * Math.min(1, dt * (lying > down.amount ? 6 : 10));
        racer.visual.lean.rotation.z = down.side * BIKE_LYING_ANGLE * down.amount;
        if (racer.vehicle.mode !== 'wrecked' && down.amount < 0.02) racer.bikeDown = null;
    }

    rejoinRider(racer) {
        const group = racer.visual.riderGroup;
        if (!group || !racer.visual.riderDetached) return;
        racer.visual.root.updateWorldMatrix(true, true);
        racer.visual.lean.attach(group);
        group.position.copy(racer.visual.riderHomePosition || new THREE.Vector3());
        group.quaternion.copy(racer.visual.riderHomeQuaternion || new THREE.Quaternion());
        group.scale.copy(racer.visual.riderHomeScale || new THREE.Vector3(1, 1, 1));
        racer.visual.motion = {};
        racer.visual.riderDetached = false;
        racer.riderAnimation = null;
        racer.riderBack = false;
    }

    // A car rolls and smokes. A bike slides down and its rider is animated independently.
    updateWreck(racer, dt) {
        const { vehicle } = racer;
        const wrecked = vehicle.mode === 'wrecked';
        if (wrecked && !racer.wasWrecked) {
            if (racer.info.type === 'BIKE') {
                this.startRiderFall(racer);
            } else {
                racer.burning = 60;
            }
        }
        if (!wrecked && racer.wasWrecked) {
            if (racer.info.type === 'BIKE') this.rejoinRider(racer);
            racer.burning = Math.min(racer.burning || 0, 0.8);    // the fire dies as it rejoins
        }
        if (racer.riderAnimation) this.updateRiderFall(racer, dt);
        if (racer.bikeDown) this.poseFallenBike(racer, dt);
        racer.wasWrecked = wrecked;
        if (racer.burning > 0 && dt > 0) {
            racer.burning -= dt;
            const p = racer.pos;
            for (let i = 0; i < 3; i += 1) {
                // Flames: bright, rising, short-lived. Smoke: dark and slow, drifting up behind.
                this.particles.spawn(p.x + (Math.random() - 0.5) * 1.6, p.y + 0.5 + Math.random() * 0.5, p.z + (Math.random() - 0.5) * 2.4,
                    (Math.random() - 0.5) * 1.5, 2.5 + Math.random() * 3, (Math.random() - 0.5) * 1.5,
                    0.35 + Math.random() * 0.35, 0.9, 0.15, 0.9, 1, 0.45 + Math.random() * 0.3, 0.08, -1.5, 0.6);
            }
            if (Math.random() < dt * 22) {
                this.smoke.spawn(p.x + (Math.random() - 0.5), p.y + 1.2, p.z + (Math.random() - 0.5),
                    (Math.random() - 0.5) * 1.2, 2.2 + Math.random() * 1.5, (Math.random() - 0.5) * 1.2,
                    1.6 + Math.random() * 0.9, 0.9, 4.2, 0.5, 0.07, 0.07, 0.07, -0.4, 0.4);
            }
        }
    }

    // How close the nearest pursuit unit is, 0 (none within 120 m) to 1 (alongside).
    sirenLevel() {
        let nearest = Infinity;
        for (const racer of this.racers) {
            if (!racer.police) continue;
            nearest = Math.min(nearest, Math.hypot(racer.pos.x - this.player.pos.x, racer.pos.z - this.player.pos.z));
        }
        return nearest === Infinity ? 0 : Math.max(0, 1 - nearest / 120) * 0.85 + 0.15;
    }

    emitGroundEffects(racer, dt) {
        if (!dt) return;
        const { vehicle } = racer;
        if (vehicle.mode !== 'ok' || vehicle.speedAbs < 9) { for (let i = 2; i < 4; i += 1) this.skids.release(`${racer.id}${i}`); return; }
        const sliding = vehicle.drifting || (Math.abs(vehicle.slipAngle) > 0.16) || (vehicle.input.handbrake && vehicle.speedAbs > 14);
        vehicle.wheels.forEach((wheel, index) => {
            const key = `${racer.id}${index}`;
            if (!wheel.grounded || !sliding || wheel.def.front) { this.skids.release(key); return; }
            this.skids.add(key, wheel.hitPoint, wheel.normal, vehicle.velocity.x, vehicle.velocity.z);
            racer.smokeTimer += dt;
            const rate = racer.isPlayer ? 1 / 46 : 1 / 22;
            if (racer.smokeTimer > rate) {
                racer.smokeTimer = 0;
                this.smoke.spawn(wheel.hitPoint.x, wheel.hitPoint.y + 0.15, wheel.hitPoint.z,
                    -vehicle.velocity.x * 0.08 + (Math.random() - 0.5), 0.6 + Math.random() * 1.2, -vehicle.velocity.z * 0.08 + (Math.random() - 0.5),
                    0.9 + Math.random() * 0.6, 0.7, 3.2, 0.34, 0.86, 0.86, 0.9, -0.15, 1.1);
            }
        });
        if (vehicle.health < 0.3) {
            if (Math.random() < dt * 14) {
                this.smoke.spawn(vehicle.position.x + vehicle.forward.x * 1.4, vehicle.position.y + 0.9, vehicle.position.z + vehicle.forward.z * 1.4,
                    0, 1.6, 0, 1.1, 0.5, 2.6, 0.45, 0.15, 0.15, 0.15, -0.5, 0.3);
            }
        }
    }

    // ------------------------------------------------------------------------------ HUD
    publishHUD(initial = false) {
        const player = this.player;
        if (!player) return;
        const v = player.vehicle;
        const t = player.tracker;
        const ranking = this.ranking || this.computeRanking();
        const leaderboard = ranking.map((racer) => ({
            name: racer.name, isPlayer: racer.isPlayer, place: racer.rank, finished: racer.finished,
            gap: Math.round(racer.tracker.total - t.total), wrecked: racer.vehicle.mode === 'wrecked' || racer.eliminated,
            police: racer.police
        }));
        const dots = this.racers.filter((racer) => !racer.eliminated).map((racer) => ({
            isPlayer: racer.isPlayer, pos: this.toMinimap(racer.vehicle.position.x, racer.vehicle.position.z), wrecked: racer.vehicle.mode === 'wrecked', police: racer.police
        }));
        const topSpeed = player.spec.engine.topSpeed * player.spec.engine.nitroTopSpeed;
        this.onHUD?.({
            loading: initial,
            speed: Math.round(v.speedAbs * 3.6),
            speedRatio: Math.min(1, v.speedAbs / topSpeed),
            gear: v.reversing || v.speed < -0.5 ? 'R' : String(v.gear),
            rpm: v.rpm,
            wrongWay: t.wrongWayTime > 0.8 && this.started,
            reversing: v.speed < -1.5 || v.reversing,
            position: player.rank,
            totalRacers: this.racers.length,
            lap: player.lap,
            totalLaps: this.raceLength,
            street: this.openRoad,
            toGo: Math.max(0, this.raceLength * this.model.length - Math.max(0, t.total)),
            timed: this.raceLength >= 99,
            objective: this.objective(),
            time: this.elapsed,
            damage: Math.round((1 - v.health) * 100),
            boost: Math.round(v.nitro * 100),
            nitroActive: v.nitroActive,
            score: Math.round(this.score),
            coins: this.coins,
            takedowns: this.takedowns,
            drifting: v.drifting,
            driftCharge: v.driftCharge,
            draft: Math.round((v.draft || 0) * 10) / 10,
            airtime: v.airborne && v.airTime > 0.25,
            airTime: v.airborne ? v.airTime : 0,
            recovering: v.mode === 'wrecked',
            ghost: v.ghostTimer > 0,
            progress: this.event?.timeLimit ? Math.min(1, this.elapsed / this.event.timeLimit)
                : Math.max(0, Math.min(1, t.total / (this.raceLength * this.model.length))),
            toast: this.toast.timer > 0 ? { text: this.toast.text, kind: this.toast.kind } : null,
            banner: this.banner.timer > 0 ? { text: this.banner.text, sub: this.banner.sub, kind: this.banner.kind } : null,
            damageFlash: this.damageFlash,
            leaderboard,
            dots,
            radio: this.radio?.line || null,
            started: this.started
        });
    }

    // ------------------------------------------------------------------------------ misc
    // Setting the size of a canvas wipes it, so the picture is drawn again in the same breath:
    // otherwise every turn of a phone, or a switch to full screen, would show a black frame.
    resize() {
        if (!this.renderer || !this.camera || !this.container || this.pictureGone) return;
        const width = this.container.clientWidth;
        const height = this.container.clientHeight;
        // Mid-rotation a page can be laid out to nothing for a moment: keep the last good size.
        if (width < 2 || height < 2) return;
        if (this.size && this.size.width === width && this.size.height === height && !this.size.stale) return;
        this.size = { width, height };
        this.renderer.setSize(width, height);
        this.camera.aspect = width / height;
        this.camera.updateProjectionMatrix();
        this.look?.resize(width, height);
        if (this.drawn) this.draw();
    }

    // How far back the camera can go before it is inside the nose of whoever is right behind (on
    // the grid, or in a queue). At speed there is always room.
    roomBehind() {
        const { vehicle } = this.player;
        if (vehicle.speedAbs > 16) return Infinity;
        const f = vehicle.forward, l = vehicle.left, at = vehicle.position;
        let room = Infinity;
        for (const racer of this.racers) {
            if (racer === this.player || racer.eliminated) continue;
            const p = racer.vehicle.position;
            const dx = p.x - at.x, dz = p.z - at.z;
            const back = -(dx * f.x + dz * f.z);
            const side = Math.abs(dx * l.x + dz * l.z);
            const nose = back - (racer.info.dims.length || 4.6) / 2;
            if (nose > 2.5 && nose < 14 && side < (racer.info.dims.width || 1.9) / 2 + 1.1) room = Math.min(room, nose - 0.55);
        }
        return room;
    }

    // Vehicles on the road that are not in the race: driving, and stalled.
    civilians() {
        return this.traffic ? { driving: this.traffic.vehicles.length, stalled: this.traffic.stalled.length } : { driving: 0, stalled: 0 };
    }

    // Snapshot used by the automated play-tests.
    debugState() {
        const p = this.player;
        const v = p.vehicle;
        return {
            speedKmh: Math.round(v.speedAbs * 3.6), speed: v.speed, lane: p.tracker.lane, s: p.tracker.s, total: p.tracker.total,
            lap: p.lap, rank: p.rank, grounded: v.groundedCount, airborne: v.airborne, nitro: v.nitro, nitroActive: v.nitroActive,
            health: v.health, coins: this.coins, takedowns: this.takedowns, wrongWay: p.tracker.wrongWayTime, mode: v.mode,
            position: { x: v.position.x, y: v.position.y, z: v.position.z }, up: v.up.y, steerAngle: v.steerAngle,
            drifting: v.drifting, started: this.started, paused: this.paused, finished: this.finished,
            eventKind: this.openRoad ? 'street' : 'closed-circuit', racers: this.racers.length, civilians: this.civilians()
        };
    }

    // Idempotent and failure-proof: React calls this from an effect cleanup, and an exception
    // there would take the whole UI down with it.
    dispose() {
        if (this.disposeDone) return;
        this.disposeDone = true;
        this.disposed = true;
        const safely = (label, fn) => {
            try { fn(); } catch (error) { console.warn(`[game] cleanup step "${label}" failed`, error); }
        };
        safely('frame', () => cancelAnimationFrame(this.animationFrame));
        safely('resize', () => this.resizeObserver?.disconnect());
        safely('audio', () => this.audio?.dispose());
        safely('debug hook', () => { if (typeof window !== 'undefined' && window.__trl?.game === this) delete window.__trl; });
        for (const racer of this.racers || []) {
            safely('nitro effect', () => racer.nitroFx?.dispose());
            safely('vehicle visual', () => racer.visual?.dispose());
        }
        safely('coins', () => this.coinField?.dispose());
        safely('nitro pickups', () => this.nitroPickups?.dispose());
        safely('particles', () => this.particles?.dispose());
        safely('smoke', () => this.smoke?.dispose());
        safely('skid marks', () => this.skids?.dispose());
        safely('glow texture', () => this.glow?.dispose());
        safely('traffic', () => this.traffic?.dispose());
        safely('wreckage', () => this.wreckFx?.dispose());
        safely('voices', () => { voice.onDuck = null; this.radio?.dispose(); this.nextLine?.(); });
        safely('actors', () => this.director?.dispose());
        safely('trackside', () => this.trackside?.dispose());
        safely('rain', () => this.rain?.dispose());
        safely('reflections', () => this.probes?.dispose());
        safely('city look', () => this.look?.dispose());
        safely('physics', () => this.physics?.dispose());
        safely('environment', () => this.environment?.dispose());
        safely('renderer', () => {
            if (!this.renderer) return;
            this.renderer.dispose();
            // Browsers allow only a handful of live WebGL contexts; give this one back now.
            this.renderer.forceContextLoss();
            this.renderer.domElement.remove();
        });
        safely('scene', () => this.scene?.clear());
    }
}
