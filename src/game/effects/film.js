import * as THREE from 'three';
import { N8AOPass } from 'n8ao';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
import { SMAAPass } from 'three/examples/jsm/postprocessing/SMAAPass.js';
import { Pass, FullScreenQuad } from 'three/examples/jsm/postprocessing/Pass.js';

// The camera side of the picture, shared by every circuit:
//   scene (multisampled) + ambient occlusion  ->  wet-surface reflections  ->  bloom
//   ->  motion blur, depth of field, filmic tone curve, grade, vignette, rain on the lens
//   ->  edge clean-up  ->  upscale to the full resolution of the screen, sharpened
// Everything after the scene is drawn in linear HDR until the lens. The scene may be drawn
// smaller than the screen (see `scale`); the last pass always fills every pixel of it.

const VERTEX = 'varying vec2 vUv; void main() { vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }';

// Where water stands on the road. The road material (see wetRoad) and the reflections both use
// it, in world metres, so puddles and what they mirror always line up.
export const PUDDLES = `
    float pHash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
    float pNoise(vec2 p) {
        vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
        return mix(mix(pHash(i), pHash(i + vec2(1, 0)), f.x), mix(pHash(i + vec2(0, 1)), pHash(i + vec2(1, 1)), f.x), f.y);
    }
    float puddle(vec2 xz, float wet) {
        float n = pNoise(xz * 0.09) * 0.6 + pNoise(xz * 0.31 + 7.0) * 0.3 + pNoise(xz * 1.3) * 0.1;
        return smoothstep(0.72 - wet * 0.32, 0.86 - wet * 0.26, n);
    }`;

const DEPTH = `
    uniform sampler2D tDepth; uniform mat4 uInverseProjection;
    vec3 viewAt(vec2 uv) {
        vec4 p = uInverseProjection * vec4(uv * 2.0 - 1.0, texture2D(tDepth, uv).x * 2.0 - 1.0, 1.0);
        return p.xyz / p.w;
    }`;

// The scene on its own, for phones: no ambient occlusion.
class ScenePass extends Pass {
    constructor(scene, camera, width, height, samples) {
        super();
        Object.assign(this, { scene, camera });
        this.beautyRenderTarget = new THREE.WebGLRenderTarget(width, height, { type: THREE.HalfFloatType, samples, depthTexture: new THREE.DepthTexture(width, height, THREE.UnsignedIntType) });
        this.copy = new FullScreenQuad(new THREE.ShaderMaterial({ vertexShader: VERTEX, fragmentShader: 'varying vec2 vUv; uniform sampler2D tColor; void main() { gl_FragColor = min(texture2D(tColor, vUv), vec4(60.0)); }', uniforms: { tColor: { value: this.beautyRenderTarget.texture } }, depthTest: false, depthWrite: false, toneMapped: false }));
    }

    setSize(width, height) { this.beautyRenderTarget.setSize(width, height); }

    render(renderer, writeBuffer) {
        renderer.setRenderTarget(this.beautyRenderTarget);
        renderer.clear();
        renderer.render(this.scene, this.camera);
        renderer.setRenderTarget(writeBuffer);
        this.copy.render(renderer);
    }

    dispose() { this.beautyRenderTarget.depthTexture.dispose(); this.copy.material.dispose(); this.copy.dispose(); }
}

// Bloom is soft by nature: phones work it out at half the usual size.
class SmallBloom extends UnrealBloomPass {
    setSize(width, height) { super.setSize(Math.round(width / 2), Math.round(height / 2)); }
}

// A full-screen step on the finished picture (display colours, 0..1).
class PicturePass extends Pass {
    constructor(fragmentShader, uniforms = {}) {
        super();
        this.material = new THREE.ShaderMaterial({ vertexShader: VERTEX, fragmentShader, depthTest: false, depthWrite: false, toneMapped: false, uniforms: { tColor: { value: null }, uTexel: { value: new THREE.Vector2() }, ...uniforms } });
        this.quad = new FullScreenQuad(this.material);
    }

    setSize(width, height) { this.material.uniforms.uTexel.value.set(1 / width, 1 / height); }

