// Flying-lap times of a mid-field rival, alone on the road, for each class of machine. These
// are the numbers behind TRACK_PAR in src/game/data/career.js.
//   node tools/sim/par-times.mjs [track ...]
import { loadWorld, spawn, FIXED_DT } from './harness.mjs';
import { ProgressTracker } from '../../src/game/physics/progress.js';
import { AIDriver } from '../../src/game/ai/driver.js';
import { gridSlot, needsRecovery, recoverVehicle } from '../../src/game/systems/raceRules.js';
import { ROAD_TRACKS } from '../../src/game/data/roadRacing.js';

const wanted = process.argv.slice(2);
for (const { id } of ROAD_TRACKS.filter((track) => !wanted.length || wanted.includes(track.id))) {
    const out = {};
    for (const vehicleId of ['car_apex_gp', 'bike_nightjar']) {
        const world = await loadWorld(id);
        const { track, physics } = world;
        const vehicle = spawn(world, vehicleId, { s: 20, lane: 0, id: 'solo' });
        const slot = gridSlot(track, 0);
        vehicle.place(slot.x, slot.y + 0.35, slot.z, slot.forward, 0);
        const tracker = new ProgressTracker(track, vehicle);
        tracker.reset();
        const driver = new AIDriver({ track, vehicle, tracker, personality: { aggression: 0.4, skill: 0.98 }, pace: 0.97, seed: 3 });
        const racer = { vehicle, tracker, id: 'solo' };
        const ctx = { started: true, elapsed: 0, racers: [racer], me: racer, player: racer };
        let time = 0, first = null, second = null, wrecks = 0;
        for (let step = 0; time < 400 && second === null; step += 1) {
            if (step % 2 === 0) { tracker.update(FIXED_DT * 2); ctx.elapsed = time; driver.update(FIXED_DT * 2, ctx); }
            physics.step();
            time += FIXED_DT;
            if (needsRecovery(vehicle)) { wrecks += 1; recoverVehicle(track, tracker, vehicle); tracker.relocate(); }
            if (first === null && tracker.total >= track.length) first = time;
            if (tracker.total >= track.length * 2) second = time;
        }
        out[vehicleId.split('_')[0]] = second === null ? `no lap (${(tracker.total / track.length).toFixed(2)})` : `${(second - first).toFixed(1)} (standing ${first.toFixed(1)}${wrecks ? `, ${wrecks} wrecks` : ''})`;
    }
    console.log(id.padEnd(18), 'car', out.car, ' bike', out.bike);
}
