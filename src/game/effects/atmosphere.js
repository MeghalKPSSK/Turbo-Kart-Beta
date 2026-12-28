import * as THREE from 'three';
import { shrink } from '../graphics/support.js';

// Applies a condition (data/conditions.js) to the scene: the sky, the light that comes from
// it, the air, and the exposure. Returns where the key light stands and how to put things back.

// Where the sun is in an equirectangular HDR sky: the direction of its brightest pixel.
function sunDirection(texture, lowest) {
    const { data, width, height } = texture.image;
    const half = texture.type === THREE.HalfFloatType;
    let best = -1;
    let at = 0;
    for (let i = 0; i < width * height / 2; i += 1) {
        const r = half ? THREE.DataUtils.fromHalfFloat(data[i * 4]) : data[i * 4];
        const g = half ? THREE.DataUtils.fromHalfFloat(data[i * 4 + 1]) : data[i * 4 + 1];
        if (r + g > best) { best = r + g; at = i; }
    }
    const longitude = ((at % width) / width - 0.5) * Math.PI * 2;
    const latitude = Math.max(lowest, (0.5 - Math.floor(at / width) / height) * Math.PI);
    return new THREE.Vector3(Math.cos(latitude) * Math.cos(longitude), Math.sin(latitude), Math.cos(latitude) * Math.sin(longitude)).normalize();
}

export function applyAtmosphere({ renderer, scene, sun, hemisphere, fill, environment, backdrop, condition, mist = null, fog = [220, 1300], skyWidth = 0 }) {
    const generator = new THREE.PMREMGenerator(renderer);
    environment.mapping = THREE.EquirectangularReflectionMapping;
    const envMap = generator.fromEquirectangular(environment).texture;
    generator.dispose();
    const background = new THREE.Texture(shrink(backdrop, skyWidth));
    background.mapping = THREE.EquirectangularReflectionMapping;
    background.colorSpace = THREE.SRGBColorSpace;
    background.needsUpdate = true;
    const previous = {
        environment: scene.environment, environmentIntensity: scene.environmentIntensity,
        background: scene.background, backgroundIntensity: scene.backgroundIntensity,
        fog: scene.fog, exposure: renderer.toneMappingExposure,
        lights: [hemisphere, sun, fill].map((light) => [light, light.color.clone(), light.intensity]), ground: hemisphere.groundColor.clone()
    };
    scene.environment = envMap;
    scene.environmentIntensity = condition.environment;
    scene.background = background;
    scene.backgroundIntensity = condition.background;
    const thin = condition.fogScale ?? 1.45;
    scene.fog = new THREE.Fog(condition.fog ?? mist ?? 0xa9bccd, fog[0] * thin, fog[1] * thin);
    renderer.toneMappingExposure = condition.exposure;
    hemisphere.color.set(condition.hemisphere[0]);
    hemisphere.groundColor.set(condition.hemisphere[1]);
    hemisphere.intensity = condition.hemisphere[2];
    sun.color.set(condition.sun[0]);
    sun.intensity = condition.sun[1];
    fill.color.set(condition.fill[0]);
    fill.intensity = condition.fill[1];
    return {
        envMap,
        sunOffset: sunDirection(environment, condition.sky === 'sunset' ? 0.3 : 0.5).multiplyScalar(230),
        dispose() {
            envMap.dispose();
            background.dispose();
            scene.environment = previous.environment;
            scene.environmentIntensity = previous.environmentIntensity;
            scene.background = previous.background;
            scene.backgroundIntensity = previous.backgroundIntensity;
            scene.fog = previous.fog;
            renderer.toneMappingExposure = previous.exposure;
            for (const [light, colour, intensity] of previous.lights) { light.color.copy(colour); light.intensity = intensity; }
            hemisphere.groundColor.copy(previous.ground);
        }
    };
}
