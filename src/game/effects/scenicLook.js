import * as THREE from 'three';
import { mergeVertices } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { applyAtmosphere } from './atmosphere.js';
import { createFilm, wetRoad } from './film.js';
import { loadProgress } from '../loadProgress.js';
import { carve, fillSea, makeCrags, paintLanes, raiseMountains, scatterProps, scatterRocks } from './roadDressing.js';
import { TREE_SPECIES, loadBackdrop, loadImage, loadModel, loadSky, plantTrees, surface, tiled, treeParts } from './cityLook.js';

// The look of the scenic circuits. Like the city look, it dresses the Blender export at load
// time: the terrain gets photographic rock, meadow and snow blended by slope and height, the
// sky is a real photograph that also lights the scene, mist hangs in the distance, and the
// generated cone trees are replaced by forests of scanned trees (positions come from
// tools/assets/place_scenic_trees.mjs). Textures and skies are CC0 from Poly Haven.

// Which themes have been brought up to this standard, and how each one looks.
export const SCENIC_THEMES = {
    mountain_adventure: {
        sky: 'day',
        snowAbove: 95,              // metres above the lowest point of the road
        mist: 0xbfd0e2,
        fog: [240, 1500],
        terrainTint: [1, 1, 1],
        light: [0xcfe0f5, 0x5a5346, 0xfff3dd, 0xa9c6ea],
        // Autumn in the mountains: most trees have turned. With recolour the entries are the
        // leaf colour itself (white keeps the tree green), not a multiplier.
        recolour: true,
        foliage: [[1, 1, 1], [1.0, 0.42, 0.07], [1.0, 0.72, 0.1], [0.78, 0.16, 0.05], [1.0, 0.55, 0.08], [1, 1, 1], [0.9, 0.3, 0.06]]
    },
    canyon: {
        sky: 'day', snowAbove: 10000, mist: 0xd1b995, fog: [180, 1250], terrainTint: [1.18, 0.94, 0.76],
        light: [0xffe0b0, 0x62513e, 0xffdfb0, 0xffbc7b],
        foliage: [[0.95, 0.82, 0.55], [1.2, 0.8, 0.42], [0.76, 0.72, 0.46]]
    },
    island: {
        sky: 'day', snowAbove: 10000, mist: 0x9ec8d6, fog: [220, 1450], terrainTint: [0.8, 1.08, 0.82],
        light: [0xd6f2ff, 0x40564b, 0xfff4db, 0x8ad2ec],
        foliage: [[0.5, 1.08, 0.62], [0.72, 1.18, 0.42], [0.42, 0.9, 0.54]]
    },
    volcano: {
        sky: 'dusk', snowAbove: 10000, mist: 0x88766d, fog: [170, 1050], terrainTint: [1.08, 0.88, 0.78],
        light: [0xc9c5ce, 0x393435, 0xffb28a, 0xb1a0ad], foliage: [[0.55, 0.52, 0.48]]
    },
    ice: {
        sky: 'day', snowAbove: -10000, mist: 0xb6c9d8, fog: [200, 1350], terrainTint: [0.78, 0.88, 1.08],
        light: [0xd8ecff, 0x526171, 0xe5f2ff, 0x8db6e0], foliage: [[0.58, 0.78, 0.82], [0.68, 0.84, 0.88]]
    },
    jungle: {
        sky: 'day', snowAbove: 10000, mist: 0x9ebc9d, fog: [150, 1050], terrainTint: [0.74, 1.12, 0.72],
        light: [0xc7dfc3, 0x394b36, 0xffe7b6, 0x8db9a0],
        foliage: [[0.48, 1.18, 0.45], [0.72, 1.28, 0.38], [0.36, 0.88, 0.46]]
    },
    industrial: {
        sky: 'dusk', snowAbove: 10000, mist: 0x767b80, fog: [160, 1150], terrainTint: [0.8, 0.82, 0.82],
        light: [0xaab5c7, 0x34383b, 0xffbd82, 0x91a9c8], foliage: [[0.65, 0.73, 0.58]]
    },
    coastal_sunset: {
        sky: 'day', snowAbove: 10000, mist: 0xb9c8c5, fog: [220, 1450], terrainTint: [1.08, 1.02, 0.84],
        light: [0xd6e5ef, 0x5a5547, 0xffd3a0, 0xa1c9dc],
        foliage: [[0.86, 1.02, 0.55], [1.15, 0.9, 0.48], [0.58, 0.84, 0.52]]
    }
};

