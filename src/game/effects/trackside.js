import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { buildRacingLine } from '../ai/racingLine.js';
import { heightField } from './roadDressing.js';
import { loadImage, once, tiled } from './cityLook.js';

// Turns a road into a race circuit: grandstands and crowds, the start gantry with its lights,
// floodlights, marshal posts, tyre walls and arrow boards at the corners, braking boards,
// advertising along the barriers, catch fencing, painted kerbs and the dark rubbered-in line.
// The pieces come from tools/blender/build_circuit_kit.py; where they go is worked out from
// the route, so every circuit, old or new, gets the same treatment.

const BASE = import.meta.env.BASE_URL || '/';
const loadKit = () => once('kit', () => new GLTFLoader().loadAsync(`${BASE}models/kit/circuit_kit.glb`).then((gltf) => gltf.scene));
export const preloadTrackside = () => Promise.allSettled([loadKit(), loadImage('boards')]);

const STAND_FROM = -62;        // metres before and after the line that belong to the crowd
const STAND_TO = 96;
const CHUNK = 160;

const seeded = (seed) => { let state = seed >>> 0; return () => { state = (state * 1664525 + 1013904223) >>> 0; return state / 4294967296; }; };

// Corners: stretches where the road bends tighter than `radius` metres.
export function findCorners(model, radius = 120) {
    const corners = [];
    let open = null;
    const limit = 1 / radius;
    for (let i = 0; i < model.count; i += 1) {
        const k = model.kappa[i];
        if (Math.abs(k) > limit) {
            if (!open || Math.sign(k) !== open.turn) { open = { from: model.s[i], to: model.s[i], turn: Math.sign(k), peak: 0 }; corners.push(open); }
            open.to = model.s[i];
            open.peak = Math.max(open.peak, Math.abs(k));
        } else if (open && model.s[i] - open.to > 8) open = null;
    }
    return corners.filter((corner) => corner.to - corner.from > 10);
}

// Trees do not grow in the grandstands.
export function clearForCrowd(meta, model) {
    if (!meta.trees) return;
    meta.trees = meta.trees.filter((tree) => {
        const near = model.project(tree.position[0], tree.position[2], -1, {});
        if (!near || Math.abs(near.lane) > 36) return true;
        const s = near.s > model.length / 2 ? near.s - model.length : near.s;
        return s < STAND_FROM - 6 || s > STAND_TO + 6;
    });
}

function canvasTexture(size, draw, { repeat = true, colour = true } = {}) {
    const canvas = document.createElement('canvas');
    canvas.width = size[0];
    canvas.height = size[1];
    draw(canvas.getContext('2d'), size[0], size[1]);
    const texture = new THREE.CanvasTexture(canvas);
    if (repeat) texture.wrapS = texture.wrapT = THREE.RepeatWrapping;
    if (colour) texture.colorSpace = THREE.SRGBColorSpace;
    texture.anisotropy = 8;
    return texture;
}

