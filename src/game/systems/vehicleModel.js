import * as THREE from 'three';

// Builds a renderable vehicle from a Blender GLB.
//
// The exported cars carry a non-uniform scale (1, 1, 0.93) on their root node and the
// wheel pivots are children of it. Spinning or steering a wheel under a non-uniformly
// scaled parent shears it into an egg, which is what made the wheels wobble. Here the
// body keeps the scale, while every wheel is lifted out into its own unscaled
// mount -> steer -> spin chain at the same world position.

const _box = new THREE.Box3();
const _size = new THREE.Vector3();

function springTo(visual, key, target, dt, stiffness = 42, damping = 13) {
    const motion = visual.motion || (visual.motion = {});
    const state = motion[key] || (motion[key] = { value: 0, velocity: 0 });
    const step = Math.min(dt, 0.05);
    const acceleration = (target - state.value) * stiffness - state.velocity * damping;
    state.velocity += acceleration * step;
    state.value += state.velocity * step;
    return state.value;
}

function paintMaterial(source, color) {
    const material = source.clone();
    if ((material.name || '').toLowerCase().includes('vehiclepaint')) {
        material.color.copy(color);
        // Metallic paint under a glossy lacquer, which is what catches the sky and street lights.
        material.roughness = 0.3;
        material.metalness = 0.5;
        // The race sky and city lamps are the main paint reflections in this game.
        // A little extra environment response keeps every selected livery readable.
        material.envMapIntensity = 1.35;
        if ('clearcoat' in material) {
            material.clearcoat = 1;
            material.clearcoatRoughness = 0.07;
        }
        if (material.emissive) material.emissive.set(0x000000);
    }
    return material;
}

