import * as THREE from 'three';

// Reflection probes: the surroundings photographed from a handful of points round the circuit
// when it loads. Each vehicle reflects the probe it is nearest to, so paint and glass carry
// the actual street, trees and lights around them instead of one sky everywhere.
export function createProbes({ renderer, scene, model, count = 10, size = 128, hide = [] }) {
    const target = new THREE.WebGLCubeRenderTarget(size, { type: THREE.HalfFloatType, generateMipmaps: false });
    const camera = new THREE.CubeCamera(0.5, 900, target);
    const generator = new THREE.PMREMGenerator(renderer);
    const mapping = renderer.toneMapping;
    const shadows = renderer.shadowMap.needsUpdate;
    renderer.toneMapping = THREE.NoToneMapping;
    const shown = hide.map((object) => object.visible);
    for (const object of hide) object.visible = false;
    const probes = [];
    for (let i = 0; i < count; i += 1) {
        const at = model.roadPoint(model.length * i / count, 0, {});
        camera.position.set(at.x, at.y + 1.5, at.z);
        camera.updateMatrixWorld(true);
        renderer.shadowMap.needsUpdate = false;
        camera.update(renderer, scene);
        probes.push({ x: at.x, z: at.z, map: generator.fromCubemap(target.texture) });
    }
    hide.forEach((object, index) => { object.visible = shown[index]; });
    renderer.toneMapping = mapping;
    renderer.shadowMap.needsUpdate = shadows;
    generator.dispose();
    target.dispose();

    return {
        probes,
        // Points a vehicle's shiny materials at the nearest probe.
        apply(racer, intensity) {
            let best = null;
            let nearest = Infinity;
            for (const probe of probes) {
                const d = (probe.x - racer.pos.x) ** 2 + (probe.z - racer.pos.z) ** 2;
                if (d < nearest) { nearest = d; best = probe; }
            }
            if (!best || racer.probe === best) return;
            racer.probe = best;
            for (const material of racer.visual.materials) {
                if (!material.isMeshStandardMaterial) continue;
                material.userData.reflect ??= material.envMapIntensity;
                material.envMap = best.map.texture;
                material.envMapIntensity = material.userData.reflect * intensity;
            }
        },
        dispose() { for (const probe of probes) probe.map.dispose(); }
    };
}
