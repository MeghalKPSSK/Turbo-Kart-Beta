# Turbo Road League

Turbo Road League is an original road-racing game for the browser, written in JavaScript
(React, three.js, Rapier physics) with every vehicle, circuit and character built in Blender.
You race eight rivals: steer, brake, drift, boost, jump the ramps, and ram rivals hard enough
for a takedown. There are two voiced story campaigns, one on four wheels and one on two.

## Run the game

From this folder:

```sh
npm install
npm run dev
```

Open the local address Vite prints.

## Controls

| Action | Keyboard | Gamepad | Touch |
| --- | --- | --- | --- |
| Accelerate | W or Up | Right trigger | GAS |
| Brake, then reverse | S or Down | Left trigger | BRAKE |
| Steer | A / D or Left / Right | Left stick or d-pad | Arrow buttons |
| Nitro | Space or Ctrl | A | NITRO |
| Handbrake drift (while steering) | Shift | X or right bumper | DRIFT |
| Reset to the track | R | Y | RESET |
| Pause | Esc | Start | Pause button |

Keys can be rebound under **Settings**, which also holds the volume, the graphics
quality (low, medium, high) and whether the touch buttons are shown.

Clean driving and clean drifts refill nitro; blue track canisters add 35% and a
takedown adds 30%. Engine and event sounds start after the first control input.

## Modes

**Cars race cars and bikes race bikes.** Every career event, cup, boss duel and police pursuit
is a single class. The one exception is Quick Race, where the player can choose a mixed grid.

- **Car campaign, "Redline Inheritance":** Dell Okafor built one last car. Take it through the
  Night Shift, the Breakers, the Iron Circuit and the Crown Syndicate to win his workshop back.
- **Bike campaign, "The Kestrel":** somebody moved a flag five years ago and ended Wren
  Calloway's career. Beat four crews, find out who, and reopen the road.
- Each campaign has four chapters of six events, with up to three stars each. Stars open the
  next chapter **of that campaign**. The last event of a chapter is a duel with the crew boss.
- **Event types:** circuit race, time trial, elimination, drift score, takedown hunt, boss
  duel and police pursuit.
- **Tournaments:** three car cups and three bike cups.
- **Quick Race:** any of the twenty circuits, any owned vehicle, any weather, own class or mixed.
- **Story journal:** every scene watched so far, to read or hear again.

The obstacles on every route are other vehicles: traffic driving in lane, slower
than the race, and stalled vehicles with their hazard lights on. A hard hit knocks
a traffic vehicle out of its lane. Time trials run on an empty road. Resetting to
the track (R) puts you back where you were with your laps intact; you only lose
the places of rivals who pass while you recover.

A wrecked bike breaks apart and a wrecked car is thrown over and burns; both
rejoin a moment later. Brake assist (on by default, under Settings) slows you
when you arrive far too fast for a corner.

Credits are the only currency. Races, new stars and cups pay them out; they buy
vehicles and per-vehicle upgrades (top speed, acceleration, handling, nitro,
armour) in the garage. Progress is saved in the browser.

The career data and scoring rules live in `src/game/data/career.js`, and the
save format in `src/state/profile.js`. A save from the older single career is converted on
load: vehicles, upgrades, credits, cups and matching stars carry over.

## Story, voices and music

- The script (every line, who says it and which shot it is in) is `tools/voice/script.py`.
- `tools/voice/record.py` records it with the Kokoro voice model (Apache 2.0, run locally) into
  `public/voice/` and writes `src/game/data/script.json`, which is all the game reads. Only
  changed lines are recorded again.
- `tools/voice/score.py` composes the three pieces of music. Races have no music.
- Scenes play in the race scene itself: `src/game/systems/director.js` holds the shots and the
  actors. Space or a click moves on a line; Esc skips.

## The picture

`src/game/data/conditions.js` lists the times of day and weather. `src/game/effects/film.js` is
the post pipeline (ambient occlusion with [n8ao](https://github.com/N8python/n8ao), wet-road
reflections, bloom, motion blur, depth of field, filmic tone curve and grade).
`trackside.js` lays out grandstands, boards, fencing, kerbs and rubber on any circuit;
`probes.js` gives vehicles reflections of the street around them. **Settings > Quality** has four
levels, and the game lowers its resolution by itself if the frame rate drops.

```sh
python3 tools/assets/build_skies.py             # sunset, night and storm skies from the day photo
blender -b --python tools/blender/build_circuit_kit.py
python3 tools/blender/build_racer_figure.py     # needs: pip install bpy scikit-image
```

## Tests

```sh
npm test
```

Runs the headless checks in `tools/sim/`: career rules and scoring, that no grid ever mixes
classes, that every spoken line is recorded, asset
dimensions, vehicle dynamics, flip recovery, every ramp jump, and a crash fuzz test. `npm run lint`
checks the source.

## Blender vehicle assets

- **Street cars:** four cars built by `tools/blender/build_street_cars.py`: the
  Apex GT (sports coupe), Vector RS (hot hatch), Emberline V8 (muscle car) and
  Northstar S (mid-engined supercar). Each is a smooth lofted body with cut
  wheel arches, a glazed cabin, alloy wheels with brake discs, and lamps.
  Add `-- --preview` to render a picture of each into `assets/previews/`.
- **Bikes:** four motorcycles with a rider, built by
  `tools/blender/build_street_bikes.py`: the Nightjar Streetfighter (naked),
  Vector Trackbike (full fairing, rider tucked), Driftwood Scrambler (high bars,
  high pipe, block-tread tyres) and Solstice Endurance (tall screen). Each has
  forks, a twin-spar frame, swingarm, engine, exhaust, disc brakes and lamps.
- **Traffic:** sedan, hatchback, van, truck and bus from the street-car generator.
- Exported models are in `public/models/blender/`.

Paint selection recolours the model; power, grip and armour upgrades change race
performance and durability.

## Blender race environments

The game has eight scenic routes, each exported as a Blender GLB with matching
centerline metadata. Routes include alpine switchbacks, a sandstone canyon, a
rainforest waterfall, coastal roads, a glacial circuit, a night industrial
course, island water, and a volcanic ridge. Terrain, scenery, race gates, and
jump ramps are authored in Blender; the browser loads these models for both
vehicle previews and races.

- Editable source: `assets/blender/turbo_road_tracks.blend`
- Course exports and metadata: `public/models/blender/*.glb` and
  `*.track.json`
- Generator: `tools/blender/build_road_tracks.py`

To rebuild either Blender asset set, open Blender's Python Console and run the
command shown at the top of the corresponding generator file, replacing
`/path/to` with this project's absolute path. Then restart or refresh Vite so
it serves the updated files.

## City routes and circuits

Meridian International, Saltgate Night GP, Kestrel TT and Serpent Pass come from the same
generator as the city streets (`CITY_ROUTES` in `build_city_tracks.py`).

The city street routes are built differently from the scenic circuits. Blender
exports geometry, UVs and named materials only
(`tools/blender/build_city_tracks.py`); the game adds photographic surface
textures, a real dusk sky, lit windows, street-lamp glow and instanced scanned
trees when the route loads (`src/game/effects/cityLook.js`).

The textures, sky and tree come from [Poly Haven](https://polyhaven.com) and are
CC0. To fetch and rebuild them:

```sh
python3 tools/assets/fetch_polyhaven.py
/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/blender/build_city_assets.py
/Applications/Blender.app/Contents/MacOS/Blender -b --python tools/blender/build_city_tracks.py
```

## Production build

```sh
npm run build
```

The production site is written to `docs/`.
