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
| Accelerate | W or Up | Right trigger | By itself (or a GAS pedal) |
| Brake, then reverse | S or Down | Left trigger | BRAKE |
| Steer | A / D or Left / Right | Left stick or d-pad | Arrows, a sliding thumb, or tilt |
| Nitro | Shift or Ctrl | A | NITRO |
| Handbrake drift (while steering) | Space | X or right bumper | DRIFT |
| Reset to the track | R | Y | RESET |
| Pause | Esc | Start | Pause button |

Keys can be rebound under **Settings**, which also holds the volume, the graphics quality and
the touch options: how to steer, accelerating by itself, and vibration.

Clean driving and clean drifts refill nitro; blue track canisters add 35% and a
takedown adds 30%. Three more ways to go faster (`src/game/systems/racecraft.js`):

- **Slipstream:** close behind a rival there is less air to push. It builds over a second, adds
  pace and a trickle of nitro, and lasts a moment after you pull out to pass. Rivals get it too.
- **Near miss (street races):** skim past traffic at speed for nitro and points, more for each one in a row.
- **Perfect start:** tap nitro within 0.4 seconds of the lights going out.

## On a phone

Open the site and turn the phone sideways. On Android the race fills the screen; on an iPhone,
use Share > Add to Home Screen for the same. Phones start on their own quality level, "Phone":
shadows and full colour without the costliest effects. The menus work either way up.

## Modes

**Cars race cars and bikes race bikes.** Every career event, cup, boss duel and police pursuit
is a single class. The one exception is Quick Race, where the player can choose a mixed grid.

- **Car campaign, "Redline Inheritance":** Dell Okafor built one last car. Take it through the
  Night Shift, the Breakers, the Iron Circuit and the Crown Syndicate to win his workshop back.
- **Bike campaign, "The Kestrel":** somebody moved a flag five years ago and ended Wren
  Calloway's career. Beat four crews, find out who, and reopen the road.
- Each campaign has four chapters of six events, with up to three stars each. Stars open the
  next chapter **of that campaign**. The last event of a chapter is a duel with the crew boss.
- **Event types:** circuit race, time trial, elimination, drift score, takedown hunt and boss
  duel on closed circuits; street race and police pursuit on open roads.
- **Tournaments:** three car cups and three bike cups.
- **Quick Race:** any of the twenty circuits, any owned vehicle, any weather, own class or mixed.
  Four routes can also be run as a street race.
- **Story journal:** every scene watched so far, to read or hear again.

**Closed circuits and open roads.** Every race definition carries `eventKind`, either
`closed-circuit` or `street` (`src/game/data/career.js`). It is never worked out from the track
or the mode, and anything without it counts as closed.

- *Closed circuit:* all tournament rounds, all circuit, elimination, boss, drift, takedown and
  time trial events, and Quick Race unless street is chosen. Barriers, stands and laps, and only
  the racers on the road: the traffic system is never created.
- *Street:* an ordinary road with a kerb or a rail, distance to go instead of laps, and civilian
  cars, vans, buses and patrol cars driving on it, some of them stalled. A hard hit knocks one
  out of its lane.

Rivals ease off as they pull clear of the player and never lead by more than about 300 metres
(`src/game/ai/driver.js`, checked by `tools/sim/pace-test.mjs`). Resetting to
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
- `tools/voice/acting.py` gives every line a mood (excited, angry, hurt, teasing, ...).
- `tools/voice/record.py` performs it into `public/voice/`, all run locally: Kokoro (Apache 2.0)
  gives each character a voice, [Pocket TTS](https://github.com/kyutai-labs/pocket-tts) by Kyutai
  (CC BY 4.0) acts most lines, and Whisper checks that every word can be understood. It also writes `src/game/data/script.json`, which is all the game reads. Only
  changed lines are recorded again.
- `tools/voice/score.py` composes the three punk rock tracks. Races have no music.
- `public/intro/` holds the Lunara Studios and Phoenix Dragon Games intro, made by
  `tools/unity/intro/punk.py` on the `most-wanted` branch.
- Scenes play in the race scene itself: `src/game/systems/director.js` holds the shots and the
  actors. Space or a click moves on a line; Esc skips.

## The picture

`src/game/data/conditions.js` lists the times of day and weather. `src/game/effects/film.js` is
the post pipeline: ambient occlusion with [n8ao](https://github.com/N8python/n8ao), wet-road
reflections, bloom, filmic tone curve and grade, edge smoothing, then a sharpened upscale to
every pixel of the screen. The scene itself is drawn at a size that follows the machine's speed
(`QUALITY_LEVELS` in `src/state/settings.js`), so the picture stays crisp when that size drops.
`trackside.js` lays out grandstands, boards, fencing, kerbs and rubber on any circuit;
`probes.js` gives vehicles reflections of the street around them.

```sh
python3 tools/assets/build_skies.py             # sunset, night and storm skies from the day photo
blender -b --python tools/blender/build_circuit_kit.py
python3 tools/blender/build_racer_figure.py     # people; needs: pip install bpy scikit-image
python3 tools/blender/build_race_cars.py        # race cars, sedan, hatchback, van; same needs
```

## Tests

```sh
npm test
```

Runs the headless checks in `tools/sim/`: career rules and scoring, that no grid ever mixes
classes, that every spoken line is recorded, asset
dimensions, vehicle dynamics, flip recovery, every ramp jump, and a crash fuzz test. `npm run lint`
checks the source.

```sh
npm run build && npm run test:picture
```

Plays the built game in Chrome as an upright phone and takes screenshots: the race in clear
weather, storm and night rain, and the garage before and after a repaint. It fails if any of them
is black or empty. It then breaks the browser on purpose (film buffers that draw nothing, the 3D
taken away in mid-race, no 3D at all) and checks that the game recovers or says why it cannot.
GitHub runs it after every push (`.github/workflows/picture-test.yml`).

While a race runs, the game checks its own picture the same way (`src/game/graphics/support.js`):
if it is black, the film effects go first, then the race restarts on the lightest graphics.

## Blender vehicle assets

- **Race cars:** the Apex GT, Vector RS, Emberline V8 and Northstar S are sculpted by
  `tools/blender/build_race_cars.py`, which reads the wheels from the existing model and writes
  the body, plus two sheets per car in `public/textures/cars/` that say what is paint, glass,
  trim or lamp. `src/game/effects/carPaint.js` draws the finish from them. The sedan, hatchback
  and van in traffic come from the same script; the truck and bus from `build_street_cars.py`.
- **Bikes:** the Nightjar Streetfighter, Vector Trackbike, Driftwood Scrambler and Solstice
  Endurance come from `tools/blender/build_street_bikes.py`. Run `strip_old_riders.py` after it:
  the rider is no longer part of the bike.
- **People:** `build_racer_figure.py` makes one figure on a skeleton, in a detailed version for
  scenes and a light one for races. `src/game/effects/racerPaint.js` gives everyone their own
  leathers and helmet; `src/game/systems/bikeRider.js` seats them on a bike, throws them off it
  and runs them back.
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