    render(renderer, writeBuffer, readBuffer) {
        this.material.uniforms.tColor.value = readBuffer.texture;
        renderer.setRenderTarget(this.renderToScreen ? null : writeBuffer);
        this.quad.render(renderer);
    }

    dispose() { this.material.dispose(); this.quad.dispose(); }
}

// To the screen, at its own resolution: Catmull-Rom upscaling keeps edges hard where stretching
// would blur them, contrast-adaptive sharpening brings out texture without outlining what is
// already sharp (after AMD CAS).
const CLARITY = `
    varying vec2 vUv; uniform sampler2D tColor; uniform vec2 uTexel; uniform float uSharp; uniform float uTime;
    float hash(vec2 p) { p = fract(p * vec2(443.897, 441.423)); p += dot(p, p.yx + 19.19); return fract((p.x + p.y) * p.x); }
    vec3 cubic(vec2 uv) {
        vec2 at = uv / uTexel - 0.5, f = fract(at), base = (floor(at) + 0.5) * uTexel;
        vec2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f)), w1 = 1.0 + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2.0 - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f);
        vec2 w12 = w1 + w2, p12 = base + uTexel * w2 / w12, p0 = base - uTexel, p3 = base + uTexel * 2.0;
        vec3 c = texture2D(tColor, p12).rgb * w12.x * w12.y + texture2D(tColor, vec2(p12.x, p0.y)).rgb * w12.x * w0.y + texture2D(tColor, vec2(p0.x, p12.y)).rgb * w0.x * w12.y
            + texture2D(tColor, vec2(p3.x, p12.y)).rgb * w3.x * w12.y + texture2D(tColor, vec2(p12.x, p3.y)).rgb * w12.x * w3.y;
        return c / (w12.x * w12.y + w12.x * w0.y + w0.x * w12.y + w3.x * w12.y + w12.x * w3.y);
    }
    void main() {
        vec3 n = texture2D(tColor, vUv + vec2(0.0, uTexel.y)).rgb, s = texture2D(tColor, vUv - vec2(0.0, uTexel.y)).rgb;
        vec3 e = texture2D(tColor, vUv + vec2(uTexel.x, 0.0)).rgb, w = texture2D(tColor, vUv - vec2(uTexel.x, 0.0)).rgb;
        vec3 c = cubic(vUv);
        vec3 low = min(c, min(min(n, s), min(e, w))), high = max(c, max(max(n, s), max(e, w)));
        c = clamp(c, min(min(n, s), min(e, w)) - 0.06, max(max(n, s), max(e, w)) + 0.06);
        vec3 room = sqrt(clamp(min(low, 1.0 - high) / max(high, vec3(1e-3)), 0.0, 1.0));
        float k = -mix(0.0, 0.205, uSharp) * dot(room, vec3(0.3, 0.5, 0.2));
        vec3 sharp = clamp((c + (n + s + e + w) * k) / (1.0 + 4.0 * k), 0.0, 1.0);
        sharp += (hash(gl_FragCoord.xy + fract(uTime) * 311.0) - 0.5) * 0.007;
        gl_FragColor = vec4(sharp, 1.0);
    }`;

class DepthPass extends Pass {
    constructor(camera, depth, fragmentShader, uniforms, defines = {}) {
        super();
        this.camera = camera;
        this.depth = depth;         // () -> the scene's depth texture
        this.material = new THREE.ShaderMaterial({
            vertexShader: VERTEX, fragmentShader, defines, depthTest: false, depthWrite: false, toneMapped: false,
            uniforms: { tColor: { value: null }, tDepth: { value: null }, uProjection: { value: new THREE.Matrix4() }, uInverseProjection: { value: new THREE.Matrix4() }, ...uniforms }
        });
        this.quad = new FullScreenQuad(this.material);
    }

    render(renderer, writeBuffer, readBuffer) {
        const u = this.material.uniforms;
        u.tColor.value = readBuffer.texture;
        u.tDepth.value = this.depth();
        u.uProjection.value.copy(this.camera.projectionMatrix);
        u.uInverseProjection.value.copy(this.camera.projectionMatrixInverse);
        renderer.setRenderTarget(this.renderToScreen ? null : writeBuffer);
        this.quad.render(renderer);
    }