export function createVehicleVisual(sourceScene, { paint = 0xe83e2d, spec = null, castShadow = true } = {}) {
    const color = new THREE.Color(paint);
    const clone = sourceScene.clone(true);
    clone.updateMatrixWorld(true);
    const modelRoot = clone.children.length === 1 ? clone.children[0] : clone;
    const rootScale = modelRoot.scale.clone();

    const materials = [];
    modelRoot.traverse((child) => {
        if (!child.isMesh) return;
        child.castShadow = castShadow;
        child.receiveShadow = true;
        child.material = Array.isArray(child.material)
            ? child.material.map((m) => paintMaterial(m, color))
            : paintMaterial(child.material, color);
        (Array.isArray(child.material) ? child.material : [child.material]).forEach((m) => materials.push(m));
    });

    const pivots = [];
    modelRoot.traverse((child) => {
        if (child.name.startsWith('WheelPivot_')) pivots.push(child);
    });

    // Everything that is not a wheel stays together under the (scaled) body group.
    const bodyGroup = new THREE.Group();
    bodyGroup.name = 'VehicleBody';
    bodyGroup.scale.copy(rootScale);
    const isBike = pivots.length > 0 && pivots.every((pivot) => pivot.name.includes('Front') || pivot.name.includes('Rear'))
        && pivots.every((pivot) => Math.abs(pivot.position.x) < 0.01);
    const riderGroup = isBike ? new THREE.Group() : null;
    if (riderGroup) {
        riderGroup.name = 'RiderMotion';
        riderGroup.scale.copy(rootScale);
    }
    let rider = null;
    let riderHead = null;
    const riderArms = [];
    const riderLegs = [];
    for (const child of [...modelRoot.children]) {
        if (pivots.includes(child)) continue;
        if (riderGroup && child.name === 'RiderRig') {
            rider = child;
            riderGroup.add(child);
        } else {
            bodyGroup.add(child);
        }
    }
    // Wheel pivots nested deeper than the root (not expected) are detached the same way.
    for (const pivot of pivots) if (pivot.parent && pivot.parent !== modelRoot) pivot.parent.remove(pivot);
    // The rig holds the rider twice: seated on the bike (Rider*) and standing (Stand*), shown
    // when the rider is off it after a crash (see setRiderPose).
    const stand = { core: null, head: null, arms: [], legs: [], parts: [] };
    const seated = [];
    if (rider) rider.traverse((child) => {
        if (child.name.startsWith('RiderArm_')) riderArms.push(child);
        if (child.name.startsWith('RiderLeg_')) riderLegs.push(child);
        if (child.name === 'RiderHead') riderHead = child;
        if (/^Rider(Core|Head|Arm_|Leg_)/.test(child.name)) seated.push(child);
        if (child.name.startsWith('StandArm_')) stand.arms.push(child);
        if (child.name.startsWith('StandLeg_')) stand.legs.push(child);
        if (child.name === 'StandHead') stand.head = child;
        if (child.name === 'StandCore') stand.core = child;
        if (/^Stand(Core|Head|Arm_|Leg_)/.test(child.name)) stand.parts.push(child);
    });
    for (const part of stand.parts) part.visible = false;

    const root = new THREE.Group();
    root.name = 'VehicleVisual';
    const lean = new THREE.Group();
    lean.name = 'VehicleLean';
    root.add(lean);
    lean.add(bodyGroup);
    if (riderGroup) lean.add(riderGroup);

    const wheels = [];
    for (const pivot of pivots) {
        const position = pivot.position.clone().multiply(rootScale);
        const isFront = pivot.name.includes('Front');
        const mount = new THREE.Group();
        mount.position.copy(position);
        const steer = new THREE.Group();
        const spin = pivot;
        spin.position.set(0, 0, 0);
        spin.scale.set(1, 1, 1);
        spin.rotation.set(0, 0, 0);
        spin.quaternion.identity();
        mount.add(steer);
        steer.add(spin);
        lean.add(mount);
        _box.setFromObject(spin);
        _box.getSize(_size);
        const radius = Math.max(_size.y, _size.z) / 2 || 0.5;
        wheels.push({ mount, steer, spin, isFront, side: Math.sign(position.x), baseY: position.y, baseX: position.x, radius });
    }
    const bikeModel = wheels.every((w) => Math.abs(w.baseX) < 0.01);

    // Physics wheels -> visual wheels: cars map one to one by corner, bikes average the pair.
    if (spec) {
        for (const wheel of wheels) {
            const matches = spec.wheels
                .map((w, index) => ({ w, index }))
                .filter(({ w }) => w.front === wheel.isFront && (isBike || Math.sign(w.x) === wheel.side));
            wheel.physics = matches.map((m) => m.index);
        }
    }

    const dispose = () => materials.forEach((m) => m.dispose());
    return {
        root, lean, bodyGroup, riderGroup, rider, riderHead, riderArms, riderLegs, stand, seated, wheels, isBike: bikeModel, materials, dispose,
        riderHomePosition: riderGroup?.position.clone() || null,
        riderHomeQuaternion: riderGroup?.quaternion.clone() || null,
        riderHomeScale: riderGroup?.scale.clone() || null,
        riderDetached: false
    };
}


// Applies the live physics state to the visual: wheel spin, steering, suspension travel,
// body roll/pitch (cars) and lean (bikes).
// Shows the rider seated on the bike or standing (off it). A model without a standing rider
// keeps the seated one.
export function setRiderPose(visual, pose) {
    if (!visual.stand?.parts.length) return;
    const standing = pose === 'stand';
    for (const part of visual.stand.parts) part.visible = standing;
    for (const part of visual.seated) part.visible = !standing;
}