export async function createTrackside({ scene, trackScene, meta, model, condition, shadows, detail = 1, street = false }) {
    const [kit, boardImage] = await Promise.all([loadKit(), loadImage('boards')]);
    const random = seeded(model.count * 7919 + Math.round(model.length));
    const half = meta.width / 2;
    const wall = half + (meta.guardrailOffset || 3);
    const city = meta.theme === 'city';
    const open = Boolean(meta.open) || !city;
    const owned = [];
    const own = (item) => { owned.push(item); return item; };
    const root = new THREE.Group();
    root.name = 'Trackside';
    scene.add(root);

    trackScene.updateMatrixWorld(true);
    const groundMeshes = [];
    trackScene.traverse((object) => {
        const name = object.material?.name || '';
        if (object.isMesh && /(_Ground_|_Terrain_)/.test(name)) groundMeshes.push(object);
        if (object.isMesh && /(_Start_Gate|_Start_Sign)/.test(name)) object.visible = false;
        // An open road is not a race track: no concrete walls, painted grid, neon signs or spectators.
        if (object.isMesh && street && /(_Barrier_|_Start_Checker|_Neon_Race|_Spectator_)/.test(name)) object.visible = false;
    });
    const ground = heightField(groundMeshes, 20);
    const corners = findCorners(model);
    const straightAhead = (s) => { const f = model.roadPoint(s, 0, {}); return f; };

    // ------------------------------------------------------------------ materials
    const boards = own(tiled(boardImage, { color: true, anisotropy: 8 }));
    boards.flipY = false;
    const strip = own(tiled(boardImage, { color: true, anisotropy: 8 }));
    const glow = 0.28 * condition.lamps;
    const materials = new Map();
    const dress = (source) => {
        if (materials.has(source.name)) return materials.get(source.name);
        const material = own(source.clone());
        if (source.name === 'Kit_Board') Object.assign(material, { map: boards, emissiveMap: boards, emissive: new THREE.Color(0xffffff), emissiveIntensity: glow, side: THREE.DoubleSide });
        if (source.name === 'Kit_Lamp') material.emissiveIntensity = 0.1 + 16 * Math.max(0, condition.lamps - 0.1);
        if (source.name === 'Kit_StartLamp') material.emissiveIntensity = 0;
        if (/Fabric|Flag/.test(source.name)) material.side = THREE.DoubleSide;
        materials.set(source.name, material);
        return material;
    };

    // ------------------------------------------------------------------ pieces
    const wanted = new Map();
    const put = (name, s, lane, { turn = 0, y = null, scale = 1, face = 'road', deep = 0 } = {}) => {
        const p = straightAhead(s);
        const x = p.x + p.lx * lane, z = p.z + p.lz * lane;
        const side = Math.sign(lane) || 1;
        let dx = -side * p.lx, dz = -side * p.lz;
        if (face === 'driver') { dx = -p.tx; dz = -p.tz; }
        const under = ground(x, z);
        const height = y ?? (under ? Math.max(p.y - 6, Math.min(p.y + 3, under.y)) : p.y);
        if (!wanted.has(name)) wanted.set(name, []);
        wanted.get(name).push({ x, y: height - deep, z, yaw: Math.atan2(dx, dz) + turn, scale });
    };
    // Is there level room for something `depth` metres deep behind the barrier here?
    const roomFor = (s, side, depth) => {
        for (const ds of [-11, 0, 11]) {
            const p = straightAhead(s + ds);
            for (const out of [wall + 2.5, wall + 2.5 + depth / 2, wall + 2.5 + depth]) {
                const x = p.x + p.lx * out * side, z = p.z + p.lz * out * side;
                const under = ground(x, z);
                if (!under || under.y > p.y + 1.1 || under.y < p.y - 5) return false;
                const other = model.project(x, z, -1, {});
                if (other && Math.abs(other.lane) < wall + 1.5) return false;
            }
        }
        return true;
    };
    const facades = [];
    if (city) trackScene.traverse((object) => { if (object.isMesh && /_Facade_/.test(object.material?.name || '')) facades.push(object); });
    const caster = new THREE.Raycaster();
    const clearance = (s, side) => {
        if (!facades.length) return 200;
        let nearest = 200;
        for (const ds of [-10, 0, 10]) {
            const p = straightAhead(s + ds);
            caster.set(new THREE.Vector3(p.x, p.y + 3, p.z), new THREE.Vector3(p.lx * side, 0, p.lz * side));
            caster.far = 60;
            const hit = caster.intersectObjects(facades, false)[0];
            if (hit) nearest = Math.min(nearest, hit.distance);
        }
        return nearest;
    };
    const stand = (s, side) => {
        const p = straightAhead(s);
        if (clearance(s, side) > wall + 13.5 && roomFor(s, side, 10)) { put('Kit_Grandstand', s, side * (wall + 2.2), { y: p.y }); return true; }
        return false;
    };

    if (!street) {
        // The start: gantry, stands on both sides, tents behind, floodlights at the ends.
        put('Kit_Gantry', 1.5, 0, { face: 'driver', y: straightAhead(1.5).y });
        for (const side of [1, -1]) {
            for (let s = STAND_FROM + 14; s <= STAND_TO - 12; s += 25.5) {
                if (!stand(s, side)) {
                    put('Kit_Crowd', s - 6, side * (wall + 1.6));
                    put('Kit_Crowd', s + 6, side * (wall + 1.6));
                }
            }
            for (const s of [STAND_FROM - 4, STAND_TO + 4]) for (let k = 0; k < 3; k += 1) put('Kit_Flag', s + k * 3, side * (wall + 1.4), { scale: 1 });
            for (const s of [STAND_FROM - 2, 16, STAND_TO + 2]) if (condition.headlights || open) put('Kit_LightTower', s, side * (wall + 1.2));
        }
        // Every corner: tyres and arrows on the outside, distance boards on the way in, marshals.
        let lastPost = -1000;
        for (const corner of corners) {
            const outside = -corner.turn;
            const middle = (corner.from + corner.to) / 2;
            const tight = corner.peak > 1 / 85;
            for (let s = corner.from - 4; s < corner.to + 14; s += 4.05) put('Kit_TyreWall', s, outside * (wall - 0.15), { y: straightAhead(s).y });
            if (tight) {
                for (let s = corner.from + 2; s < corner.to + 6; s += 13) put(corner.turn > 0 ? 'Kit_ArrowLeft' : 'Kit_ArrowRight', s, outside * (wall + 0.9), { y: straightAhead(s).y + 0.75 });
                for (const distance of [150, 100, 50]) {
                    const s = corner.from - distance;
                    const crowded = corners.some((other) => other !== corner && s > other.from - 5 && s < other.to + 5);
                    if (!crowded) put(`Kit_Brake${distance}`, s, outside * (wall + 0.8), { face: 'driver', y: straightAhead(s).y + 0.1 });
                }
            }
            if (middle - lastPost > 130) { put('Kit_MarshalPost', corner.from - 9, outside * (wall + 1.1)); lastPost = middle; }
            if (tight && open && middle > STAND_TO + 40 && middle < model.length + STAND_FROM - 40 && random() < 0.75) {
                if (!stand(corner.from - 6, outside)) put('Kit_Crowd', corner.from - 2, outside * (wall + 1.6));
            } else put('Kit_Crowd', corner.to + 16, outside * (wall + 1.6));
            if (condition.lamps > 0.5 && open) put('Kit_LightTower', middle, outside * (wall + 1.5));
        }
        for (let s = STAND_TO + 60; s < model.length - 80; s += 120 + random() * 60) if (random() < 0.8) put('Kit_Crowd', s, (random() < 0.5 ? -1 : 1) * (wall + 1.6));
    }

    const clusters = [];
    const dummy = new THREE.Object3D();
    let startLamp = null;
    for (const [name, list] of wanted) {
        const piece = kit.getObjectByName(name);
        if (!piece) continue;
        const parts = [];
        piece.traverse((object) => { if (object.isMesh) parts.push(object); });
        const cells = new Map();
        for (const item of list) {
            const key = `${Math.floor(item.x / CHUNK)},${Math.floor(item.z / CHUNK)}`;
            if (!cells.has(key)) cells.set(key, []);
            cells.get(key).push(item);
        }
        for (const items of cells.values()) {
            const group = new THREE.Group();
            for (const part of parts) {
                const material = dress(part.material);
                if (part.material.name === 'Kit_StartLamp') startLamp = material;
                const mesh = own(new THREE.InstancedMesh(part.geometry, material, items.length));
                items.forEach((item, index) => {
                    dummy.position.set(item.x, item.y, item.z);
                    dummy.rotation.set(0, item.yaw, 0);
                    dummy.scale.setScalar(item.scale);
                    dummy.updateMatrix();
                    mesh.setMatrixAt(index, dummy.matrix);
                });
                mesh.instanceMatrix.needsUpdate = true;
                mesh.computeBoundingSphere();
                mesh.castShadow = shadows && !/Crowd|Seat|Lamp|Board/.test(part.material.name);
                mesh.receiveShadow = shadows;
                group.add(mesh);
            }
            const centre = items.reduce((sum, item) => sum.add(new THREE.Vector3(item.x, item.y, item.z)), new THREE.Vector3()).divideScalar(items.length);
            root.add(group);
            clusters.push({ group, centre, range: (/Grandstand|Gantry|Tower/.test(name) ? 620 : /Crowd|Tyre|Marshal|Arrow/.test(name) ? 330 : 240) * detail });
        }
    }

    // ------------------------------------------------------------------ ribbons along the road
    // A strip between two lanes from s0 to s1. `lift` is the height above the road at each
    // edge; u runs along (metres / uvLength), v across.
    const ribbon = ({ from, to, lanes, lift = [0.03, 0.03], step = 2, uvLength = 1, uvAt = null, v = [0, 1] }, out) => {
        const count = Math.max(1, Math.ceil((to - from) / step));
        const base = out.position.length / 3;
        for (let i = 0; i <= count; i += 1) {
            const s = from + (to - from) * i / count;
            const p = straightAhead(s);
            const [a, b] = typeof lanes === 'function' ? lanes(s) : lanes;
            for (const [lane, up, w] of [[a, lift[0], v[0]], [b, lift[1], v[1]]]) {
                out.position.push(p.x + p.lx * lane, p.y - 0.05 + up, p.z + p.lz * lane);
                out.uv.push(uvAt ? uvAt(i / count) : s / uvLength, w);
                if (out.colour) out.colour.push(...out.shade(s));
            }
            if (i < count) {
                const k = base + i * 2;
                out.index.push(k, k + 1, k + 2, k + 1, k + 3, k + 2);
            }
        }
    };
    const strips = () => ({ position: [], uv: [], index: [] });
    const finish = (data, material, { shadow = false, order = 0 } = {}) => {
        if (!data.index.length) return null;
        const geometry = own(new THREE.BufferGeometry());
        geometry.setAttribute('position', new THREE.Float32BufferAttribute(data.position, 3));
        geometry.setAttribute('uv', new THREE.Float32BufferAttribute(data.uv, 2));
        if (data.colour) geometry.setAttribute('color', new THREE.Float32BufferAttribute(data.colour, 4));
        geometry.setIndex(data.index);
        geometry.computeVertexNormals();
        const mesh = new THREE.Mesh(geometry, own(material));
        mesh.castShadow = shadow;
        mesh.receiveShadow = shadows;
        mesh.renderOrder = order;
        root.add(mesh);
        return mesh;
    };

    if (!street) {
        // Rubber laid down on the racing line, darkest where the cars brake and turn.
        const line = buildRacingLine(model);
        const lineAt = (s) => { const { index, t } = model.locate(s); return line[index] + (line[(index + 1) % model.count] - line[index]) * t; };
        const rubber = strips();
        rubber.colour = [];
        rubber.shade = (s) => {
            const { index } = model.locate(s);
            let bend = 0;
            for (let k = 0; k < 26; k += 1) bend = Math.max(bend, Math.abs(model.kappa[(index + k) % model.count]));
            const grid = Math.min(Math.abs(s), Math.abs(model.length - s)) < 40 ? 0.25 : 0;
            return [1, 1, 1, Math.min(1, 0.42 + bend * 42 + grid)];
        };
        ribbon({ from: 0, to: model.length, lanes: (s) => { const l = lineAt(s); return [l - 2.5, l + 2.5]; }, lift: [0.09, 0.09], step: 2.5, uvLength: 13 }, rubber);
        const rubberMap = own(canvasTexture([256, 256], (c, w, h) => {
            const image = c.createImageData(w, h);
            const streak = Array.from({ length: h }, () => Math.random());
            for (let y = 0; y < h; y += 1) {
                const v = y / h * 2 - 1;
                const band = Math.exp(-((Math.abs(v) - 0.36) ** 2) / 0.035) + 0.45 * Math.exp(-(v ** 2) / 0.25);
                for (let x = 0; x < w; x += 1) {
                    const i = (y * w + x) * 4;
                    const wave = 0.8 + 0.2 * Math.sin(x / w * Math.PI * 2 + y * 0.09);
                    image.data[i + 3] = 255 * Math.min(1, band * (0.55 + 0.45 * streak[y]) * wave * (0.85 + Math.random() * 0.15)) * Math.max(0, 1 - v ** 6);
                }
            }
            c.putImageData(image, 0, 0);
        }));
        finish(rubber, new THREE.MeshStandardMaterial({
            color: 0x060607, map: rubberMap, transparent: true, opacity: 0.8, vertexColors: true, roughness: 0.6, depthWrite: false,
            side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -3, polygonOffsetUnits: -3
        }), { order: 1 });
    }

    // Red and white kerbs on the city and new circuits (the scenic ones carry their own).
    if (city && !street) {
        const kerbs = strips();
        for (const corner of corners) {
            ribbon({ from: corner.from - 6, to: corner.to + 6, lanes: [corner.turn * (half - 1.35), corner.turn * (half + 0.02)], lift: [0.075, 0.16], uvLength: 3 }, kerbs);
            ribbon({ from: corner.to - 4, to: corner.to + 30, lanes: [-corner.turn * (half - 1.2), -corner.turn * (half + 0.02)], lift: [0.075, 0.16], uvLength: 3 }, kerbs);
        }
        const map = own(canvasTexture([128, 64], (c) => {
            c.fillStyle = '#c4161a'; c.fillRect(0, 0, 64, 64);
            c.fillStyle = '#e9e7e1'; c.fillRect(64, 0, 64, 64);
            for (let i = 0; i < 900; i += 1) { c.fillStyle = `rgba(20,18,16,${Math.random() * 0.16})`; c.fillRect(Math.random() * 128, Math.random() * 64, 2 + Math.random() * 9, 1.5); }
        }));
        finish(kerbs, new THREE.MeshStandardMaterial({ map, roughness: 0.62, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 }));
    }

    if (!street) {
        // Advertising on the barriers: along the start straight, and through the approach to every corner.
        const zones = [[STAND_FROM - 40, STAND_TO + 60, 0]];
        for (const corner of corners) zones.push([corner.from - 85, corner.from - 8, -corner.turn], [corner.from - 4, corner.to + 4, corner.turn]);
        const ads = strips();
        const taken = new Set();       // six-metre slots already carrying a board, per side
        for (const [from, to, only] of zones) {
            for (const side of only ? [only] : [1, -1]) {
                let index = Math.floor(random() * 12);
                for (let s = from; s + 6 <= to; s += 6.06) {
                    const slot = `${side}:${Math.round(model.wrapS(s) / 6.06)}`;
                    const next = `${side}:${Math.round(model.wrapS(s) / 6.06) + 1}`;
                    if (taken.has(slot) || taken.has(next)) continue;
                    taken.add(slot);
                    const cell = index % 12;
                    index += (Math.floor((s - from) / 6) % 3 === 2) ? 5 : 0;       // the same sponsor three boards running
                    const u0 = (cell % 4) / 4 + 0.002, u1 = u0 + 0.246;
                    const v1 = 1 - Math.floor(cell / 4) / 4 - 0.004, v0 = v1 - 0.242;
                    ribbon({ from: s, to: s + 6, lanes: [side * (wall - 0.1), side * (wall - 0.06)], lift: [0.16, 1.06], step: 3,
                        uvAt: (t) => (side > 0 ? u0 + (u1 - u0) * t : u1 - (u1 - u0) * t), v: [v0, v1] }, ads);
                }
            }
        }
        // Seen from the road, "along" runs right to left on the left side: flip so the names read.
        finish(ads, new THREE.MeshStandardMaterial({ map: strip, emissiveMap: strip, emissive: 0xffffff, emissiveIntensity: glow, roughness: 0.5, side: THREE.DoubleSide }));

        // Catch fencing in front of the crowd and outside the corners.
        const fence = strips();
        const posts = [];
        const fenced = [[STAND_FROM - 10, STAND_TO + 10, 1], [STAND_FROM - 10, STAND_TO + 10, -1], ...corners.map((corner) => [corner.from - 20, corner.to + 25, -corner.turn])];
        for (const [from, to, side] of fenced) {
            ribbon({ from, to, lanes: [side * (wall + 0.5), side * (wall + 0.5)], lift: [0.9, 3.5], step: 4, uvLength: 2.6, v: [0, 1] }, fence);
            ribbon({ from, to, lanes: [side * (wall + 0.5), side * (wall - 0.15)], lift: [3.5, 4.2], step: 4, uvLength: 2.6, v: [0, 0.3] }, fence);
            for (let s = from; s <= to; s += 4) posts.push([s, side]);
        }
        const mesh = own(canvasTexture([256, 256], (c, w) => {
            c.clearRect(0, 0, w, w);
            c.strokeStyle = 'rgba(190,196,204,0.85)';
            c.lineWidth = 2.2;
            for (let i = -16; i < 32; i += 1) {
                c.beginPath(); c.moveTo(i * 16, 0); c.lineTo(i * 16 + w, w); c.stroke();
                c.beginPath(); c.moveTo(i * 16, w); c.lineTo(i * 16 + w, 0); c.stroke();
            }
            c.lineWidth = 7; c.strokeStyle = 'rgba(120,126,134,1)';
            c.beginPath(); c.moveTo(0, 4); c.lineTo(w, 4); c.stroke();
        }));
        finish(fence, new THREE.MeshStandardMaterial({ map: mesh, transparent: true, depthWrite: false, roughness: 0.5, metalness: 0.6, side: THREE.DoubleSide }), { order: 3 });
        const postGeometry = own(new THREE.CylinderGeometry(0.045, 0.045, 3.6, 6).translate(0, 1.8, 0));
        const postMesh = own(new THREE.InstancedMesh(postGeometry, own(new THREE.MeshStandardMaterial({ color: 0x6d737b, metalness: 0.8, roughness: 0.4 })), posts.length));
        posts.forEach(([s, side], index) => {
            const p = straightAhead(s);
            dummy.position.set(p.x + p.lx * side * (wall + 0.52), p.y, p.z + p.lz * side * (wall + 0.52));
            dummy.rotation.set(0, 0, 0); dummy.scale.setScalar(1); dummy.updateMatrix();
            postMesh.setMatrixAt(index, dummy.matrix);
        });
        postMesh.computeBoundingSphere();
        root.add(postMesh);
    }

    // What edges an ordinary road instead: a stone kerb with bollards in town, a low steel rail
    // out in the country.
    if (street) {
        const edge = strips();
        const posts = [];
        for (const side of [1, -1]) {
            if (open) {
                ribbon({ from: 0, to: model.length, lanes: [side * (wall - 0.02), side * (wall - 0.1)], lift: [0.42, 0.58], step: 4, uvLength: 4, v: [0, 0.5] }, edge);
                ribbon({ from: 0, to: model.length, lanes: [side * (wall - 0.1), side * (wall - 0.02)], lift: [0.58, 0.74], step: 4, uvLength: 4, v: [0.5, 1] }, edge);
            } else {
                ribbon({ from: 0, to: model.length, lanes: [side * (wall - 0.3), side * (wall - 0.28)], lift: [0, 0.24], step: 4, uvLength: 2, v: [0, 0.5] }, edge);
                ribbon({ from: 0, to: model.length, lanes: [side * (wall - 0.28), side * (wall + 0.12)], lift: [0.24, 0.24], step: 4, uvLength: 2, v: [0.5, 1] }, edge);
            }
            for (let s = 2; s < model.length - 1; s += open ? 4 : 3) posts.push([s, side]);
        }
        const stone = own(canvasTexture([256, 64], (c, w, h) => {
            c.fillStyle = open ? '#a9afb4' : '#8f8e89'; c.fillRect(0, 0, w, h);
            for (let i = 0; i < 1600; i += 1) { c.fillStyle = `rgba(${Math.random() < 0.5 ? '20,20,20' : '220,218,210'},${Math.random() * 0.16})`; c.fillRect(Math.random() * w, Math.random() * h, 1 + Math.random() * 3, 1.4); }
            if (!open) { c.fillStyle = 'rgba(30,29,27,0.7)'; c.fillRect(0, 0, 2, h); c.fillRect(w / 2, 0, 2, h); }
        }));
        finish(edge, new THREE.MeshStandardMaterial({ map: stone, roughness: open ? 0.45 : 0.85, metalness: open ? 0.75 : 0, side: THREE.DoubleSide }));
        const shape = own(open ? new THREE.BoxGeometry(0.1, 0.78, 0.14).translate(0, 0.36, 0) : new THREE.CylinderGeometry(0.075, 0.09, 0.95, 10).translate(0, 0.48, 0));
        const row = own(new THREE.InstancedMesh(shape, own(new THREE.MeshStandardMaterial({ color: open ? 0x7d8388 : 0x1d2023, metalness: 0.5, roughness: 0.5 })), posts.length));
        posts.forEach(([s, side], index) => {
            const p = straightAhead(s);
            const lane = side * (wall + (open ? 0.06 : 0.02));
            dummy.position.set(p.x + p.lx * lane, p.y, p.z + p.lz * lane);
            dummy.rotation.set(0, Math.atan2(p.tx, p.tz), 0); dummy.scale.setScalar(1); dummy.updateMatrix();
            row.setMatrixAt(index, dummy.matrix);
        });
        row.computeBoundingSphere();
        row.castShadow = shadows;
        root.add(row);
    }

    // Pools of light under the floodlights on circuits without street lamps.
    if (condition.lamps > 0.5) {
        const pools = strips();
        // Under each street lamp where the circuit has them, else evenly down the road.
        const spots = meta.lamps?.length
            ? meta.lamps.map((lamp) => model.project(lamp[0], lamp[2], -1, {})).filter(Boolean).map((near) => [near.s, near.lane * 0.55])
            : Array.from({ length: Math.floor((model.length - 30) / 42) }, (_, i) => [i * 42, Math.sin(i * 42) * 5]);
        for (const [s, lane] of spots) ribbon({ from: s - 17, to: s + 17, lanes: [Math.max(-half, lane - 15), Math.min(half, lane + 15)], lift: [0.09, 0.09], step: 3, uvAt: (t) => t }, pools);
        const map = own(canvasTexture([128, 128], (c) => {
            const g = c.createRadialGradient(64, 64, 0, 64, 64, 64);
            g.addColorStop(0, 'rgba(255,238,214,1)'); g.addColorStop(0.5, 'rgba(255,228,196,0.4)'); g.addColorStop(1, 'rgba(255,220,180,0)');
            c.fillStyle = g; c.fillRect(0, 0, 128, 128);
        }, { repeat: false }));
        finish(pools, new THREE.MeshBasicMaterial({ map, transparent: true, opacity: (meta.lamps?.length ? 0.085 : 0.07) * condition.lamps, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -5, polygonOffsetUnits: -5 }), { order: 2 });
    }

    return {
        corners,
        update(camera) { for (const item of clusters) item.group.visible = item.centre.distanceTo(camera.position) < item.range; },
        // The five red lights over the grid.
        startLights(on) { if (startLamp) startLamp.emissiveIntensity = on ? 14 : 0; },
        dispose() {
            scene.remove(root);
            for (const item of owned) item.dispose?.();
        }
    };
}
