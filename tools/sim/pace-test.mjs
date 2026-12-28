// Nobody disappears up the road: a slow player and a quick one each race a whole field, and the
// leader's advantage is measured all the way.
//   node tools/sim/pace-test.mjs
import { updateDraft } from '../../src/game/systems/racecraft.js';
import { loadWorld, spawn, FIXED_DT } from './harness.mjs';
import { ProgressTracker } from '../../src/game/physics/progress.js';
import { AIDriver } from '../../src/game/ai/driver.js';
import { CollisionSystem } from '../../src/game/systems/collisions.js';
import { gridSlot, recoverVehicle, needsRecovery, placeOnRoad } from '../../src/game/systems/raceRules.js';
import { CUPS, cupRace } from '../../src/game/data/career.js';

const LIMIT = 340;        // metres: the leash is 260, plus what a rival still rolls while easing off
let failures = 0;

async function race(cupId, round, playerPace) {
    const cup = CUPS.find((item) => item.id === cupId);
    const rules = cupRace(cup, round);
    const world = await loadWorld(cup.tracks[round], { hazards: false });
    const { track, physics } = world;
    const racers = [];
    for (let slot = 0, ai = 0; slot < 9; slot += 1) {
        const isPlayer = slot === 6;
        const rival = isPlayer ? null : rules.rivals[ai++];
        const vehicle = spawn(world, isPlayer ? (cup.league === 'CAR' ? 'car_apex_gp' : 'bike_nightjar') : rival.vehicleId, { id: `r${slot}`, power: isPlayer ? 1 : rules.power * (rival.power || 1) });
        const at = gridSlot(track, slot);
        vehicle.place(at.x, at.y + 0.35, at.z, at.forward, 0);
        const tracker = new ProgressTracker(track, vehicle);
        racers.push({ vehicle, tracker, isPlayer, driver: new AIDriver({ track, vehicle, tracker, personality: isPlayer ? { aggression: 0.2, skill: 0.9 } : rival.profile, pace: isPlayer ? playerPace : rules.pace, seed: slot + 3 }) });
    }
    for (let i = 0; i < 90; i += 1) physics.step();
    for (const racer of racers) racer.tracker.reset();
    const player = racers[6];
    const collisions = new CollisionSystem(physics);
    let worst = 0, lapOne = 0, time = 0;
    for (let step = 0; time < 100 && player.tracker.total < track.length * 2; step += 1) {
        if (step % 2 === 0) {
            for (const racer of racers) racer.tracker.update(FIXED_DT * 2);
            updateDraft(racers, track.length, FIXED_DT * 2);
            for (const racer of racers) {
                racer.driver.update(FIXED_DT * 2, { started: true, elapsed: time, racers, me: racer, player });
                if (racer.isPlayer) racer.vehicle.input.nitro = false;
                if (racer.driver.needsRespawn) { racer.driver.needsRespawn = false; placeOnRoad(track, racer.vehicle, racer.tracker.s + 6, 0, 18); racer.tracker.relocate(); }
            }
        }
        physics.step();
        if (step % 4 === 0) collisions.update(FIXED_DT * 4);
        time += FIXED_DT;
        for (const racer of racers) if (needsRecovery(racer.vehicle)) { recoverVehicle(track, racer.tracker, racer.vehicle); racer.tracker.relocate(); }
        const lead = Math.max(...racers.map((racer) => racer.tracker.total)) - player.tracker.total;
        worst = Math.max(worst, lead);
        if (player.tracker.total < track.length) lapOne = Math.max(lapOne, lead);
    }
    const ok = worst <= LIMIT;
    if (!ok) failures += 1;
    const last = racers.filter((racer) => racer.tracker.total > player.tracker.total).length + 1;
    console.log(`  ${ok ? 'ok  ' : 'FAIL'} ${cup.name} round ${round + 1}, player at ${Math.round(playerPace * 100)}% pace: leader never more than ${Math.round(worst)} m ahead (lap one ${Math.round(lapOne)} m), player ${last}. after ${Math.round(time)} s`);
}

console.log('rival pace');
await race('city-lights', 0, 0.5);
await race('city-lights', 0, 0.75);
await race('city-lights', 0, 1);
await race('crown', 0, 0.6);
await race('harbour', 0, 0.6);
if (failures) { console.log(`\n${failures} pace check(s) failed`); process.exit(1); }
console.log('\nall pace checks passed');
