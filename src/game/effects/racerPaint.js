import * as THREE from 'three';

// Paints the racer's leathers and helmet. The model carries each point's position on the
// resting body (tools/blender/build_racer_figure.py), and the panels are drawn from that, so
// their edges are sharp at any distance and stay put as the body bends.

// Everyone in the League has their own leathers: the colour of the hide, the trim, the cut of
// the panels, the helmet's design and the tint of the visor.
//   cut: 0 yoke, 1 sash, 2 chevrons, 3 halves      shell: 0 twin stripes, 1 broad stripe, 2 halves, 3 crown
const LOOKS = {
    player: { hide: 0x15161a, trim: 0xe4e4e0, cut: 0, shell: 0, visor: 0x0a0c12 },
    juniper: { hide: 0x121016, trim: 0x37e0c8, cut: 1, shell: 2, visor: 0x7a2fd0 },
    rex: { hide: 0x1b1b1c, trim: 0xf0b429, cut: 2, shell: 1, visor: 0x9c1c10 },
    ivy: { hide: 0xc9ccd2, trim: 0x15171c, cut: 0, shell: 3, visor: 0x2b5fc4 },
    niko: { hide: 0x0b1226, trim: 0xd9b25f, cut: 3, shell: 3, visor: 0xc08a2c },
    mara: { hide: 0x12303c, trim: 0xe9efe8, cut: 1, shell: 1, visor: 0x1f8f8a },
    brass: { hide: 0x2a1c12, trim: 0xd8c08a, cut: 2, shell: 2, visor: 0xb0571a },
    sable: { hide: 0x27303c, trim: 0x8fd4f2, cut: 3, shell: 0, visor: 0x5fb4e8 },
    kade: { hide: 0xb9b9b4, trim: 0xd62f2a, cut: 2, shell: 3, visor: 0xb01818 },
    dell: { hide: 0x23262c, trim: 0xf0ede4, cut: 0, shell: 1, visor: 0x0a0c12 },
    wren: { hide: 0x2c3328, trim: 0xf2b632, cut: 1, shell: 1, visor: 0x0a0c12 }
};
const SPARE = [LOOKS.player, ...['juniper', 'rex', 'ivy', 'mara', 'sable', 'brass'].map((name) => LOOKS[name])];

// A character's look, or a steady pick from the same wardrobe for any other name.
export function lookFor(who) {
    if (!who) return LOOKS.player;
    if (LOOKS[who]) return LOOKS[who];
    let hash = 7;
    for (const letter of String(who)) hash = (hash * 31 + letter.charCodeAt(0)) >>> 0;
    return { ...SPARE[hash % SPARE.length], cut: (hash >> 4) % 4, shell: (hash >> 7) % 4 };
}

const COMMON = `
    uniform vec3 uHide; uniform vec3 uTrim; uniform float uCut; uniform float uShell;
    varying vec3 vRest;
    float edge(float d) { float w = fwidth(d) * 0.75 + 1e-5; return smoothstep(-w, w, d); }
    vec2 along(vec3 p, vec3 a, vec3 b) { vec3 ba = b - a; float t = clamp(dot(p - a, ba) / dot(ba, ba), 0.0, 1.0); vec3 out3 = p - a - ba * t; return vec2(t, out3.x / max(length(out3), 1e-4)); }`;

const SUIT = `
    vec3 p = vec3(abs(vRest.x), vRest.y, vRest.z);
    vec3 leather = uHide, white = uTrim;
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
        float collar = edge(1.507 - p.y);
        float yoke, piping;
        if (uCut < 0.5) { yoke = edge(line); piping = edge(0.006 - abs(line + 0.004)); }
        else if (uCut < 1.5) {
            // A sash from one shoulder to the other hip, edged in the trim.
            float sash = abs(vRest.y - 1.27 - vRest.x * 1.15 * sign(vRest.z + 0.001)) - 0.085;
            yoke = edge(-sash); piping = edge(0.011 - abs(sash - 0.016)); flank *= 0.0;
        } else if (uCut < 2.5) {
            float v = p.y - 1.17 - 0.75 * p.x, step1 = mod(v, 0.105);
            float on = edge(v) * edge(0.315 - v);
            yoke = on * edge(0.066 - step1); piping = on * edge(0.006 - abs(step1 - 0.084)); flank *= 1.0 - on;
        } else { yoke = edge(vRest.x * sign(vRest.z + 0.001)); piping = edge(0.009 - p.x) * edge(p.z + 0.2); flank = 0.0; }
        yoke *= collar;
        suit = mix(leather, uPaint, max(flank, yoke));
        suit = mix(suit, white, piping * collar);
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
    float sweep = q.y + 0.25 * q.z;
    float white = edge(0.0085 - abs(sweep + 0.046)) * edge(0.055 - q.z);
    if (uShell < 0.5) white = max(white, edge(0.0105 - abs(stripe)) * edge(q.y - 0.056));
    else if (uShell < 1.5) { white = max(white, edge(0.027 - hx) * edge(q.y - 0.03)); suit = mix(suit, uHide, edge(0.0045 - abs(hx - 0.036)) * edge(q.y - 0.03)); }
    else if (uShell < 2.5) suit = mix(suit, uTrim, edge(q.x + 0.35 * (q.y - 0.02)));
    else {
        // A crown of points round the back and sides.
        float a = atan(q.x, -q.z) * 1.5915; float point = abs(fract(a) - 0.5);
        float d = q.y - 0.062 + 0.1 * point;
        suit = mix(suit, uTrim, edge(d)); suit = mix(suit, uHide, edge(0.004 - abs(d + 0.009)));
    }
    suit = mix(suit, uTrim, white);
    suit = mix(suit, vec3(0.012), edge(0.003 - abs(sweep + 0.06)) * edge(0.055 - q.z));
    float trim = max(edge(-0.107 - q.y), edge(0.0125 - abs(q.y + 0.072)) * edge(0.036 - hx) * edge(q.z - 0.11));
    // The recess around the visor.
    float eye = (0.0475 - 0.1 * hx) - abs(q.y - 0.012 - 0.18 * hx);
    trim = max(trim, edge(eye) * edge(q.z - 0.004));
    suit = mix(suit, vec3(0.012), trim); rough = mix(rough, 0.5, trim);`;