    dispose() { this.material.dispose(); this.quad.dispose(); }
}

// Screen-space reflections on wet, level ground: a short ray march through the depth buffer,
// stretched vertically the way lights smear on wet tarmac.
const WET = `
    varying vec2 vUv; uniform sampler2D tColor; uniform mat4 uProjection; uniform mat4 uCameraWorld; uniform float uWet; uniform float uTime;
    ${DEPTH} ${PUDDLES}
    void main() {
        vec4 colour = texture2D(tColor, vUv);
        gl_FragColor = colour;
        float raw = texture2D(tDepth, vUv).x;
        if (raw >= 0.99999) return;
        vec3 p = viewAt(vUv);
        if (-p.z > 160.0) return;
        vec3 n = normalize(cross(dFdx(p), dFdy(p)));
        vec3 worldNormal = mat3(uCameraWorld) * n;
        if (worldNormal.y < 0.93) return;
        vec3 world = (uCameraWorld * vec4(p, 1.0)).xyz;
        float water = mix(0.16, 1.0, puddle(world.xz, uWet)) * uWet;
        float jitter = pHash(gl_FragCoord.xy + fract(uTime) * 61.0);
        // The surface is not a mirror: ripples in the puddles, roughness between them.
        mat3 toView = transpose(mat3(uCameraWorld));
        vec3 up = normalize(toView * vec3(0.0, 1.0, 0.0));
        vec3 view = normalize(p);
        vec3 ripple = vec3(pNoise(world.xz * 5.0 + uTime * 1.6) - 0.5, 0.0, pNoise(world.zx * 5.0 - uTime * 1.4) - 0.5) * 0.045;
        vec3 mirror = normalize(up + toView * ripple + (jitter - 0.5) * vec3(0.0, 0.016, 0.016) * (1.0 - water));
        vec3 ray = reflect(view, mirror);
        float fresnel = 0.05 + 0.95 * pow(1.0 - max(0.0, dot(-view, up)), 4.0);
        float stride = 0.35 + -p.z * 0.025;
        vec3 at = p + up * 0.04;
        float travelled = 0.0;
        for (int i = 0; i < STEPS; i++) {
            float step = stride * (0.75 + 0.35 * (i == 0 ? jitter : 1.0));
            at += ray * step; travelled += step; stride *= 1.17;
            vec4 clip = uProjection * vec4(at, 1.0);
            vec2 uv = clip.xy / clip.w * 0.5 + 0.5;
            if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0 || clip.w <= 0.0) break;
            float there = viewAt(uv).z;
            float behind = there - at.z;
            if (behind > 0.02 && behind < 1.2 + stride * 1.8) {
                vec2 edge = smoothstep(vec2(0.0), vec2(0.1), uv) * smoothstep(vec2(0.0), vec2(0.1), 1.0 - uv);
                vec3 seen = min(texture2D(tColor, uv).rgb, vec3(12.0));
                gl_FragColor.rgb = mix(colour.rgb, seen, clamp(fresnel * water * 1.35, 0.0, 0.85) * edge.x * edge.y);
                break;
            }
        }
    }`;

