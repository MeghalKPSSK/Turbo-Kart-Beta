// How hard each career race is: a steady bot in the league's starter machine, with the
// upgrades a player has by that chapter, races the event's real field a few times.
//   node tools/sim/difficulty.mjs [runs] [skill]
import { updateDraft } from '../../src/game/systems/racecraft.js';
import { loadWorld, spawn, FIXED_DT } from './harness.mjs';
import { ProgressTracker } from '../../src/game/physics/progress.js';
import { AIDriver } from '../../src/game/ai/driver.js';
import { CollisionSystem } from '../../src/game/systems/collisions.js';
import { gridSlot, recoverVehicle, needsRecovery, placeOnRoad } from '../../src/game/systems/raceRules.js';
import { ALL_EVENTS, eventRace } from '../../src/game/data/career.js';

const runs = Number(process.argv[2] || 2);
const skill = Number(process.argv[3] || 1.0);
for (const event of ALL_EVENTS.filter((item) => ['race', 'duel'].includes(item.type))) {
    const race = eventRace(event);
    const places = [];
    const notes = [];
    for (let run = 0; run < runs; run += 1) {
        const world = await loadWorld(event.trackId);
        const { track, physics } = world;
        const total = race.rivals.length + 1;
        const slotOfPlayer = Math.min(6, total - 1);
        const level = Math.min(5, event.level * 1.4 | 0);
        const upgrades = { speed: level, accel: level, handling: level, nitro: level, armor: level };
        const racers = [];
        for (let slot = 0, ai = 0; slot < total; slot += 1) {
            const isPlayer = slot === slotOfPlayer;
            const rival = isPlayer ? null : race.rivals[ai++];
            const vehicle = spawn(world, isPlayer ? (event.vehicleType === 'CAR' ? 'car_apex_gp' : 'bike_nightjar') : rival.vehicleId, { s: 20, lane: 0, id: isPlayer ? 'player' : `r${slot}`, power: isPlayer ? 1 : race.power * (rival.power || 1), upgrades: isPlayer ? upgrades : {} });
            const at = gridSlot(track, slot);
            vehicle.place(at.x, at.y + 0.35, at.z, at.forward, 0);
            const tracker = new ProgressTracker(track, vehicle);
            racers.push({ vehicle, tracker, isPlayer, done: null, wrecks: 0, driver: new AIDriver({ track, vehicle, tracker, personality: isPlayer ? { aggression: 0.35, skill } : rival.profile, pace: isPlayer ? 1 : race.pace, seed: slot + 3 + run * 31 }) });
        }
        for (let i = 0; i < 90; i += 1) physics.step();
        for (const racer of racers) racer.tracker.reset();
        const player = racers[slotOfPlayer];
        const collisions = new CollisionSystem(physics);
        let time = 0;
        for (let step = 0; time < 300 && player.done === null; step += 1) {
            if (step % 2 === 0) {
                for (const racer of racers) racer.tracker.update(FIXED_DT * 2);
                updateDraft(racers, track.length, FIXED_DT * 2);
                for (const racer of racers) {
                    racer.driver.update(FIXED_DT * 2, { started: true, elapsed: time, racers, me: racer, player });
                    if (racer.driver.needsRespawn) { racer.driver.needsRespawn = false; placeOnRoad(track, racer.vehicle, racer.tracker.s + 6, 0, 18); racer.tracker.relocate(); }
                }
            }
            physics.step();
            if (step % 4 === 0) collisions.update(FIXED_DT * 4);
            time += FIXED_DT;
            for (const racer of racers) {
                if (needsRecovery(racer.vehicle)) { racer.wrecks += 1; recoverVehicle(track, racer.tracker, racer.vehicle); racer.tracker.relocate(); }
                if (racer.done === null && racer.tracker.total >= race.laps * track.length) racer.done = time;
            }
        }
        const ahead = racers.filter((racer) => racer !== player && racer.done !== null && racer.done < (player.done ?? Infinity)).length;
        places.push(ahead + 1);
        notes.push(`${(player.done ?? 0).toFixed(0)}s${player.wrecks ? `/${player.wrecks}w` : ''}`);
    }
    console.log(`${event.id.padEnd(8)} ${event.type.padEnd(5)} ${event.trackId.padEnd(18)} finishes ${places.join(', ')} of ${race.rivals.length + 1}   ${notes.join(' ')}`);
}
