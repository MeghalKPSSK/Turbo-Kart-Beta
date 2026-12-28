import * as THREE from 'three';

// Falling rain around the camera: streaks in a box that wraps as the camera moves through it,
// and rings where drops land on the road.
export function createRain(scene, { amount = 1, quality = 1 } = {}) {
    if (amount <= 0) return null;
    const count = Math.round(5200 * amount * quality);
    const box = new THREE.Vector3(46, 26, 46);
    const geometry = new THREE.InstancedBufferGeometry();
    geometry.setAttribute('position', new THREE.Float32BufferAttribute([-1, 0, 0, 1, 0, 0, 1, 1, 0, -1, 1, 0], 3));
    geometry.setIndex([0, 1, 2, 0, 2, 3]);
    const seeds = new Float32Array(count * 4);
    for (let i = 0; i < seeds.length; i += 1) seeds[i] = Math.random();
    geometry.setAttribute('seed', new THREE.InstancedBufferAttribute(seeds, 4));
    geometry.instanceCount = count;
    const uniforms = { uTime: { value: 0 }, uBox: { value: box }, uEye: { value: new THREE.Vector3() }, uDrift: { value: new THREE.Vector3() }, uColour: { value: new THREE.Color(0xaebfd2) } };
    const material = new THREE.ShaderMaterial({
        uniforms, transparent: true, depthWrite: false, fog: false, side: THREE.DoubleSide,
        vertexShader: `
            attribute vec4 seed; uniform float uTime; uniform vec3 uBox; uniform vec3 uEye; uniform vec3 uDrift; varying float vFade; varying float vAlong;
            void main() {
                float fall = 17.0 + seed.w * 7.0;
                vec3 wind = vec3(1.6, -fall, 0.9);
                vec3 p = seed.xyz * uBox + wind * uTime;
                p = mod(p - uEye + uBox * 0.5, uBox) - uBox * 0.5 + uEye;
                // The streak lies along the drop's motion as the moving camera sees it.
                vec3 motion = (wind - uDrift) * 0.021;
                vec3 top = p - motion;
                vec4 a = viewMatrix * vec4(p, 1.0), b = viewMatrix * vec4(top, 1.0);
                vec3 along = normalize(b.xyz - a.xyz + 1e-5);
                vec3 side = normalize(cross(along, normalize(a.xyz)));
                vec4 at = mix(a, b, position.y);
                at.xyz += side * position.x * (0.005 + 0.0009 * -a.z);
                vFade = smoothstep(0.6, 3.0, -a.z) * (1.0 - smoothstep(14.0, 23.0, length(p - uEye)));
                vAlong = position.y;
                gl_Position = projectionMatrix * at;
            }`,
        fragmentShader: 'uniform vec3 uColour; varying float vFade; varying float vAlong; void main() { gl_FragColor = vec4(uColour * 0.8, vFade * 0.42 * smoothstep(0.0, 0.3, vAlong) * smoothstep(1.0, 0.5, vAlong)); }'
    });
    const mesh = new THREE.Mesh(geometry, material);
    mesh.frustumCulled = false;
    mesh.renderOrder = 8;
    scene.add(mesh);
    const previous = new THREE.Vector3();
    let first = true;
    return {
        mesh,
        update(dt, camera) {
            uniforms.uTime.value += dt;
            if (dt > 0 && !first) uniforms.uDrift.value.subVectors(camera.position, previous).divideScalar(dt).clampLength(0, 75);
            first = false;
            previous.copy(camera.position);
            uniforms.uEye.value.copy(camera.position);
        },
        dispose() { scene.remove(mesh); geometry.dispose(); material.dispose(); }
    };
}
