import * as THREE from 'three';

// Paints the racer's leathers and helmet. The model carries each point's position on the
// resting body (tools/blender/build_racer_figure.py), and the panels are drawn from that, so
// their edges are sharp at any distance and stay put as the body bends.

const COMMON = `
    varying vec3 vRest;
    float edge(float d) { float w = fwidth(d) * 0.75 + 1e-5; return smoothstep(-w, w, d); }
    vec2 along(vec3 p, vec3 a, vec3 b) { vec3 ba = b - a; float t = clamp(dot(p - a, ba) / dot(ba, ba), 0.0, 1.0); vec3 out3 = p - a - ba * t; return vec2(t, out3.x / max(length(out3), 1e-4)); }`;

const SUIT = `
    vec3 p = vec3(abs(vRest.x), vRest.y, vRest.z);
    vec3 leather = vec3(0.016, 0.017, 0.02), white = vec3(0.7);
    vec3 suit = leather; float rough = 0.5;
    if (p.y < 0.327 && p.x < 0.24) {
        // Boots: black, a coloured shin plate, a matt sole.
        float plate = edge(p.z - 0.03) * edge(0.045 - abs(p.x - 0.123)) * edge(p.y - 0.12) * edge(0.295 - p.y);
        suit = mix(vec3(0.011), uPaint, plate);
        rough = mix(0.34, 0.4, plate);
        if (p.y < 0.026) { suit = vec3(0.02); rough = 0.95; }
    } else if (p.x > 0.2 && p.y < 0.995) {
        // Gloves, with a coloured plate on the back of the hand.
        float plate = edge(p.x - 0.306) * edge(p.y - 0.815) * edge(0.875 - p.y);
        suit = mix(vec3(0.013), uPaint, plate);
        rough = 0.55;
    } else if (p.x > 0.158 + 0.03 * smoothstep(1.3, 1.1, p.y) && p.y > 0.98) {
        // Sleeves: coloured down the outside, with two bands.
        vec2 upper = along(p, vec3(0.182, 1.418, -0.018), vec3(0.262, 1.15, -0.035));
        vec2 lower = along(p, vec3(0.262, 1.15, -0.035), vec3(0.288, 0.915, 0.03));
        float t = upper.x < 1.0 ? upper.x * 0.5 : 0.5 + lower.x * 0.5;
        float outer = edge((upper.x < 1.0 ? upper.y : lower.y) - 0.08 + 0.25 * t);
        float band = edge(0.012 - abs(t - 0.37)) + edge(0.007 - abs(t - 0.415));
        suit = mix(leather, uPaint, outer);
        suit = mix(suit, white, clamp(band, 0.0, 1.0) * outer);
        rough = mix(0.5, 0.42, outer);
    } else if (p.y > 1.04) {
        // Body: a coloured yoke over a white line, coloured flanks, black between.
        float line = p.y - (1.33 - 0.42 * p.x * (p.z > 0.0 ? 1.0 : 0.2));
        float flank = edge(p.x - (0.118 + 0.022 * sin(p.y * 9.0)));
        float yoke = edge(line) * edge(1.507 - p.y);
        suit = mix(leather, uPaint, max(flank, yoke));
        suit = mix(suit, white, edge(0.006 - abs(line + 0.004)) * edge(1.507 - p.y));
        rough = mix(0.5, 0.42, max(flank, yoke));
    } else if (p.y < 0.93) {
        // Legs: a stripe down the outside that tapers to the knee and widens again.
        vec2 leg = p.y > 0.5 ? along(p, vec3(0.092, 0.92, 0.0), vec3(0.118, 0.5, 0.012)) : along(p, vec3(0.118, 0.5, 0.012), vec3(0.128, 0.095, -0.022));
        float width = 0.62 + 0.22 * exp(-pow((p.y - 0.52) / 0.09, 2.0));
        float outer = edge(leg.y - width) * edge(0.9 - p.y);
        suit = mix(leather, uPaint, outer);
        suit = mix(suit, white, outer * edge(0.008 - abs(p.y - 0.66 + 0.3 * p.z)));
        float knee = edge(0.05 - length(vec2(p.x - 0.122, (p.y - 0.505) * 0.75))) * edge(p.z - 0.05);
        suit = mix(suit, vec3(0.03), knee);
        rough = mix(0.5, 0.42, outer);
    }`;

const HELMET = `
    vec3 q = vRest - vec3(0.0, 1.665, 0.005); float hx = abs(q.x);
    vec3 suit = uPaint; float rough = 0.13;
    float stripe = hx - (0.05 + 0.1 * abs(q.y - 0.06));
    float white = edge(0.0105 - abs(stripe)) * edge(q.y - 0.056);
    float sweep = q.y + 0.25 * q.z;
    white = max(white, edge(0.0085 - abs(sweep + 0.046)) * edge(0.055 - q.z));
    suit = mix(suit, vec3(0.74), white);
    suit = mix(suit, vec3(0.012), edge(0.003 - abs(sweep + 0.06)) * edge(0.055 - q.z));
    float trim = max(edge(-0.107 - q.y), edge(0.0125 - abs(q.y + 0.072)) * edge(0.036 - hx) * edge(q.z - 0.11));
    // The recess around the visor.
    float eye = (0.0475 - 0.1 * hx) - abs(q.y - 0.012 - 0.18 * hx);
    trim = max(trim, edge(eye) * edge(q.z - 0.004));
    suit = mix(suit, vec3(0.012), trim); rough = mix(rough, 0.5, trim);`;

export function paintRacer(material, colour) {
    const own = material.clone();
    const code = own.name === 'Racer_Suit' ? SUIT : own.name === 'Racer_Helmet' ? HELMET : null;
    own.envMapIntensity = own.name === 'Racer_Visor' ? 1.7 : 1;
    if (!code) return own;
    own.color.set(0xffffff);
    const paint = { value: new THREE.Color(colour) };
    own.onBeforeCompile = (shader) => {
        shader.uniforms.uPaint = paint;
        // The two UV sets are positions, not texture coordinates: read them directly.
        shader.vertexShader = shader.vertexShader
            .replace('#include <common>', '#include <common>\nattribute vec2 aRestXY; attribute vec2 aRestZ; varying vec3 vRest;')
            .replace('#include <begin_vertex>', '#include <begin_vertex>\nvRest = vec3(aRestXY, aRestZ.x);');
        shader.fragmentShader = shader.fragmentShader
            .replace('#include <common>', `#include <common>\nuniform vec3 uPaint; ${COMMON}`)
            .replace('#include <map_fragment>', `${code}\ndiffuseColor.rgb = suit;`)
            .replace('#include <roughnessmap_fragment>', 'float roughnessFactor = rough;');
    };
    own.customProgramCacheKey = () => `racer-${own.name}`;
    return own;
}

// The exporter stores the rest position as UVs; give the attributes the names the shader uses.
export function prepareRacer(scene) {
    scene.traverse((child) => {
        const geometry = child.geometry;
        if (!geometry || geometry.attributes.aRestXY || !geometry.attributes.uv) return;
        geometry.setAttribute('aRestXY', geometry.attributes.uv);
        geometry.setAttribute('aRestZ', geometry.attributes.uv1);
    });
    return scene;
}