export function updateVehicleVisual(visual, vehicle, dt) {
    const spec = vehicle.spec;
    const sus = spec.suspension;
    for (const wheel of visual.wheels) {
        const list = wheel.physics || [];
        let spin = 0;
        let springLength = 0;
        let count = 0;
        for (const index of list) {
            const w = vehicle.wheels[index];
            spin += w.spin;
            springLength += w.springLength;
            count += 1;
        }
        if (!count) continue;
        spin /= count;
        springLength /= count;
        // Wheel centre relative to the chassis: a shorter spring lifts the wheel into the body.
        wheel.mount.position.y = wheel.baseY + (sus.springLengthAtRest - springLength);
        wheel.steer.rotation.y = wheel.isFront ? vehicle.steerAngle : 0;
        wheel.spin.rotation.x = spin;
    }
    const g = spec.gravity;
    if (visual.isBike) {
        // Use path curvature for steady-state bank and blend in a little measured lateral
        // acceleration for turn-in. This avoids the jittery lean caused by suspension impulses.
        const speed = Math.hypot(vehicle.velocity.x, vehicle.velocity.z);
        const curveAccel = speed * vehicle.courseRate;
        const lateral = vehicle.airborne ? 0 : curveAccel * 0.78 + vehicle.lateralAccel * 0.22;
        const target = THREE.MathUtils.clamp(Math.atan2(lateral, g), -0.82, 0.82);
        const steer = THREE.MathUtils.clamp(vehicle.steer || 0, -1, 1);
        const bank = springTo(visual, 'bikeBank', -target, dt, 38, 12.3);
        visual.lean.rotation.z = bank;
        visual.lean.rotation.x = springTo(visual, 'bikePitch', THREE.MathUtils.clamp(-vehicle.longAccel * 0.003, -0.05, 0.05), dt, 34, 11.7);
        if (visual.riderGroup && !visual.riderDetached) {
            const amount = Math.min(1, Math.abs(target) / 0.65);
            visual.riderGroup.position.x = springTo(visual, 'riderShift', Math.sign(target) * 0.055 * amount, dt, 28, 10.6);
        }
        if (visual.rider && !visual.riderDetached) {
            // Anticipate steering, then let the hips and shoulders follow the bike with lag.
            const torsoTarget = THREE.MathUtils.clamp(target * 0.18 + steer * 0.035, -0.2, 0.2);
            visual.rider.rotation.z = springTo(visual, 'riderTorso', torsoTarget, dt, 27, 10.4);
            visual.rider.rotation.x = springTo(visual, 'riderPitch', THREE.MathUtils.clamp(vehicle.longAccel * 0.0018, -0.08, 0.08), dt, 24, 9.8);
        }
        if (visual.riderHead && !visual.riderDetached) {
            const headLevel = THREE.MathUtils.clamp(target * 0.67, -0.48, 0.48);
            visual.riderHead.rotation.z = springTo(visual, 'riderHeadRoll', headLevel, dt, 31, 11.1);
            visual.riderHead.rotation.y = springTo(visual, 'riderHeadYaw', THREE.MathUtils.clamp(steer * 0.12, -0.12, 0.12), dt, 25, 10);
            visual.riderHead.rotation.x = springTo(visual, 'riderHeadPitch', THREE.MathUtils.clamp(vehicle.longAccel * 0.0023, -0.1, 0.1), dt, 24, 9.8);
        }
        if (!visual.riderDetached) {
            const armX = THREE.MathUtils.clamp(-vehicle.longAccel * 0.002, -0.08, 0.08);
            for (let i = 0; i < visual.riderArms.length; i += 1) {
                const side = i === 0 ? 1 : -1;
                visual.riderArms[i].rotation.x = springTo(visual, `riderArm${i}`, armX + steer * side * 0.018, dt, 24, 9.8);
                visual.riderArms[i].rotation.z = springTo(visual, `riderArmSide${i}`, -target * 0.045, dt, 24, 9.8);
            }
            for (let i = 0; i < visual.riderLegs.length; i += 1) {
                const side = i === 0 ? 1 : -1;
                visual.riderLegs[i].rotation.x = springTo(visual, `riderLeg${i}`, THREE.MathUtils.clamp(vehicle.longAccel * 0.0012, -0.05, 0.05), dt, 22, 9.4);
                visual.riderLegs[i].rotation.z = springTo(visual, `riderLegSide${i}`, Math.sign(target) * side * Math.min(0.07, Math.abs(target) * 0.09), dt, 22, 9.4);
            }
        }
    } else {
        const roll = THREE.MathUtils.clamp(-vehicle.lateralAccel * 0.0036, -0.08, 0.08);
        const pitch = THREE.MathUtils.clamp(vehicle.longAccel * 0.0028, -0.06, 0.06);
        visual.lean.rotation.z += (roll - visual.lean.rotation.z) * Math.min(1, dt * 7);
        visual.lean.rotation.x += (pitch - visual.lean.rotation.x) * Math.min(1, dt * 7);
    }
}
