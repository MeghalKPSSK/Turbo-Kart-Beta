// Checks the career rules without a browser: every event builds a valid race, the scoring
// awards the right stars, and results update the save (stars, credits, boss vehicles, cups).
import { existsSync, readFileSync } from 'node:fs';
import { ALL_EVENTS, CAREER_TIERS, CUPS, LEAGUES, TRACK_LENGTHS, TRACK_PAR, cupLock, cupRace, eventRace, eventUnlocked, gridIsPure, leagueTiers, quickRace, scoreEvent, tierUnlocked, totalStars, vehicleById } from '../../src/game/data/career.js';
import { ROAD_TRACKS, ROAD_VEHICLES } from '../../src/game/data/roadRacing.js';
import { CONDITIONS, TRACK_CONDITIONS } from '../../src/game/data/conditions.js';
import { scenesBefore, sceneAfter, storyIndex, scene } from '../../src/game/data/story.js';
import { applyRaceResult, buyUpgrade, buyVehicle, freshProfile, fromV3, startCup } from '../../src/state/profile.js';

let failures = 0;
const check = (name, ok, detail = '') => {
    if (!ok) failures += 1;
    console.log(`  ${ok ? 'ok  ' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
};
const base = { position: 1, totalRacers: 9, time: 60, credits: 500, score: 3000, takedowns: 0, driftPoints: 0, wrecks: 0, busted: false, timedOut: false, gap: 0, standings: [] };

console.log('events');
check('two leagues of four chapters, 48 events', ALL_EVENTS.length === 48 && Object.keys(LEAGUES).every((league) => leagueTiers(league).length === 4));
check('every event uses a known track', ALL_EVENTS.every((item) => ROAD_TRACKS.some((track) => track.id === item.trackId) && TRACK_LENGTHS[item.trackId]));
check('every tier ends in a boss duel', CAREER_TIERS.every((tier) => tier.events[5].type === 'duel'));
check('every boss vehicle exists', CAREER_TIERS.every((tier) => ROAD_VEHICLES.some((vehicle) => vehicle.id === tier.crew.boss.vehicleId)));
check('every cup uses known tracks', CUPS.every((cup) => cup.tracks.every((id) => TRACK_LENGTHS[id])));
for (const item of ALL_EVENTS) {
    const race = eventRace(item);
    const fine = race.laps > 0 && Array.isArray(race.rivals) && race.rivals.every((r) => r.name && Number.isFinite(r.profile.skill))
        && (!['timeTrial', 'drift', 'takedown'].includes(item.type) || (race.targets.length === 3 && race.targets.every(Number.isFinite)));
    if (!fine) check(`${item.id} builds a race`, false);
}
check('every event builds a race', true);
check('each chapter can be reached with the stars before it in its league', Object.keys(LEAGUES).every((league) => leagueTiers(league).every((tier, index) => tier.requires <= index * 18)));
check('every track has a length, a par and conditions', ROAD_TRACKS.every((track) => TRACK_LENGTHS[track.id] && TRACK_PAR[track.id] && CONDITIONS[TRACK_CONDITIONS[track.id]]));
check('every event and cup names real conditions', ALL_EVENTS.every((item) => CONDITIONS[item.condition]) && CUPS.every((cup) => cup.conditions.length === cup.tracks.length && cup.conditions.every((id) => CONDITIONS[id])));

console.log('bikes and cars stay apart');
check('every career grid is one class, police included', ALL_EVENTS.every((item) => gridIsPure(eventRace(item))));
check('every event is raced on its own league\'s machines', ALL_EVENTS.every((item) => item.vehicleType === CAREER_TIERS[item.tierIndex].league));
check('every boss rides their own league\'s class', CAREER_TIERS.every((tier) => vehicleById(tier.crew.boss.vehicleId).type === tier.league));
check('every cup round is one class', CUPS.every((cup) => cup.tracks.every((_, round) => cupRace(cup, round).vehicleType === cup.league && gridIsPure(cupRace(cup, round)))));
for (const vehicleType of ['CAR', 'BIKE']) {
    const own = quickRace({ vehicleType });
    const both = quickRace({ vehicleType, mixed: true });
    const types = new Set(both.rivals.map((entry) => vehicleById(entry.vehicleId).type));
    check(`quick race with a ${vehicleType.toLowerCase()}: own class unless mixed is chosen`, gridIsPure(own) && own.rivals.every((entry) => vehicleById(entry.vehicleId).type === vehicleType) && types.size === 2);
}

console.log('story');
const recorded = (line) => existsSync(new URL(`../../public/voice/${line.id}.mp3`, import.meta.url));
const spoken = ALL_EVENTS.flatMap((item) => [...scenesBefore(item).lines, ...sceneAfter(item, true), ...sceneAfter(item, false)]);
check('every event opens with something said', ALL_EVENTS.every((item) => scenesBefore(item).lines.length > 0));
check('every line is recorded', spoken.every(recorded), `${new Set(spoken.map((line) => line.id)).size} lines`);
const radio = JSON.parse(readFileSync(new URL('../../src/game/data/script.json', import.meta.url))).radio;
check('every radio call is recorded', Object.values(radio).flatMap((groups) => Object.values(groups).flat()).every(recorded));
check('a watched scene is not played twice', scenesBefore(ALL_EVENTS[0], ['car-prologue', 'car1-open']).lines.length === 1);
check('the journal lists real scenes', Object.keys(LEAGUES).every((league) => storyIndex(league).every((item) => scene(item.id).length > 0)));

console.log('scoring');
const find = (type) => ALL_EVENTS.find((item) => item.type === type);
check('race: 1st/2nd/3rd/4th', [1, 2, 3, 4].map((position) => scoreEvent(find('race'), { ...base, position }).stars).join() === '3,2,1,0');
const trial = find('timeTrial');
const targets = eventRace(trial).targets;
check('time trial thresholds', [targets[2] - 1, targets[1] - 1, targets[0] - 1, targets[0] + 5].map((time) => scoreEvent(trial, { ...base, time }).stars).join() === '3,2,1,0', targets.join('/'));
const drift = find('drift');
check('drift thresholds', [0, ...drift.targets].map((driftPoints) => scoreEvent(drift, { ...base, driftPoints }).stars).join() === '0,1,2,3');
const hunt = find('takedown');
check('takedown thresholds', [0, ...hunt.targets].map((takedowns) => scoreEvent(hunt, { ...base, takedowns }).stars).join() === '0,1,2,3');
const chase = find('pursuit');
check('pursuit: clean / one wreck / two / busted', [[0, false], [1, false], [2, false], [3, true]].map(([wrecks, busted]) => scoreEvent(chase, { ...base, wrecks, busted }).stars).join() === '3,2,1,0');
const duel = find('duel');
check('duel: win / close loss / loss', [{ position: 1, gap: 0 }, { position: 2, gap: 2 }, { position: 2, gap: 9 }].map((r) => scoreEvent(duel, { ...base, ...r }).stars).join() === '3,2,1');
check('elimination: 1st/2nd/4th/5th', [1, 2, 4, 5].map((position) => scoreEvent(find('elimination'), { ...base, position }).stars).join() === '3,2,1,0');

console.log('save');
let profile = freshProfile();
const first = ALL_EVENTS[0];
let outcome = applyRaceResult(profile, { ...base, position: 2 }, { mode: 'career', event: first });
check('two stars recorded and paid', outcome.profile.stars[first.id] === 2 && outcome.summary.starBonus === 900 && outcome.profile.credits === 2000 + 500 + 900);
outcome = applyRaceResult(outcome.profile, { ...base, position: 3 }, { mode: 'career', event: first });
check('a worse replay keeps the stars and pays no bonus', outcome.profile.stars[first.id] === 2 && outcome.summary.starBonus === 0);
profile = freshProfile();
const boss = CAREER_TIERS[0].events[5];
outcome = applyRaceResult(profile, base, { mode: 'career', event: ALL_EVENTS.find((item) => item.id === boss.id) });
check('beating the boss hands over their vehicle', outcome.profile.owned.includes(CAREER_TIERS[0].crew.boss.vehicleId) && outcome.summary.wonVehicle && outcome.profile.bosses.includes('car1'));
let stars = {};
for (const item of CAREER_TIERS[0].events) stars[item.id] = 2;
check('twelve car stars open the next car chapter, not the one after, and no bike chapter', tierUnlocked(1, stars) && !tierUnlocked(2, stars) && !tierUnlocked(5, stars) && totalStars(stars) === 12);
check('events open one at a time', CAREER_TIERS[0].events.map((item) => eventUnlocked(item, {})).join() === 'true,false,false,false,false,false' && eventUnlocked(CAREER_TIERS[0].events[1], { 'car1-1': 1 }) && !eventUnlocked(CAREER_TIERS[0].events[2], { 'car1-1': 3 }));
check('a chapter waits for the boss event before it', !tierUnlocked(1, { 'car1-1': 3, 'car1-2': 3, 'car1-3': 3, 'car1-4': 3, 'car1-5': 3 }) && !eventUnlocked(CAREER_TIERS[1].events[0], { 'car1-1': 3 }));
check('progress already in a save stays open', tierUnlocked(2, { 'car3-2': 1 }) && eventUnlocked(CAREER_TIERS[2].events[1], { 'car3-2': 1 }));
check('cups open one at a time', CUPS.map((cup) => !cupLock(cup, stars, {})).join() === 'true,false,false,true,false,false' && !cupLock(CUPS[1], stars, { 'city-lights': 3 }) && cupLock(CUPS[1], stars, { 'city-lights': 4 }) !== null);
const old = fromV3({ version: 3, credits: 100, xp: 50, owned: ['bike_nightjar', 'car_apex_gp', 'bike_vector'], garage: { bike_vector: { speed: 2 } }, stars: { 'street-1': 3, 'club-6': 2, 'club-2': 3 }, bosses: ['street', 'legend'], cups: { harbour: 1 }, activeCup: { id: 'crown', round: 1, points: {} } });
check('a version 3 save keeps its garage, stars, bosses and cups', old.stars['bike1-1'] === 3 && old.stars['car1-6'] === 2 && old.credits === 1600 && old.bosses.join() === 'bike1,car4' && old.owned.length === 3 && old.garage.bike_vector.speed === 2 && old.cups.harbour === 1 && old.activeCup === null);
profile = buyVehicle({ ...freshProfile(), credits: 5000 }, 'bike_solstice');
check('buying a vehicle costs credits', profile.owned.includes('bike_solstice') && profile.credits === 500);
check('cannot buy without the credits', buyVehicle(freshProfile(), 'car_northstar_gp').owned.length === 2);
profile = buyUpgrade(freshProfile(), 'bike_nightjar', 'speed');
check('buying an upgrade costs credits', profile.garage.bike_nightjar.speed === 1 && profile.credits === 1500);
check('cannot upgrade a vehicle you do not own', buyUpgrade(freshProfile(), 'car_northstar_gp', 'speed').credits === 2000);
profile = startCup(freshProfile(), 'harbour');
const standings = [{ name: 'YOU', isPlayer: true }, { name: 'Kade Rook' }, { name: 'Talon Grey' }];
for (let round = 0; round < 3; round += 1) {
    outcome = applyRaceResult(profile, { ...base, standings }, { mode: 'cup' });
    profile = outcome.profile;
}
check('winning every round wins the cup and the prize', outcome.summary.cup.finished && outcome.summary.cup.place === 1 && profile.cups.harbour === 1 && profile.activeCup === null && outcome.summary.cup.prize === 6000);

if (failures) {
    console.log(`\n${failures} career check(s) failed`);
    process.exit(1);
}
console.log('\nall career checks passed');
