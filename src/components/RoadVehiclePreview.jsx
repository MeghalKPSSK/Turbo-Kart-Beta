import { useEffect, useRef, useState } from 'react';
import * as THREE from 'three';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { createVehicleVisual } from '../game/systems/vehicleModel';
import { loadRider } from '../game/systems/director';
import { loadVehicle } from '../game/systems/vehicleAssets';
import { graphicsSupport, limitTextures } from '../game/graphics/support';
import { isTouchDevice } from '../state/settings';

const pictureOf = (vehicle) => `${import.meta.env.BASE_URL || '/'}cards/vehicle_${vehicle.id}.webp`;

// The turntable: one renderer for as long as it is on screen, whatever is standing on it.
function createStage(host, onLost) {
    const phone = isTouchDevice();
    const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, phone ? 1.5 : 2));
    limitTextures(renderer, phone ? 1024 : 0);
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    // Neutral tone mapping keeps saturated paint its own colour; the filmic curve turned
    // bright reds and blues pale in daylight.
    renderer.toneMapping = THREE.NeutralToneMapping;
    renderer.toneMappingExposure = 0.98;
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    let live = true;
    renderer.domElement.addEventListener('webglcontextlost', (event) => { event.preventDefault(); if (live) onLost(); });
    host.appendChild(renderer.domElement);

    const scene = new THREE.Scene();
    const room = new RoomEnvironment();
    const generator = new THREE.PMREMGenerator(renderer);
    const environment = generator.fromScene(room, 0.04).texture;
    room.dispose();
    generator.dispose();
    scene.environment = environment;
    scene.environmentIntensity = 0.22;
    const camera = new THREE.PerspectiveCamera(31, 1, 0.1, 100);
    scene.add(new THREE.HemisphereLight(0xe2f0ff, 0x18222c, 1.55));
    const key = new THREE.DirectionalLight(0xffead7, 2.5);
    key.position.set(-4, 9, 6);
    key.castShadow = true;
    key.shadow.mapSize.set(1024, 1024);
    key.shadow.radius = 5;
    Object.assign(key.shadow.camera, { near: 0.5, far: 28, left: -7, right: 7, top: 7, bottom: -7 });
    key.shadow.bias = -0.00025;
    scene.add(key);
    const rim = new THREE.DirectionalLight(0x74b8ff, 1.25);
    rim.position.set(6, 5, -5);
    scene.add(rim);
    const floor = new THREE.Mesh(new THREE.PlaneGeometry(1000, 1000), new THREE.ShadowMaterial({ color: 0x000000, opacity: 0.28 }));
    floor.rotation.x = -Math.PI / 2;
    floor.position.y = -0.025;
    floor.receiveShadow = true;
    scene.add(floor);

    let visual = null;
    let size = null;
    // Fits both the rider's full helmet and the vehicle's longest dimension.
    const frame = () => {
        const width = Math.max(1, host.clientWidth);
        const height = Math.max(1, host.clientHeight);
        renderer.setSize(width, height);
        camera.aspect = width / height;
        if (size) {
            const focus = Math.max(0.75, size.y * 0.5);
            const span = Math.max(size.x, size.z, 2.2);
            const vertical = THREE.MathUtils.degToRad(camera.fov * 0.5);
            const horizontal = Math.atan(Math.tan(vertical) * camera.aspect);
            const y = Math.max(1.65, size.y * 0.76);
            const reach = Math.hypot(1.02, 0.76);
            const up = Math.sqrt(Math.max(0, (size.y * 1.16 / (2 * Math.tan(vertical))) ** 2 - (y - focus) ** 2)) / reach;
            const across = span * 1.16 / (2 * Math.tan(horizontal) * reach);
            const distance = Math.max(span * 1.16, up, across);
            camera.position.set(distance * 1.02, y, distance * 0.76);
            camera.lookAt(0, focus, 0);
        }
        camera.updateProjectionMatrix();
    };
    const observer = new ResizeObserver(frame);
    observer.observe(host);
    frame();

    let request = 0;
    let previous = performance.now();
    let drawn = null;
    const render = (now) => {
        if (!live) return;
        const delta = Math.min(0.05, (now - previous) / 1000);
        previous = now;
        if (visual) {
            visual.root.rotation.y += delta * 0.18;
            for (const wheel of visual.wheels) wheel.spin.rotation.x += delta * 2.0 / wheel.radius;
        }
        renderer.render(scene, camera);
        if (visual && drawn) { const tell = drawn; drawn = null; tell(somethingDrawn(renderer)); }
        request = requestAnimationFrame(render);
    };
    request = requestAnimationFrame(render);

    return {
        // `tell(ok)` is called once the machine has been drawn: false if nothing came out.
        show(next, scale, tell) {
            if (visual) { scene.remove(visual.root); visual.dispose(); }
            const angle = visual ? visual.root.rotation.y : 0.18;
            visual = next;
            const model = visual.root;
            model.rotation.y = 0.18;
            model.scale.setScalar(scale);
            const bounds = new THREE.Box3().setFromObject(model);
            const centre = bounds.getCenter(new THREE.Vector3());
            size = bounds.getSize(new THREE.Vector3());
            model.position.set(-centre.x, -bounds.min.y, -centre.z);
            model.rotation.y = angle;
            scene.add(model);
            frame();
            drawn = tell;
        },
        dispose() {
            live = false;
            cancelAnimationFrame(request);
            observer.disconnect();
            visual?.dispose();
            floor.geometry.dispose();
            floor.material.dispose();
            environment.dispose();
            renderer.dispose();
            // Browsers allow only a few live 3D pictures: hand this one back before a race needs it.
            renderer.forceContextLoss();
            renderer.domElement.remove();
        }
    };
}