const LENS = `
    varying vec2 vUv; uniform sampler2D tColor; uniform vec2 uTexel; uniform float uAspect;
    uniform mat4 uReproject; uniform mat4 uCameraWorld; uniform float uBlur; uniform float uNear;
    uniform float uFocus; uniform float uAperture; uniform float uExposure; uniform float uTime; uniform float uRain;
    uniform vec3 uLift; uniform vec3 uGain; uniform float uSaturation; uniform float uContrast; uniform float uVignette; uniform float uFade;
    ${DEPTH}
    float hash(vec2 p) { p = fract(p * vec2(443.897, 441.423)); p += dot(p, p.yx + 19.19); return fract((p.x + p.y) * p.x); }
    // AgX-like filmic curve (after Troy Sobotka; fit by Benjamin Wrensch): highlights roll off
    // to white instead of clipping, and strong colours stay themselves.
    vec3 film(vec3 c) {
        const mat3 into = mat3(0.842479062253094, 0.0423282422610123, 0.0423756549057051, 0.0784335999999992, 0.878468636469772, 0.0784336, 0.0792237451477643, 0.0791661274605434, 0.879142973793104);
        const mat3 outof = mat3(1.19687900512017, -0.0528968517574562, -0.0529716355144438, -0.0980208811401368, 1.15190312990417, -0.0980434501171241, -0.0990297440797205, -0.0989611768448433, 1.15107367264116);
        c = into * max(c, vec3(1e-10));
        c = clamp((log2(c) + 12.47393) / 16.5, 0.0, 1.0);
        vec3 x2 = c * c, x4 = x2 * x2;
        c = 15.5 * x4 * x2 - 40.14 * x4 * c + 31.96 * x4 - 6.868 * x2 * c + 0.4298 * x2 + 0.1191 * c - 0.00232;
        // A firmer "look": the plain curve is flat by design.
        float luma = dot(c, vec3(0.2126, 0.7152, 0.0722));
        c = pow(max(c, vec3(0.0)), vec3(1.22));
        c = mix(vec3(dot(c, vec3(0.2126, 0.7152, 0.0722))), c, 1.34);
        c = outof * c;
        return clamp(c, 0.0, 1.0);
    }
    void main() {
        vec2 uv = vUv;
        // Drops that hit the lens in the rain bend the picture under them.
        float drops = 0.0;
        if (uRain > 0.01) {
            for (int layer = 0; layer < 2; layer++) {
                float scale = layer == 0 ? 9.0 : 17.0;
                vec2 g = vec2(vUv.x * uAspect, vUv.y) * scale;
                vec2 cell = floor(g);
                float seed = hash(cell + float(layer) * 31.0);
                float life = fract(uTime * (0.16 + seed * 0.2) + seed * 9.0);
                if (hash(cell + floor(uTime * (0.16 + seed * 0.2) + seed * 9.0) * 3.7) < 0.16 * uRain) {
                    vec2 centre = vec2(0.3 + 0.4 * fract(seed * 57.0), 0.3 + 0.4 * fract(seed * 91.0) - life * life * 0.2);
                    vec2 d = fract(g) - centre;
                    float r = 0.05 + 0.13 * fract(seed * 37.0);
                    float m = smoothstep(r, r * 0.55, length(d * vec2(1.0, 0.82))) * smoothstep(1.0, 0.55, life);
                    uv -= d * m * 0.085; drops = max(drops, m);
                }
            }
        }
        float raw = texture2D(tDepth, uv).x;
        vec3 view = viewAt(uv);
        float far = -view.z;
        // Motion blur from the camera's own movement. Anything as close as the player's machine
        // moves with the camera, so it stays sharp.
        vec4 before = uReproject * vec4(uv * 2.0 - 1.0, raw * 2.0 - 1.0, 1.0);
        vec2 velocity = (uv - (before.xy / before.w * 0.5 + 0.5)) * uBlur;
        velocity *= smoothstep(uNear, uNear + 7.0, far);
        float speed = length(velocity);
        velocity *= min(1.0, 0.03 / max(speed, 1e-5));
        float defocus = uAperture * clamp(abs(far - uFocus) / max(far, 0.5), 0.0, 1.0);
        float jitter = hash(gl_FragCoord.xy + fract(uTime * 7.0) * 100.0);
        vec3 sum = vec3(0.0); float weight = 0.0;
        if (speed < 0.0006 && defocus < 0.01) { sum = texture2D(tColor, uv).rgb; weight = 1.0; }
        else
        for (int i = 0; i < TAPS; i++) {
            float t = (float(i) + 0.3 + 0.4 * jitter) / float(TAPS);
            float angle = 2.39996 * float(i) + jitter * 1.4;
            vec2 offset = velocity * (t - 0.5) + vec2(cos(angle) / uAspect, sin(angle)) * sqrt(t) * defocus * 0.014;
            vec2 at = uv + offset;
            float there = -viewAt(at).z;
            // Never drag the sharp subject into the blur around it.
            float w = i == 0 ? 1.0 : (there < far - 2.5 && there < uNear + 3.0 && defocus < 0.01 ? 0.0 : 1.0);
            if (defocus > 0.01 && there < far - 0.8 && uAperture * abs(there - uFocus) / max(there, 0.5) < 0.12) w = 0.0;
            vec3 c = texture2D(tColor, at).rgb;
            float bright = 1.0 + defocus * 2.0 * smoothstep(1.0, 4.0, max(c.r, max(c.g, c.b)));
            sum += min(c, vec3(40.0)) * w * bright; weight += w * bright;
        }
        vec3 c = sum / weight;
        float edge = dot(vUv - 0.5, vUv - 0.5);
        c = film(c * uExposure);
        c = c * uGain + uLift * (1.0 - c);
        float luma = dot(c, vec3(0.2126, 0.7152, 0.0722));
        // Dull colours are lifted more than strong ones, so paint and grass come alive and skin,
        // sky and neon do not clip.
        float strength = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
        c = mix(vec3(luma), c, uSaturation * (1.0 + 0.2 * (1.0 - strength)));
        c = clamp((c - 0.42) * uContrast + 0.42, 0.0, 1.0);
        c *= 1.0 - uVignette * smoothstep(0.12, 0.62, edge);
        c += drops * 0.03;
        gl_FragColor = vec4(c * uFade, 1.0);
    }`;