// The country around each circuit: how high the distant ranges stand (metres; `terraces` steps
// them into canyon walls, `gap` opens the ring toward the sea) and how much loose rock lies about.
const COUNTRY = {
    mountain_adventure: { crags: { height: 15 }, mountains: { height: 540 }, rocks: { count: 160, reach: 90 } },
    canyon: { crags: { height: 24, terraces: 3 }, mountains: { height: 320, terraces: 5 }, rocks: { count: 110, size: 1.3 } },
    island: { crags: { height: 5 }, mountains: { height: 0 }, rocks: { count: 40 } },
    volcano: { crags: { height: 17 }, mountains: { height: 440 }, rocks: { count: 110, size: 1.2 } },
    ice: { crags: { height: 13 }, mountains: { height: 500 }, rocks: { count: 90 } },
    jungle: { crags: { height: 9 }, mountains: { height: 300 }, rocks: { count: 50 } },
    industrial: { crags: { height: 4 }, mountains: { height: 170 }, rocks: { count: 30 } },
    coastal_sunset: { crags: { height: 11 }, mountains: { height: 340, gap: 0.42 }, rocks: { count: 80 } }
};

// Scanned props (public/models/nature/prop_*.glb, from tools/blender/build_nature_props.py):
// how many of each per circuit theme. Sizes multiply the scan's real size: the small rock
// scans become boulders. `from`/`to` is the distance beyond the barrier, `bunch` > 1 keeps
// most of them close to the road, `slope` the steepest ground (0 flat, 1 vertical), `sink`
// how far into the ground they settle, `range` how far away they are drawn.
const PROPS = {
    boulder_dry: { size: [0.8, 2.3], from: 0, to: 70, bunch: 1.6, slope: 0.6, sink: 0.25, range: 520, shadow: true },
    rock_moss: { size: [0.5, 1.2], from: 2, to: 80, bunch: 1.4, slope: 0.55, sink: 0.2, range: 520, shadow: true },
    rock_round: { size: [10, 24], from: 0, to: 40, bunch: 1.8, slope: 0.7, sink: 0.3, range: 300, shadow: true },
    rock_slab: { size: [6, 13], from: 0, to: 40, bunch: 1.8, slope: 0.7, sink: 0.3, range: 300, shadow: true },
    stones: { size: [4, 10], from: 0, to: 20, bunch: 2.2, slope: 0.5, sink: 0.25, range: 160, shadow: false },
    stump: { size: [0.7, 1.2], from: 1, to: 45, bunch: 1.5, slope: 0.4, sink: 0.1, range: 260, shadow: true },
    fern: { size: [1.4, 2.4], from: 0, to: 25, bunch: 2.0, slope: 0.45, sink: 0, range: 170, shadow: false }
};
const SCATTER = {
    mountain_adventure: { boulder_dry: 90, rock_moss: 70, rock_round: 120, rock_slab: 90, stones: 260, stump: 50, fern: 420 },
    canyon: { boulder_dry: 220, rock_round: 160, rock_slab: 160, stones: 320 },
    island: { rock_moss: 50, rock_round: 60, stones: 140, fern: 520 },
    volcano: { boulder_dry: 120, rock_slab: 180, rock_round: 120, stones: 260 },
    ice: { boulder_dry: 80, rock_slab: 120, rock_round: 120, stones: 160 },
    jungle: { rock_moss: 120, stump: 70, stones: 140, fern: 900 },
    industrial: { rock_slab: 60, stones: 160, stump: 20 },
    coastal_sunset: { boulder_dry: 100, rock_moss: 50, rock_round: 120, stones: 220, fern: 200 }
};

const HIDDEN = /_(Scenery_Canopy|Scenery_Canopy_Light|Scenery_Trunk|Scenery_SnowTips|Ridge_Silhouette)$/;
// Rock props exported as plain shapes: boulders, cliffs, sea stacks. They take the landscape's rock.
const ROCKY = /_(Scenery_Boulder|Crater_Rock|SeaStack_Coral|Falls_Cliff|Beacon_Stone)$/;
// Things that stand on the landscape and must move with it when it is carved.
const GROUNDED = /_(Ice_Ridge|Scenery_Lava|Falls_Water|Lighthouse_Paint|Lighthouse_Lamp|Scenery_Steel|Landmark_Steel|Landmark_Accent)$/;
// The light and shadow patches are cells of the same landscape, coloured differently.
const TERRAIN = /_Terrain_(Base|Rock|High|LightPatches|ShadowPatches)$/;

