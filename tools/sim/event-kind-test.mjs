// Who is allowed on the road. Every race definition must say what kind of event it is, and only
// the ones that say `street` may have traffic. The same is checked in a real browser, on running
// races, by tools/test/traffic-test.mjs.
import { readFileSync } from 'node:fs';
import { ALL_EVENTS, CAREER_TIERS, CLOSED, CUPS, STREET, STREET_ROUTES, cupRace, eventRace, hasTraffic, quickRace } from '../../src/game/data/career.js';
import { ROAD_TRACKS } from '../../src/game/data/roadRacing.js';

let failures = 0;
const check = (name, ok, detail = '') => {
    if (!ok) failures += 1;
    console.log(`  ${ok ? 'ok  ' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
};
const valid = (item) => item.eventKind === CLOSED || item.eventKind === STREET;

console.log('event kinds');
check('every campaign event says what kind it is', CAREER_TIERS.every((tier) => tier.events.every(valid)));
check('every cup says what kind it is', CUPS.every(valid));
check('the race that is built says the same as its definition', ALL_EVENTS.every((item) => eventRace(item).eventKind === item.eventKind));

const rounds = CUPS.flatMap((cup) => cup.tracks.map((_, round) => cupRace(cup, round)));
check('every tournament round is closed, without traffic', rounds.every((race) => race.eventKind === CLOSED && !hasTraffic(race)), `${rounds.length} rounds`);
check('every tournament round has eight rivals', rounds.every((race) => race.rivals.length === 8));

const mustBeClosed = ['race', 'elimination', 'duel', 'drift', 'timeTrial', 'takedown'];
const shut = ALL_EVENTS.filter((item) => mustBeClosed.includes(item.type));
check('circuit, elimination, boss, drift, time trial and takedown events have no traffic', shut.every((item) => !hasTraffic(eventRace(item))), `${shut.length} events`);
const open = ALL_EVENTS.filter((item) => hasTraffic(eventRace(item)));
check('only events labelled as street races or pursuits have traffic', open.length > 0 && open.every((item) => ['street', 'pursuit'].includes(item.type)), open.map((item) => item.id).join(' '));
check('those are all on routes marked as open roads', open.every((item) => STREET_ROUTES.some((track) => track.id === item.trackId)));

check('a quick race is closed unless street is chosen', !hasTraffic(quickRace({ vehicleType: 'CAR' })) && hasTraffic(quickRace({ vehicleType: 'CAR', eventKind: STREET })));
check('street circuits and Grand Prix circuits are never offered as street races',
    ROAD_TRACKS.filter((track) => /STREET CIRCUIT|GRAND PRIX|CIRCUIT/.test(track.biome)).every((track) => !track.streetRoute), STREET_ROUTES.map((track) => track.id).join(' '));
check('a race without a kind has no traffic', !hasTraffic({}) && !hasTraffic(null) && !hasTraffic({ type: 'street' }));

const engine = readFileSync(new URL('../../src/game/systems/RoadRaceGame.js', import.meta.url), 'utf8');
check('the engine builds traffic in one place, behind the event kind', (engine.match(/new TrafficSystem\(/g) || []).length === 1 && /if \(this\.openRoad\) this\.traffic = new TrafficSystem\(/.test(engine));

if (failures) { console.log(`\n${failures} event kind check(s) failed`); process.exit(1); }
console.log('\nall event kind checks passed');