const IDENTITY_GRADE = { lift: [0, 0, 0], gain: [1, 1, 1], saturation: 1, contrast: 1, vignette: 0.25 };

// options: { condition (data/conditions.js), quality (state/settings.js), bloom: [strength, radius, threshold] }
export function createFilm({ renderer, scene, camera, quality, condition, bloom = [0.24, 0.55, 1.0] }) {
    // The canvas has every pixel of the screen; the scene is drawn at `scale` pixels per CSS pixel.
    const css = renderer.getSize(new THREE.Vector2());
    const size = css.clone().multiplyScalar(quality.pixelRatio).floor();
    const composer = new EffectComposer(renderer, new THREE.WebGLRenderTarget(size.x, size.y, { type: THREE.HalfFloatType, depthBuffer: false }));
    composer.setPixelRatio(quality.pixelRatio);
    composer.setSize(css.x, css.y);
    const previousMapping = renderer.toneMapping;
    renderer.toneMapping = THREE.NoToneMapping;       // the lens does it

    const occluded = quality.ao !== false;
    const base = occluded ? new N8AOPass(scene, camera, size.x, size.y) : new ScenePass(scene, camera, size.x, size.y, quality.antialias ? 4 : 0);
    if (occluded) {
        base.beautyRenderTarget.samples = quality.antialias ? 4 : 0;
        base.autoDetectTransparency = false;
        Object.assign(base.configuration, {
            gammaCorrection: false, halfRes: !quality.fullAO, aoRadius: 2.4, distanceFalloff: 1, intensity: 3.1,
            aoSamples: quality.fullAO ? 16 : 8, denoiseSamples: quality.fullAO ? 8 : 4, denoiseRadius: 10
        });
    }
    composer.addPass(base);
    const depth = () => base.beautyRenderTarget.depthTexture;

    let wet = null;
    if (condition.wet > 0 && quality.reflections !== false) {
        wet = new DepthPass(camera, depth, WET, { uCameraWorld: { value: camera.matrixWorld }, uWet: { value: condition.wet }, uTime: { value: 0 } }, { STEPS: quality.fullAO ? 30 : 16 });
        composer.addPass(wet);
    }
    composer.addPass(new (occluded ? UnrealBloomPass : SmallBloom)(new THREE.Vector2(size.x / 2, size.y / 2), ...bloom));

    const grade = { ...IDENTITY_GRADE, ...condition.grade };
    const lens = new DepthPass(camera, depth, LENS, {
        uTexel: { value: new THREE.Vector2(1 / size.x, 1 / size.y) }, uAspect: { value: size.x / size.y },
        uReproject: { value: new THREE.Matrix4() }, uCameraWorld: { value: camera.matrixWorld },
        uBlur: { value: 0 }, uNear: { value: 13 }, uFocus: { value: 10 }, uAperture: { value: 0 }, uExposure: { value: condition.exposure ?? 1 },
        uTime: { value: 0 }, uRain: { value: 0 }, uFade: { value: 1 },
        uLift: { value: new THREE.Vector3(...grade.lift) }, uGain: { value: new THREE.Vector3(...grade.gain) },
        uSaturation: { value: grade.saturation }, uContrast: { value: grade.contrast }, uVignette: { value: grade.vignette }
    }, { TAPS: occluded ? 18 : 12 });
    composer.addPass(lens);
    // Smooths the stair-steps that multisampling leaves on very bright edges.
    if (quality.smaa !== false) composer.addPass(new SMAAPass(size.x, size.y));
    const clarity = new PicturePass(CLARITY, { uSharp: { value: quality.sharpness ?? 0.62 }, uTime: { value: 0 } });
    composer.addPass(clarity);

    const u = lens.material.uniforms;
    const current = new THREE.Matrix4();
    const previous = new THREE.Matrix4();
    const inverse = new THREE.Matrix4();
    let last = 0;
    let cut = true;
    // What the race or the cutscene asks of the lens this frame.
    const state = { focus: 10, aperture: 0, fade: 1, blur: quality.motionBlur ?? 0.3, near: 13 };

    return {
        state,
        motion: state.blur,
        // Tell the lens the camera jumped, or the jump would smear across one frame.
        cut() { cut = true; },
        render() {
            const now = performance.now() / 1000;
            const dt = Math.min(0.1, Math.max(0.004, now - last));
            last = now;
            camera.updateMatrixWorld();
            current.multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse);
            if (cut) { previous.copy(current); cut = false; }
            inverse.copy(current).invert();
            u.uReproject.value.multiplyMatrices(previous, inverse);
            previous.copy(current);
            // The same shutter whatever the frame rate: open for about 1/100 s.
            u.uBlur.value = state.blur * Math.min(1, 0.0095 / dt);
            u.uTime.value = clarity.material.uniforms.uTime.value = now % 97;
            u.uFocus.value = state.focus;
            u.uAperture.value = state.aperture;
            u.uNear.value = state.near;
            u.uFade.value = state.fade;
            u.uRain.value = condition.rain;
            if (wet) wet.material.uniforms.uTime.value = now % 97;
            composer.render();
        },
        resize(width, height) {
            composer.setSize(width, height);
            u.uAspect.value = width / Math.max(1, height);
        },
        setPixelRatio(ratio) { composer.setPixelRatio(ratio); },
        dispose() {
            renderer.toneMapping = previousMapping;
            for (const pass of composer.passes) pass.dispose?.();
            base.beautyRenderTarget.dispose();
            composer.dispose();
        }
    };
}

// Gives a road material standing water: darker when wet, smooth where the puddles are.
export function wetRoad(material, wet) {
    if (!(wet > 0)) return material;
    material.onBeforeCompile = (shader) => {
        shader.uniforms.uWet = { value: wet };
        shader.vertexShader = shader.vertexShader
            .replace('#include <common>', '#include <common>\nvarying vec3 vRoadPos;')
            .replace('#include <project_vertex>', '#include <project_vertex>\nvRoadPos = (modelMatrix * vec4(transformed, 1.0)).xyz;');
        shader.fragmentShader = shader.fragmentShader
            .replace('#include <common>', `#include <common>\nvarying vec3 vRoadPos; uniform float uWet; ${PUDDLES}`)
            .replace('#include <map_fragment>', '#include <map_fragment>\nfloat water = puddle(vRoadPos.xz, uWet);\ndiffuseColor.rgb *= mix(1.0, mix(0.52, 0.3, water), uWet);')
            .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\nroughnessFactor = mix(roughnessFactor, mix(0.34, 0.045, water), uWet);')
            .replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\nnormal = normalize(mix(normal, nonPerturbedNormal, water * uWet * 0.94));');
    };
    material.customProgramCacheKey = () => `wet-road-${wet}`;
    return material;
}