// One material for the whole landscape. Textures are projected from three sides (so cliffs
// are not stretched) and blended: rock where it is steep, meadow where it is flat, snow on
// the high ground. A second, much larger sample of each texture breaks up the repeat.
function terrainMaterial({ meadow, rock, snow, snowline, tint }) {
    const material = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.94, metalness: 0 });
    material.onBeforeCompile = (shader) => {
        Object.assign(shader.uniforms, {
            tMeadow: { value: meadow }, tRock: { value: rock }, tSnow: { value: snow }, uSnowline: { value: snowline },
            uTerrainTint: { value: new THREE.Vector3(...tint) }
        });
        shader.vertexShader = shader.vertexShader
            .replace('#include <common>', '#include <common>\nvarying vec3 vTerrainPos;\nvarying vec3 vTerrainNormal;')
            .replace('#include <worldpos_vertex>', `#include <worldpos_vertex>
                vTerrainPos = (modelMatrix * vec4(transformed, 1.0)).xyz;
                vTerrainNormal = normalize(mat3(modelMatrix) * objectNormal);`);
        shader.fragmentShader = shader.fragmentShader
            .replace('#include <common>', `#include <common>
                uniform sampler2D tMeadow; uniform sampler2D tRock; uniform sampler2D tSnow; uniform float uSnowline; uniform vec3 uTerrainTint;
                varying vec3 vTerrainPos; varying vec3 vTerrainNormal;
                vec3 threeSided(sampler2D map, vec3 p, vec3 w, float scale) {
                    return texture2D(map, p.zy * scale).rgb * w.x + texture2D(map, p.xz * scale).rgb * w.y + texture2D(map, p.xy * scale).rgb * w.z;
                }`)
            .replace('#include <map_fragment>', `
                vec3 tn = normalize(vTerrainNormal);
                vec3 w = pow(abs(tn), vec3(4.0));
                w /= (w.x + w.y + w.z);
                float patchy = texture2D(tMeadow, vTerrainPos.xz * 0.0031).g;
                float veins = texture2D(tRock, vTerrainPos.xz * 0.0043).r;
                vec3 meadow = texture2D(tMeadow, vTerrainPos.xz * 0.085).rgb * mix(0.75, 1.25, patchy) * vec3(0.6, 1.0, 0.44);
                vec3 rock = threeSided(tRock, vTerrainPos, w, 0.045) * mix(0.78, 1.18, veins);
                vec3 snow = texture2D(tSnow, vTerrainPos.xz * 0.06).rgb * 1.08;     // grass and snow only lie on flat ground: one projection is enough
                float rockiness = 1.0 - smoothstep(0.6, 0.86, tn.y + (patchy - 0.5) * 0.14);
                // Crags and scree: bands of bare rock break through the grass wherever the
                // ground tilts at all, so a hillside is never one flat colour.
                float crag = texture2D(tRock, vTerrainPos.xz * 0.0017 + 0.31).g + patchy * 0.5;
                rockiness = max(rockiness, smoothstep(0.62, 0.8, crag + (1.0 - tn.y) * 1.7) * 0.9);
                rock *= mix(0.62, 1.0, veins);
                float snowiness = smoothstep(uSnowline - 22.0, uSnowline + 30.0, vTerrainPos.y + (patchy - 0.5) * 46.0 + (veins - 0.5) * 30.0) * smoothstep(0.3, 0.68, tn.y);
                diffuseColor.rgb = mix(mix(meadow, rock, rockiness), snow, snowiness) * uTerrainTint;
                // Close up, the grain of the stone and turf; from afar it melts away.
                float close = 1.0 - smoothstep(30.0, 150.0, length(vViewPosition));
                vec3 grain = threeSided(tRock, vTerrainPos, w, 0.31);
                diffuseColor.rgb *= mix(1.0, 0.55 + grain.g * 1.15, close * mix(0.45, 0.9, rockiness) * (1.0 - snowiness));
                float relief = dot(diffuseColor.rgb, vec3(0.3, 0.6, 0.1));`)
            .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
                // The light and dark of the photograph also shape the surface.
                vec3 sx = dFdx(-vViewPosition), sy = dFdy(-vViewPosition);
                vec3 r1 = cross(sy, normal), r2 = cross(normal, sx);
                float det = dot(sx, r1) * faceDirection;
                vec3 slope = sign(det) * (dFdx(relief) * r1 + dFdy(relief) * r2) * 1.6;
                normal = normalize(abs(det) * normal - clamp(slope, -abs(det) * 1.2, abs(det) * 1.2));`);
    };
    return material;
}

// The exported terrain is flat-shaded (every triangle has its own corners). Weld the corners
// and recompute normals so slopes shade as one surface.
// Rock props ride up and down with the ground they stand on (once: the model is cached).
function reshape(mesh, crags) {
    if (mesh.geometry.userData.carved) return;
    carve(mesh, crags);
    mesh.geometry.userData.carved = true;
}

function smoothTerrain(mesh, crags) {
    if (mesh.geometry.userData.smoothed) return;
    const geometry = mesh.geometry;
    for (const name of Object.keys(geometry.attributes)) if (name !== 'position') geometry.deleteAttribute(name);
    const welded = mergeVertices(geometry, 0.01);
    welded.computeVertexNormals();
    // The export winds the landscape inconsistently (it was drawn two-sided): some triangles
    // face down. It is a height field, so turn every triangle to face the sky, or the
    // single-sided material would leave holes where they are culled.
    const position = welded.attributes.position;
    const index = welded.index.array;
    for (let i = 0; i < index.length; i += 3) {
        const a = index[i], b = index[i + 1], c = index[i + 2];
        const ux = position.getX(b) - position.getX(a), uz = position.getZ(b) - position.getZ(a);
        const vx = position.getX(c) - position.getX(a), vz = position.getZ(c) - position.getZ(a);
        if (uz * vx - ux * vz < 0) { index[i + 1] = c; index[i + 2] = b; }
    }
    welded.index.needsUpdate = true;
    welded.computeVertexNormals();
    welded.userData.smoothed = true;
    mesh.geometry = welded;
    carve(mesh, crags, { underRoad: true });
}

// A ring of hills around an open circuit of the city kind (see cityLook).
export async function raiseHills(scene, meta, anisotropy) {
    const heights = { kestrel_tt: 330, serpent_pass: 480, meridian_gp: 150 };
    const images = await Promise.all(['meadow_diff', 'rock_diff', 'snow_diff'].map(loadImage));
    const maps = images.map((image) => tiled(image, { color: true, anisotropy }));
    const material = terrainMaterial({ meadow: maps[0], rock: maps[1], snow: maps[2], snowline: 10000, tint: [0.82, 0.95, 0.72] });
    const xs = meta.route.map((point) => point[0]), zs = meta.route.map((point) => point[2]);
    const span = Math.hypot(Math.max(...xs) - Math.min(...xs), Math.max(...zs) - Math.min(...zs)) / 2;
    const ring = raiseMountains(scene, meta, material, { height: heights[meta.id] ?? 260, inner: span + 60, outer: span + 1150 });
    return { dispose() { ring.dispose(); material.dispose(); for (const map of maps) map.dispose(); } };
}

export async function createScenicLook({ renderer, scene, camera, trackScene, meta, quality, condition, sun, hemisphere, fill }) {
    const theme = SCENIC_THEMES[meta.theme];
    const anisotropy = Math.min(8, renderer.capabilities.getMaxAnisotropy());
    const wait = (promise) => loadProgress.track(promise);
    const scatter = SCATTER[meta.theme] || {};
    const propNames = Object.keys(scatter);
    const propModels = await Promise.all(propNames.map((name) => wait(loadModel(`prop_${name}`)).catch(() => null)));
    const [environment, backdrop, meadowImage, rockImage, snowImage, asphalt, ...treeModels] = await Promise.all([
        wait(loadSky(condition.sky)), wait(loadBackdrop(condition.sky)),
        wait(loadImage('meadow_diff')), wait(loadImage('rock_diff')), wait(loadImage('snow_diff')),
        wait(surface('asphalt', anisotropy, { color: 0xa6a6a6, repeat: 3 })),
        ...TREE_SPECIES.flatMap((name) => [wait(loadModel(name)), wait(loadModel(`${name}_far`))])
    ]);

    const lowest = Math.min(...meta.route.map((point) => point[1]));
    const terrainMaps = [meadowImage, rockImage, snowImage].map((image) => tiled(image, { color: true, anisotropy }));
    const terrain = terrainMaterial({ meadow: terrainMaps[0], rock: terrainMaps[1], snow: terrainMaps[2], snowline: lowest + theme.snowAbove, tint: theme.terrainTint });
    const rail = new THREE.MeshStandardMaterial({ color: 0xb9bdc1, metalness: 0.85, roughness: 0.42 });
    const post = new THREE.MeshStandardMaterial({ color: 0x6f7377, metalness: 0.7, roughness: 0.55 });
    const paint = new THREE.MeshStandardMaterial({ color: 0xe6e4da, roughness: 0.6 });
    const lava = new THREE.MeshStandardMaterial({ color: 0x220600, roughness: 0.6, emissive: 0xff4a0c, emissiveIntensity: 3.2 });
    const ice = new THREE.MeshStandardMaterial({ color: 0xbfe4f2, roughness: 0.12, metalness: 0.15, transparent: true, opacity: 0.86, envMapIntensity: 1.4 });
    wetRoad(asphalt, condition.wet);
    const owned = [terrain, rail, post, paint, asphalt, lava, ice];

    const country = COUNTRY[meta.theme] || {};
    const crags = makeCrags(meta, country.crags);
    trackScene.traverse((object) => {
        if (!object.isMesh) return;
        const name = object.material?.name || '';
        if (HIDDEN.test(name)) { object.visible = false; return; }
        let material = null;
        if (TERRAIN.test(name)) { smoothTerrain(object, crags); material = terrain; object.castShadow = false; }
        else if (ROCKY.test(name)) { reshape(object, crags); material = terrain; }
        else if (GROUNDED.test(name)) reshape(object, crags);
        // Molten rock glows; glacier ice is glassy and pale.
        if (/_Scenery_Lava$/.test(name)) material = lava;
        else if (/_Ice_Ridge$/.test(name)) material = ice;
        else if (/_Track_Asphalt$/.test(name)) { material = asphalt; object.castShadow = false; }
        else if (/_Barrier_Guardrail$/.test(name)) material = rail;
        else if (/_Barrier_Support$/.test(name)) material = post;
        else if (/_Road_EdgeLine$/.test(name)) material = paint;
        if (!material) return;
        material.name = name;       // the physics still finds the road by material name
        object.material = material;
    });

    // Beyond the exported landscape: lane lines on the road, broken rock on the verges and
    // a ring of mountains on the horizon, all in the same rock, meadow and snow.
    const dressing = [
        paintLanes(scene, trackScene, meta),
        scatterRocks(scene, trackScene, meta, terrain, country.rocks),
        raiseMountains(scene, meta, terrain, country.mountains),
        fillSea(scene, trackScene)
    ];

    const atmosphere = applyAtmosphere({ renderer, scene, sun, hemisphere, fill, environment, backdrop, condition, mist: theme.mist, fog: theme.fog, skyWidth: quality.skyWidth });

    const palette = theme.foliage.map(([r, g, b]) => new THREE.Color(r, g, b));
    const species = TREE_SPECIES.map((_, index) => ({ near: treeParts(treeModels[index * 2]), far: treeParts(treeModels[index * 2 + 1]) }));
    // Trees were placed on the exported ground: lift each with the relief under it.
    const planted = (meta.trees || []).map((tree) => ({ ...tree, position: [tree.position[0], tree.position[1] + crags(tree.position[0], tree.position[2]), tree.position[2]] }));
    const props = scatterProps(scene, trackScene, meta, propNames.map((name, i) => propModels[i] && ({
        ...PROPS[name], count: Math.round(scatter[name] * (quality.particles ?? 1)), parts: treeParts(propModels[i])
    })).filter(Boolean), { shadows: quality.shadows > 0 });
    const trees = plantTrees(scene, planted, species, {
        shadows: quality.shadows > 0,
        detailed: quality.particles >= 0.8,
        recolour: Boolean(theme.recolour),
        horizon: 700,
        tint: (tree, index) => palette[Math.abs(index * 13 + Math.floor(tree.position[2])) % palette.length]
    });

    let film = quality.film !== false
        ? createFilm({ renderer, scene, camera, quality, condition, bloom: [0.22, 0.6, 1.0] }) : null;

    return {
        get film() { return film; },
        // Draws the scene straight to the screen from now on.
        dropFilm() { film?.dispose(); film = null; },
        envMap: atmosphere.envMap,
        sunOffset: atmosphere.sunOffset,
        update() { trees.update(camera); props.update(camera); for (const item of dressing) item.update?.(performance.now() / 1000 % 3600); },
        render() { if (film) film.render(); else renderer.render(scene, camera); },
        resize(width, height) { film?.resize(width, height); },
        setPixelRatio(ratio) { film?.setPixelRatio(ratio); },
        dispose() {
            film?.dispose();
            trees.dispose();
            props.dispose();
            for (const item of dressing) item.dispose();
            atmosphere.dispose();
            for (const map of terrainMaps) map.dispose();
            for (const material of owned) {
                for (const key of ['map', 'normalMap', 'roughnessMap']) material[key]?.dispose();
                material.dispose();
            }
        }
    };
}
