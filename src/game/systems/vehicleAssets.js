import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { loadCarSheets, prepareCar } from '../effects/carPaint.js';

// Vehicle models, shared by the garage and the race. A sculpted car also needs its paint
// sheets; they travel with the model as scene.userData.sheets.
const BASE = `${import.meta.env.BASE_URL || '/'}models/blender/`;
const loader = new GLTFLoader();
const cache = new Map();

export function loadVehicle(filename) {
    if (!cache.has(filename)) {
        const id = filename.replace(/\.glb$/, '');
        const sculpted = /^(car_|traffic_(sedan|hatch|van))/.test(id);
        const pending = Promise.all([loader.loadAsync(`${BASE}${filename}`), sculpted ? loadCarSheets(id) : null]).then(([gltf, sheets]) => {
            if (sheets) {
                prepareCar(gltf.scene);
                // Not enumerable: cloning a model copies userData through JSON, textures and all.
                Object.defineProperty(gltf.scene.userData, 'sheets', { value: sheets });
            }
            return gltf.scene;
        });
        // A failed download must not be remembered, or every later race would fail the same way.
        pending.catch(() => cache.delete(filename));
        cache.set(filename, pending);
    }
    return cache.get(filename);
}