const CREW_HELMET = `
    vec3 q = vRest - vec3(0.0, 1.665, 0.005); float hx = abs(q.x);
    vec3 suit = uPaint; float rough = 0.22;
    suit = mix(suit, uTrim, edge(0.02 - hx) + edge(0.004 - abs(hx - 0.029)));
    suit = mix(suit, uHide, edge(0.007 - abs(q.y - 0.012 + 0.2 * q.z)) * edge(0.03 - q.z));`;

const PAINTED = { Racer_Suit: SUIT, Racer_Helmet: HELMET, Crew_Helmet: CREW_HELMET };

export function paintRacer(material, colour, look = LOOKS.player, { simple = false } = {}) {
    const code = PAINTED[material.name] || null;
    let own = material.clone();
    if (simple && material.isMeshPhysicalMaterial) {
        own = new THREE.MeshStandardMaterial({ color: material.color, roughness: material.roughness, metalness: material.metalness });
        own.name = material.name;
    }
    own.envMapIntensity = own.name === 'Racer_Visor' || own.name === 'Crew_Lens' ? 1.7 : 1;
    if (own.name === 'Racer_Visor' && look.visor !== LOOKS.player.visor) {
        // A mirrored tint.
        own.color.set(look.visor);
        own.metalness = 0.85;
        own.roughness = 0.07;
    }
    if (!code) return own;
    own.color.set(0xffffff);
    const uniforms = {
        uPaint: { value: new THREE.Color(colour) }, uHide: { value: new THREE.Color(look.hide) }, uTrim: { value: new THREE.Color(look.trim) },
        uCut: { value: look.cut }, uShell: { value: look.shell }
    };
    // Paint and hide too close to tell apart would leave a plain suit: darken or lighten the hide.
    const gap = Math.abs(uniforms.uPaint.value.r - uniforms.uHide.value.r) + Math.abs(uniforms.uPaint.value.g - uniforms.uHide.value.g) + Math.abs(uniforms.uPaint.value.b - uniforms.uHide.value.b);
    if (gap < 0.2) uniforms.uHide.value.set(uniforms.uPaint.value.getHSL({}).l > 0.35 ? 0x15161a : 0x8f949c);
    own.onBeforeCompile = (shader) => {
        Object.assign(shader.uniforms, uniforms);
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
// The figure is modelled with its arms held out (RAISED in the build script): lower them.
const RAISED = THREE.MathUtils.degToRad(42);
export function prepareRacer(scene) {
    scene.updateMatrixWorld(true);
    for (const [name, sign] of [['UpperArm_L', -1], ['UpperArm_R', 1]]) {
        const bone = scene.getObjectByName(name);
        if (!bone || bone.userData.lowered) continue;
        bone.userData.lowered = true;
        const world = bone.getWorldQuaternion(new THREE.Quaternion()).premultiply(new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 0, 1), sign * RAISED));
        bone.quaternion.copy(bone.parent.getWorldQuaternion(new THREE.Quaternion()).invert().multiply(world));
    }
    scene.traverse((child) => {
        const geometry = child.geometry;
        if (!geometry || geometry.attributes.aRestXY || !geometry.attributes.uv) return;
        geometry.setAttribute('aRestXY', geometry.attributes.uv);
        geometry.setAttribute('aRestZ', geometry.attributes.uv1);
    });
    return scene;
}