function somethingDrawn(renderer) {
    const gl = renderer.getContext();
    if (gl.isContextLost()) return false;
    const width = gl.drawingBufferWidth, height = gl.drawingBufferHeight;
    if (width < 40 || height < 40) return true;       // too small to judge (still being laid out)
    const row = new Uint8Array(width * 4);
    gl.readPixels(0, Math.floor(height * 0.42), width, 1, gl.RGBA, gl.UNSIGNED_BYTE, row);
    for (let i = 3; i < row.length; i += 4) if (row[i] > 200) return true;
    return false;
}

// The machine in 3D. A picture of it stands in until the model has loaded, and stays if this
// browser cannot draw it.
export default function RoadVehiclePreview({ vehicle, paint, className = '' }) {
    const hostRef = useRef(null);
    const stageRef = useRef(null);
    const [attempt, setAttempt] = useState(0);
    const [ready, setReady] = useState(false);
    const [flat, setFlat] = useState(() => !graphicsSupport().webgl);

    useEffect(() => {
        if (flat || !hostRef.current) return undefined;
        let stage = null;
        try {
            stage = createStage(hostRef.current, () => { setReady(false); if (attempt < 1) setAttempt(attempt + 1); else setFlat(true); });
        } catch (error) {
            console.warn('No 3D preview on this browser.', error);
            queueMicrotask(() => setFlat(true));
            return undefined;
        }
        stageRef.current = stage;
        return () => { stageRef.current = null; stage.dispose(); };
    }, [flat, attempt]);

    useEffect(() => {
        if (flat || !vehicle) return undefined;
        let active = true;
        Promise.all([loadVehicle(vehicle.model), vehicle.type === 'BIKE' ? loadRider() : null]).then(([source, figure]) => {
            if (!active || !stageRef.current) return;
            // Same builder as the race, so what is on the turntable is what is on the grid.
            const visual = createVehicleVisual(source, { paint, figure, vehicleId: vehicle.id, simple: isTouchDevice() });
            stageRef.current.show(visual, vehicle.type === 'CAR' ? 1.05 : 1.18, (ok) => { if (active) { if (ok) setReady(true); else setFlat(true); } });
        }).catch((error) => {
            console.error(`Vehicle preview failed for ${vehicle.name}.`, error);
            if (active) setFlat(true);
        });
        return () => { active = false; };
    }, [vehicle, paint, flat, attempt]);

    return (
        <div className={`road-vehicle-preview ${className}`} data-preview={flat ? 'picture' : ready ? 'live' : 'loading'} aria-label={`Vehicle preview: ${vehicle?.name || 'vehicle'}`}>
            <div className="preview-stage" ref={hostRef} />
            {vehicle && !ready && <img className="preview-picture" src={pictureOf(vehicle)} alt={vehicle.name} />}
        </div>
    );
}
