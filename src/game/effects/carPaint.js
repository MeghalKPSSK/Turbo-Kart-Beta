import * as THREE from 'three';
import { shrink } from '../graphics/support.js';

// The finish of the sculpted cars (tools/blender/build_race_cars.py). One sheet per car says,
// pixel by pixel, what is body colour (red), what is glass or lens (green) and how dark
// everything else is (blue); a second says what glows, headlamps in green and tail lamps in
// red. So one material draws paint, glass, grilles, stripes and lights, with sharp edges.

const BASE = import.meta.env?.BASE_URL || '/';
const cache = new Map();

export function loadCarSheets(id) {
    if (!cache.has(id)) {
        const loader = new THREE.TextureLoader();
        const pending = Promise.all([loader.loadAsync(`${BASE}textures/cars/${id}.png`), loader.loadAsync(`${BASE}textures/cars/${id}_glow.png`)]).then(([sheet, glow]) => {
            // Phones: the lamps and passing traffic do not need the full size.
            if (window.matchMedia?.('(pointer: coarse)').matches) {
                sheet.image = shrink(sheet.image, id.startsWith('traffic_') ? 512 : 1024);
                glow.image = shrink(glow.image, 512);
            }
            for (const texture of [sheet, glow]) { texture.flipY = false; texture.anisotropy = 8; }
            return { sheet, glow };
        });
        pending.catch(() => cache.delete(id));
        cache.set(id, pending);
    }
    return cache.get(id);
}

// Gives the geometry's two UV sets the names the shader reads them by.
export function prepareCar(scene) {
    scene.traverse((child) => {
        const names = Array.isArray(child.material) ? child.material.map((m) => m.name) : [child.material?.name];
        if (!child.isMesh || !names.includes('CarBody') || child.geometry.attributes.aSheet) return;
        child.geometry.setAttribute('aSheet', child.geometry.attributes.uv);
        child.geometry.setAttribute('aShade', child.geometry.attributes.uv1);
    });
}

export function carBodyMaterial({ sheet, glow }, colour, { simple = false } = {}) {
    const Material = simple ? THREE.MeshStandardMaterial : THREE.MeshPhysicalMaterial;
    const material = new Material({ color: 0xffffff, roughness: 0.3, metalness: 0.4, envMapIntensity: 1.7 });
    if (!simple) { material.clearcoat = 1; material.clearcoatRoughness = 0.035; }
    material.name = 'CarBody';
    const uniforms = { tSheet: { value: sheet }, tGlow: { value: glow }, uPaint: { value: new THREE.Color(colour) }, uHead: { value: 0 }, uTail: { value: 0 } };
    material.onBeforeCompile = (shader) => {
        Object.assign(shader.uniforms, uniforms);
        shader.vertexShader = shader.vertexShader
            .replace('#include <common>', '#include <common>\nattribute vec2 aSheet; attribute vec2 aShade; varying vec2 vSheet; varying float vRoom;')
            .replace('#include <begin_vertex>', '#include <begin_vertex>\nvSheet = aSheet; vRoom = aShade.x;');
        shader.fragmentShader = shader.fragmentShader
            .replace('#include <common>', `#include <common>
                uniform sampler2D tSheet; uniform sampler2D tGlow; uniform vec3 uPaint; uniform float uHead; uniform float uTail; varying vec2 vSheet; varying float vRoom;`)
            .replace('#include <map_fragment>', `
                vec3 finish = texture2D(tSheet, vSheet).rgb;
                float painted = finish.r;
                float gloss = max(finish.g, painted);
                float room = mix(0.28, 1.0, vRoom);
                diffuseColor.rgb = (uPaint * painted + vec3(pow(finish.b, 2.2)) * (1.0 - painted)) * room;`)
            .replace('#include <roughnessmap_fragment>', 'float roughnessFactor = mix(mix(0.62, 0.05, finish.g), 0.27, painted);')
            .replace('#include <metalnessmap_fragment>', 'float metalnessFactor = 0.5 * painted;')
            .replace('#include <emissivemap_fragment>', `
                vec3 lit = texture2D(tGlow, vSheet).rgb;
                totalEmissiveRadiance += vec3(1.0, 0.94, 0.84) * lit.g * uHead + vec3(1.0, 0.035, 0.02) * lit.r * uTail;`)
            .replace('#include <lights_physical_fragment>', `#include <lights_physical_fragment>
                #ifdef USE_CLEARCOAT
                    material.clearcoat *= gloss * room;
                #endif`);
    };
    material.customProgramCacheKey = () => `car-body-${simple}`;
    // Lights: `head` 0..1, `tail` 0 off, 1 running, higher under braking.
    material.userData.lamps = (head, tail) => { uniforms.uHead.value = head * 6; uniforms.uTail.value = tail * 1.9; };
    material.userData.recolour = (value) => uniforms.uPaint.value.set(value);
    material.userData.lamps(0.35, 0.25);
    return material;
}
