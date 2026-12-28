// The career: two leagues, cars and bikes, each with four chapters of six events. A chapter is
// run by a rival crew whose boss is its last event. Plus the tournaments (cups). Everything here is plain data and pure functions,
// so the scoring rules can be tested without a browser.

import { ROAD_TRACKS, ROAD_VEHICLES } from './roadRacing.js';

export const TRACK_LENGTHS = {
    canyon_springs: 1033, coral_bay: 730, downtown_circuit: 1117, ember_crater: 1149, frost_harbor: 911,
    harbour_docks: 1156, highway_ring: 2176, hillside_suburbs: 1256, industrial_zone: 1303, jungle_falls: 692,
    park_boulevard: 1262, rivet_factory: 971, rovers_rift: 1106, sunset_shores: 740,
    crosstown_sprint: 3047, riverside_sprint: 2369,
    meridian_gp: 2497, harbour_gp: 2023, kestrel_tt: 3225, serpent_pass: 2871
};

// How each kind of rival drives. `hunter` rivals go looking for the player, `block` rivals
// cover the player's line when ahead, `nitroBias` rivals burn boost far more often.
export const DRIVING_STYLES = {
    clean: { label: 'CLEAN RACER', aggression: 0.45, skill: 1.02 },
    rammer: { label: 'RAMMER', aggression: 1.0, skill: 0.98, hunter: 0.5 },
    blocker: { label: 'BLOCKER', aggression: 0.8, skill: 1.0, block: true },
    gambler: { label: 'NITRO GAMBLER', aggression: 0.6, skill: 0.99, nitroBias: 2.4 },
    ace: { label: 'ACE', aggression: 0.75, skill: 1.05, nitroBias: 1.4 },
    police: { label: 'PURSUIT UNIT', aggression: 1.0, skill: 1.03, hunter: 1 }
};

// The regular field: riders and drivers who turn up at every event. Bosses are listed with
// their crews below. The same people race in both leagues, each on that league's machines.
export const ROSTER = [
    { name: 'Idris Cole', paint: 0x262e39, style: 'rammer' },
    { name: 'Talon Grey', paint: 0xc9d9e2, style: 'clean' },
    { name: 'Sera Quill', paint: 0x3eb6a2, style: 'gambler' },
    { name: 'Odile Marsh', paint: 0xb3d629, style: 'blocker' },
    { name: 'Bo Tanner', paint: 0xd83087, style: 'rammer' },
    { name: 'Lena Park', paint: 0xe8e7dc, style: 'clean' },
    { name: 'Jax Morrow', paint: 0x7a4fd6, style: 'gambler' },
    { name: 'Petra Lund', paint: 0xe1a333, style: 'blocker' }
];

export const EVENT_TYPES = {
    street: { label: 'STREET RACE', rule: 'An open road with traffic on it. One run, no laps. Podium scores, first place earns three stars.' },
    race: { label: 'CIRCUIT RACE', rule: 'Finish on the podium. First place earns three stars.' },
    timeTrial: { label: 'TIME TRIAL', rule: 'An empty road and the clock. Beat the target times.' },
    elimination: { label: 'ELIMINATION', rule: 'Every 20 seconds the racer in last place is out. Be the last one running.' },
    drift: { label: 'DRIFT SCORE', rule: 'Hold long, fast drifts to score. Position does not matter.' },
    takedown: { label: 'TAKEDOWN HUNT', rule: 'Ram rivals hard enough to wreck them before the clock runs out.' },
    duel: { label: 'BOSS DUEL', rule: 'One on one against the crew boss. Win to take their machine.' },
    pursuit: { label: 'POLICE PURSUIT', rule: 'An open road with traffic on it. Finish the run with pursuit units on your tail. Three wrecks and you are busted.' }
};

// Cars and bikes are two separate leagues, each with its own campaign, story and crews. An
// event belongs to one league and its whole grid is built from that league's machines (see
// `rival` and gridIsPure). Only Quick Race can mix them, and only when the player asks for it.
export const LEAGUES = {
    CAR: { id: 'CAR', name: 'FOUR WHEELS', title: 'REDLINE INHERITANCE', noun: 'car', plural: 'cars', mentor: 'dell', colour: '#ff6a3c',
        blurb: 'Dell Okafor built one last car. Take it through four crews and win his workshop back from the Crown Syndicate.' },
    BIKE: { id: 'BIKE', name: 'TWO WHEELS', title: 'THE KESTREL', noun: 'bike', plural: 'bikes', mentor: 'wren', colour: '#4fb3ff',
        blurb: 'Five years ago somebody moved a flag and ended Wren Calloway\'s career. Win the League and reopen the road.' }
};

// What kind of road an event is raced on. Every race definition says so itself (`eventKind`): it
// is never worked out from the track, the city or the game mode.
//   closed-circuit  barriers, stands, laps. Only the racers are on the road.
//   street          an open road: one run, no barriers, other people driving on it.
export const CLOSED = 'closed-circuit';
export const STREET = 'street';

// The one question the race engine asks. Anything that does not say `street` is closed.
export const hasTraffic = (race) => race?.eventKind === STREET;

const define = (eventKind) => (id, type, trackId, name, brief, condition, extra = {}) => ({
    id, type, trackId, name, brief, condition, eventKind, vehicleType: id.startsWith('car') ? 'CAR' : 'BIKE', ...extra
});
const closed = define(CLOSED);
const street = define(STREET);

export const CAREER_TIERS = [
    // ------------------------------------------------------------------------- four wheels
    {
        id: 'car1', league: 'CAR', name: 'AFTER DARK', requires: 0,
        crew: { name: 'NIGHT SHIFT', colour: '#b04fd0', boss: { name: 'Juniper Flux', who: 'juniper', paint: 0x9a42b4, style: 'gambler', vehicleId: 'car_vector_gp' } },
        story: 'The Night Shift race downtown after dark and bet everything on boost. Juniper Flux never lifts.',
        events: [
            closed('car1-1', 'race', 'downtown_circuit', 'Cold Start', 'Your first start. Five rivals through the blocks at night.', 'night', { field: 5, ease: 0.92 }),
            closed('car1-2', 'timeTrial', 'park_boulevard', 'Boulevard Clock', 'No traffic, no excuses. Learn the fast line through the park.', 'day'),
            closed('car1-3', 'drift', 'industrial_zone', 'Wet Work', 'Square corners and standing water. Hold the handbrake and make them count.', 'nightRain', { targets: [500, 1200, 2100] }),
            closed('car1-4', 'race', 'harbour_docks', 'Quayside Run', 'The long straight past the warehouses with the sun in your eyes.', 'sunset'),
            closed('car1-5', 'elimination', 'downtown_circuit', 'Block Party Knockout', 'Nine start in the rain. One finishes.', 'nightRain'),
            closed('car1-6', 'duel', 'harbour_gp', 'Juniper Flux', 'One on one at the Saltgate Night GP. She will boost first.', 'night')
        ]
    },
    {
        id: 'car2', league: 'CAR', name: 'THE BREAKERS', requires: 8,
        crew: { name: 'THE BREAKERS', colour: '#e5484d', boss: { name: 'Rex Dannet', who: 'rex', paint: 0xd83030, style: 'rammer', vehicleId: 'car_apex_gp', prize: 9000 } },
        story: 'The Breakers are paid by the wreck, and somebody has put a price on your car. Rex Dannet does not overtake. He subtracts.',
        events: [
            closed('car2-1', 'takedown', 'rivet_factory', 'Foundry Fight', 'They want you gone. Return the favour.', 'night', { targets: [2, 4, 6], timeLimit: 120 }),
            closed('car2-2', 'race', 'canyon_springs', 'Copper Basin', 'Long sweepers through the canyon at sundown.', 'sunset'),
            closed('car2-3', 'race', 'hillside_suburbs', 'Larkhill Scramble', 'Eight corners over the hills with a field that leans on you.', 'day'),
            closed('car2-4', 'elimination', 'industrial_zone', 'Hammer and Nail', 'A knockout between the factories.', 'night'),
            street('car2-5', 'pursuit', 'crosstown_sprint', 'Heat Across Town', 'Three pursuit units start right behind you. Get across the city before they stop you.', 'nightRain'),
            closed('car2-6', 'duel', 'rivet_factory', 'Rex Dannet', 'He will try to wreck you inside a lap. Stay ahead or stay clear.', 'rain')
        ]
    },
    {
        id: 'car3', league: 'CAR', name: 'THE RING ROAD', requires: 20,
        crew: { name: 'IRON CIRCUIT', colour: '#3d7bf0', boss: { name: 'Ivy Strake', who: 'ivy', paint: 0xd54567, style: 'blocker', vehicleId: 'car_emberline_gp' } },
        story: 'The Iron Circuit hold the ring road, and the city has noticed. Ivy Strake has never been passed twice.',
        events: [
            street('car3-1', 'street', 'highway_ring', 'Orbital Opener', 'The ring road, flat out through the evening traffic.', 'sunset'),
            closed('car3-2', 'drift', 'ember_crater', 'Ashfall Slide', 'Fast volcanic sweepers. Hold the slide all the way through.', 'sunset', { targets: [1100, 2300, 3500] }),
            closed('car3-3', 'timeTrial', 'hillside_suburbs', 'Hillside Clock', 'Carry speed over the crests. Brake late, not never.', 'day'),
            street('car3-4', 'pursuit', 'highway_ring', 'Ring Road Heat', 'Pursuit units at top speed. Keep moving.', 'night'),
            street('car3-5', 'street', 'crosstown_sprint', 'Crosstown in the Wet', 'Three kilometres across the open city, in the rain, with everybody driving home.', 'rain'),
            closed('car3-6', 'duel', 'highway_ring', 'Ivy Strake', 'She will cover every move on the ring road.', 'night')
        ]
    },
    {
        id: 'car4', league: 'CAR', name: 'THE CROWN', requires: 34,
        crew: { name: 'CROWN SYNDICATE', colour: '#f2c27b', boss: { name: 'Niko Voss', who: 'niko', paint: 0x286ce1, style: 'ace', vehicleId: 'car_northstar_gp' } },
        story: 'The Crown Syndicate have held the title for five seasons. This time nobody can switch your engine off.',
        events: [
            closed('car4-1', 'race', 'harbour_gp', 'Under the Lights', 'Ten tight corners between the towers against the Syndicate.', 'nightRain'),
            closed('car4-2', 'takedown', 'rovers_rift', 'Syndicate Purge', 'Clear the mountain.', 'day', { targets: [3, 5, 7], timeLimit: 130 }),
            closed('car4-3', 'elimination', 'canyon_springs', 'Final Knockout', 'Eight of the best. No second chances.', 'sunset'),
            closed('car4-4', 'race', 'ember_crater', 'Ashfall Ring', 'The fastest field in the league on the hardest circuit.', 'sunset'),
            closed('car4-5', 'timeTrial', 'meridian_gp', 'His Lap Record', 'Alone at Meridian International. Learn the place.', 'day'),
            closed('car4-6', 'duel', 'meridian_gp', 'Niko Voss', 'Beat the champion in front of a full house.', 'day')
        ]
    },
    // -------------------------------------------------------------------------- two wheels
    {
        id: 'bike1', league: 'BIKE', name: 'SALT AND STEEL', requires: 0,
        crew: { name: 'DOCKSIDE DRIFTERS', colour: '#6fb6c9', boss: { name: 'Mara Vale', who: 'mara', paint: 0xf1bd42, style: 'clean', vehicleId: 'bike_driftwood' } },
        story: 'The Dockside Drifters ride clean and run the harbour. Mara Vale decides who gets a start.',
        events: [
            closed('bike1-1', 'race', 'harbour_docks', 'Quayside Opener', 'Your first start. Bring it home in the top three.', 'sunset'),
            closed('bike1-2', 'timeTrial', 'coral_bay', 'Breakwater Clock', 'Just you and the sea wall.', 'day'),
            closed('bike1-3', 'race', 'sunset_shores', 'Coast Road Run', 'Hit the ramp square and keep your speed.', 'sunset'),
            closed('bike1-4', 'drift', 'downtown_circuit', 'Downtown Slide', 'Six square corners. Hold the handbrake and steer.', 'day', { targets: [450, 1100, 2000] }),
            closed('bike1-5', 'elimination', 'coral_bay', 'Breakwater Knockout', 'Last place goes home every 20 seconds.', 'sunset'),
            closed('bike1-6', 'duel', 'park_boulevard', 'Mara Vale', 'Beat the boss of the docks one on one.', 'day')
        ]
    },
    {
        id: 'bike2', league: 'BIKE', name: 'WILDLINE COUNTRY', requires: 8,
        crew: { name: 'WILDLINES', colour: '#e56c25', boss: { name: 'Brass Calder', who: 'brass', paint: 0xe56c25, style: 'rammer', vehicleId: 'bike_vector' } },
        story: 'The Wildlines lean on each other for fun. Brass Calder saw something once, and has never said what.',
        events: [
            closed('bike2-1', 'race', 'hillside_suburbs', 'Larkhill Elbows', 'Eight corners over the hills with a field that leans on you.', 'day'),
            closed('bike2-2', 'takedown', 'canyon_springs', 'Canyon Manners', 'Hit first and hit hard.', 'sunset', { targets: [2, 4, 6], timeLimit: 120 }),
            closed('bike2-3', 'race', 'jungle_falls', 'Verdant Falls', 'A rainforest loop, in the rain.', 'rain'),
            closed('bike2-4', 'timeTrial', 'rovers_rift', 'Switchback Clock', 'Blind crests and two ramps above the valley.', 'day'),
            closed('bike2-5', 'elimination', 'riverside_sprint', 'Riverside Knockout', 'Long fast bends, and somebody goes every 20 seconds.', 'day'),
            closed('bike2-6', 'duel', 'serpent_pass', 'Brass Calder', 'One on one on his own mountain.', 'sunset')
        ]
    },
    {
        id: 'bike3', league: 'BIKE', name: 'COLD ROAD', requires: 20,
        crew: { name: 'FROSTLINE', colour: '#9fd8f0', boss: { name: 'Sable Frost', who: 'sable', paint: 0xe8e7dc, style: 'blocker', vehicleId: 'bike_solstice' } },
        story: 'Frostline race the road, not each other. Sable Frost films every ride she has ever made.',
        events: [
            closed('bike3-1', 'race', 'frost_harbor', 'Glacier Road', 'A fast frozen loop where grip fades in the shade.', 'day'),
            closed('bike3-2', 'drift', 'ember_crater', 'Black Rock Slide', 'Big sweepers on volcanic grit.', 'sunset', { targets: [900, 2000, 3100] }),
            street('bike3-3', 'pursuit', 'crosstown_sprint', 'Crosstown Heat', 'Three police bikes, eleven corners, one way across the city.', 'night'),
            street('bike3-4', 'street', 'serpent_pass', 'Full Grid on the Pass', 'The open pass road with eight others, and cars coming down it.', 'day'),
            closed('bike3-5', 'elimination', 'frost_harbor', 'Knockout on Ice', 'Let the brave ones go first.', 'sunset'),
            closed('bike3-6', 'duel', 'frost_harbor', 'Sable Frost', 'She never makes a mistake. Be better.', 'rain')
        ]
    },
    {
        id: 'bike4', league: 'BIKE', name: 'THE NINTH CORNER', requires: 34,
        crew: { name: 'THE SUMMIT', colour: '#f2c27b', boss: { name: 'Kade Rook', who: 'kade', paint: 0x20262e, style: 'ace', vehicleId: 'bike_vector', prize: 25000 } },
        story: 'Kade Rook holds the record on a road nobody is allowed to ride. You are about to open it again.',
        events: [
            street('bike4-1', 'street', 'riverside_sprint', 'River Run', 'One long run down the river road against the Summit crew. Mind the traffic.', 'sunset', { laps: 2 }),
            closed('bike4-2', 'takedown', 'rovers_rift', 'Off the Mountain', 'They want you gone. Return the feeling.', 'day', { targets: [3, 5, 7], timeLimit: 130 }),
            street('bike4-3', 'pursuit', 'highway_ring', 'Midnight Ring', 'Rain, police, and two kilometres flat out.', 'nightRain'),
            closed('bike4-4', 'race', 'ember_crater', 'Ashfall Ring', 'Win here and you name the final.', 'sunset'),
            closed('bike4-5', 'timeTrial', 'kestrel_tt', 'The Kestrel, Alone', 'Fifteen corners. They have let you in for one morning.', 'day'),
            closed('bike4-6', 'duel', 'kestrel_tt', 'Kade Rook', 'The Kestrel TT, open again after five years.', 'sunset')
        ]
    }
];

export const leagueTiers = (league) => CAREER_TIERS.filter((tier) => tier.league === league);

// Events of the first career (one mixed league) that live on in the new ones, so an existing
// save keeps those stars (see state/profile.js).
export const LEGACY_EVENTS = {
    'street-1': 'bike1-1', 'street-3': 'bike1-3', 'street-4': 'bike1-4', 'street-5': 'bike1-5', 'street-6': 'bike1-6', 'street-2': 'bike1-2',
    'club-1': 'car1-1', 'club-4': 'car2-2', 'club-5': 'car1-5', 'club-6': 'car1-6', 'pro-1': 'bike2-1', 'pro-4': 'bike2-4', 'pro-6': 'bike2-6', 'pro-3': 'bike2-2',
    'pro-5': 'car3-3', 'elite-1': 'car3-1', 'elite-4': 'bike3-2', 'elite-6': 'car3-6', 'elite-5': 'car2-1', 'legend-1': 'car3-4', 'legend-2': 'car4-4', 'legend-3': 'car4-2', 'legend-5': 'car4-3', 'legend-6': 'car4-6'
};
export const LEGACY_BOSSES = { street: 'bike1', club: 'car1', pro: 'bike2', elite: 'car3', legend: 'car4' };

export const CUP_POINTS = [10, 8, 6, 5, 4, 3, 2, 1, 0];

// Three cups in each league.
export const CUPS = [
    { id: 'city-lights', league: 'CAR', eventKind: CLOSED, name: 'CITY LIGHTS CUP', card: 'downtown_circuit', tier: 'car1', prize: 6000, tracks: ['downtown_circuit', 'industrial_zone', 'harbour_docks'], conditions: ['night', 'nightRain', 'sunset'], blurb: 'Three rounds across the city districts after dark.' },
    { id: 'sprint', league: 'CAR', eventKind: CLOSED, name: 'SPRINT SERIES', tier: 'car2', prize: 11000, tracks: ['riverside_sprint', 'highway_ring', 'crosstown_sprint'], conditions: ['day', 'sunset', 'rain'], blurb: 'Three long, fast rounds: two city sprints and the ring road between them.' },
    { id: 'crown', league: 'CAR', eventKind: CLOSED, name: 'CROWN SERIES', tier: 'car4', prize: 25000, tracks: ['harbour_gp', 'ember_crater', 'rivet_factory', 'hillside_suburbs', 'meridian_gp'], conditions: ['night', 'sunset', 'rain', 'day', 'day'], blurb: 'Five rounds against the best drivers in the league.' },
    { id: 'harbour', league: 'BIKE', eventKind: CLOSED, name: 'HARBOUR CUP', card: 'harbour_docks', tier: 'bike1', prize: 6000, tracks: ['harbour_docks', 'coral_bay', 'park_boulevard'], conditions: ['sunset', 'day', 'day'], blurb: 'Three quick rounds by the water. A first trophy for a new name.' },
    { id: 'highland', league: 'BIKE', eventKind: CLOSED, name: 'HIGHLAND CUP', tier: 'bike2', prize: 12000, tracks: ['rovers_rift', 'canyon_springs', 'jungle_falls', 'frost_harbor'], conditions: ['day', 'sunset', 'rain', 'day'], blurb: 'Out of town, over the crests and off the ramps.' },
    { id: 'kestrel', league: 'BIKE', eventKind: CLOSED, name: 'KESTREL TROPHY', tier: 'bike4', prize: 25000, tracks: ['sunset_shores', 'ember_crater', 'serpent_pass', 'riverside_sprint', 'kestrel_tt'], conditions: ['sunset', 'sunset', 'day', 'day', 'day'], blurb: 'Five road courses, ending on the greatest of them.' }
];

// Vehicle prices. Starters are free; a boss vehicle is also handed over for winning the duel.
export const STARTER_VEHICLES = ['bike_nightjar', 'car_apex_gp'];
export const VEHICLE_PRICES = {
    bike_nightjar: 0, car_apex_gp: 0, bike_solstice: 4500, bike_driftwood: 6000,
    car_vector_gp: 9000, bike_vector: 12000, car_emberline_gp: 16000, car_northstar_gp: 22000
};

// Upgrade prices in credits, per level.
export const UPGRADE_PRICES = [500, 1000, 1800, 2800, 4000];

// ----------------------------------------------------------------------------- lookups

export const ALL_EVENTS = CAREER_TIERS.flatMap((tier, tierIndex) => tier.events.map((item, index) => ({ ...item, tierIndex, level: tierIndex % 4, index })));
export const findEvent = (id) => ALL_EVENTS.find((item) => item.id === id) || null;
export const trackById = (id) => ROAD_TRACKS.find((item) => item.id === id) || ROAD_TRACKS[0];

export const totalStars = (stars = {}) => Object.values(stars).reduce((sum, value) => sum + (value || 0), 0);
export const tierById = (id) => CAREER_TIERS.find((tier) => tier.id === id) || null;
// Each league counts its own stars: racing cars never opens a bike chapter.
export const leagueStars = (league, stars = {}) => ALL_EVENTS.reduce((sum, item) => sum + (item.vehicleType === league ? stars[item.id] || 0 : 0), 0);
export const tierStars = (tierIndex, stars = {}) => CAREER_TIERS[tierIndex].events.reduce((sum, item) => sum + (stars[item.id] || 0), 0);
// Everything opens one at a time. An event needs a star on the one before it; a chapter needs the
// last event of the chapter before it and its number of stars; a cup needs a podium in the cup
// before it. Whatever a save has already earned stays open.
const earlierTier = (tierIndex) => CAREER_TIERS.slice(0, tierIndex).filter((tier) => tier.league === CAREER_TIERS[tierIndex].league).pop();
export function tierLock(tierIndex, stars = {}) {
    const tier = CAREER_TIERS[tierIndex];
    const before = earlierTier(tierIndex);
    if (!before || tierStars(tierIndex, stars) > 0) return null;
    if (!stars[before.events[before.events.length - 1].id]) return `FINISH ${before.name}`;
    const missing = tier.requires - leagueStars(tier.league, stars);
    return missing > 0 ? `${missing} MORE ★` : null;
}
export const tierUnlocked = (tierIndex, stars) => !tierLock(tierIndex, stars);
export function eventUnlocked(item, stars = {}) {
    const tierIndex = CAREER_TIERS.findIndex((tier) => tier.events.some((entry) => entry.id === item.id));
    const { events } = CAREER_TIERS[tierIndex];
    const index = events.findIndex((entry) => entry.id === item.id);
    return tierUnlocked(tierIndex, stars) && (index === 0 || Boolean(stars[item.id]) || Boolean(stars[events[index - 1].id]));
}
export function cupLock(cup, stars = {}, finished = {}) {
    if (finished[cup.id]) return null;
    const before = CUPS.slice(0, CUPS.indexOf(cup)).filter((entry) => entry.league === cup.league).pop();
    if (before && !(finished[before.id] <= 3)) return `TOP 3 IN ${before.name}`;
    const tierIndex = CAREER_TIERS.findIndex((tier) => tier.id === cup.tier);
    return tierUnlocked(tierIndex, stars) ? null : `REACH ${CAREER_TIERS[tierIndex].name}`;
}

// Driver level from experience points: each level needs a little more than the last.
export function driverLevel(xp = 0) {
    const step = 600;
    const level = Math.floor(Math.sqrt(Math.max(0, xp) / step)) + 1;
    const floor = step * (level - 1) ** 2;
    const next = step * level ** 2;
    return { level, progress: (xp - floor) / (next - floor), next };
}

// ----------------------------------------------------------------------------- race setup

// How quick and how rough a field is, by league and chapter (0-3), tuned with
// tools/sim/difficulty.mjs. An all-car pack leans on you much harder than bikes do, so it
// starts slower and politer.
const fieldFor = (league, level) => (league === 'CAR'
    ? { pace: 0.85 + 0.062 * level, power: 0.885 + 0.078 * level, temper: 0.45 + 0.17 * level }
    : { pace: 0.92 + 0.056 * level, power: 0.96 + 0.066 * level, temper: 0.7 + 0.1 * level });
const calm = (entry, temper) => ({ ...entry, profile: { ...entry.profile, aggression: entry.profile.aggression * temper, hunter: entry.profile.hunter * Math.max(0, temper * 1.6 - 0.6) } });

const rival = (entry, tweak = {}, vehicleType = null, index = 0) => {
    const style = DRIVING_STYLES[entry.style];
    const classVehicles = vehicleType ? ROAD_VEHICLES.filter((vehicle) => vehicle.type === vehicleType) : null;
    const signature = ROAD_VEHICLES.find((vehicle) => vehicle.id === entry.vehicleId);
    const vehicleId = classVehicles
        ? (signature?.type === vehicleType ? signature.id : classVehicles[index % classVehicles.length].id)
        : entry.vehicleId;
    return {
        name: entry.name, who: entry.who || null, paint: entry.paint, vehicleId, crew: entry.crew || 'FREE AGENTS', police: Boolean(entry.police),
        power: tweak.power || 1,
        profile: { aggression: style.aggression, skill: style.skill + (tweak.skill || 0), hunter: style.hunter || 0, block: Boolean(style.block), nitroBias: style.nitroBias || 1 }
    };
};

const POLICE_UNITS = ['UNIT 7', 'UNIT 12', 'UNIT 31'].map((name, index) => ({
    name, paint: 0x16233f, style: 'police', police: true, crew: 'MERIDIAN PD', vehicleId: ['car_apex_gp', 'car_vector_gp', 'car_emberline_gp'][index]
}));

// A mid-field rival's flying lap on each track, in seconds (measured with tools/sim/race-sim.mjs).
export const TRACK_PAR = {
    canyon_springs: 24.2, coral_bay: 23.8, downtown_circuit: 29.4, ember_crater: 31.2, frost_harbor: 24.2,
    harbour_docks: 26.5, highway_ring: 35.7, hillside_suburbs: 31.5, industrial_zone: 34.1, jungle_falls: 28.9,
    park_boulevard: 25.4, rivet_factory: 30.2, rovers_rift: 35.4, sunset_shores: 20.4,
    crosstown_sprint: 63.1, riverside_sprint: 46.0, meridian_gp: 53.0, harbour_gp: 53.0, kestrel_tt: 64.0, serpent_pass: 64.5
};

// Target times for a time trial, as [one star, two stars, three stars] in seconds. Par is a
// mid-field rival's pace from a standing start; three stars means matching it, and the
// margins tighten by 3% a tier.
export function trialTargets(item) {
    const par = TRACK_PAR[item.trackId] * eventLaps(item) + 5;
    const tighten = item.level * 0.035;
    return [1.32, 1.16, 1.06].map((margin) => Math.round(par * (margin - tighten)));
}

export function eventLaps(item) {
    const track = trackById(item.trackId);
    if (item.laps) return item.laps;
    if (item.type === 'timeTrial' || item.type === 'duel') return Math.min(2, track.laps);
    return track.laps;
}

// Everything the race engine needs to run a career event.
export function eventRace(item) {
    const tier = CAREER_TIERS[item.tierIndex];
    const boss = { ...tier.crew.boss, crew: tier.crew.name };
    const vehicleType = item.vehicleType;
    const { pace: quick, power: strong, temper } = fieldFor(vehicleType, item.level);
    const pace = quick * (item.ease || 1), power = strong * (item.ease || 1);
    const field = ROSTER.map((entry, index) => calm(rival(entry, {}, vehicleType, index), temper));
    const bossRival = rival(boss, vehicleType === 'CAR' ? { skill: 0.035, power: 1.05 + 0.015 * item.level } : { skill: 0.05, power: 1.09 + 0.012 * item.level }, vehicleType, 0);
    const base = { type: item.type, eventKind: item.eventKind, vehicleType, condition: item.condition, level: item.level, laps: eventLaps(item), pace, power, targets: item.targets };
    switch (item.type) {
        case 'timeTrial':
            return { ...base, rivals: [], targets: trialTargets(item) };
        case 'duel':
            return { ...base, rivals: [bossRival], bossName: boss.name };
        case 'drift':
            return { ...base, rivals: field.slice(0, 3) };
        case 'takedown':
            return { ...base, laps: 99, timeLimit: item.timeLimit || 120, rivals: field };
        case 'elimination':
            return { ...base, laps: 99, interval: 20, rivals: [rival(boss, { skill: 0.01 }, vehicleType), ...field.slice(1)] };
        case 'pursuit':
            return { ...base, rivals: POLICE_UNITS.map((unit, index) => rival(unit, { power: 1.1 }, vehicleType, index)), playerSlot: 0 };
        default:
            return { ...base, rivals: [calm(rival(boss, { skill: 0.01 }, vehicleType), temper), ...field.slice(1, item.field || field.length)] };
    }
}

// A cup round is a plain race at its chapter's level, in the cup's own league.
export function cupRace(cup, round = 0) {
    const level = CAREER_TIERS.findIndex((tier) => tier.id === cup.tier) % 4;
    return { type: 'race', eventKind: cup.eventKind, vehicleType: cup.league, condition: cup.conditions?.[round], level, pace: fieldFor(cup.league, level).pace, power: fieldFor(cup.league, level).power,
        rivals: ROSTER.map((entry, index) => calm(rival(entry, {}, cup.league, index), fieldFor(cup.league, level).temper)) };
}

// Quick Race: a grid of the player's own class, or a mixed one if the player chose that. The
// player also chooses the kind of event; without a choice it is a closed circuit.
export function quickRace({ vehicleType, mixed = false, condition = null, eventKind = CLOSED }) {
    const machines = (index) => (mixed ? (index % 2 ? 'BIKE' : 'CAR') : vehicleType);
    const open = eventKind === STREET;
    return { type: open ? 'street' : 'race', eventKind: open ? STREET : CLOSED, vehicleType: mixed ? null : vehicleType, mixed, condition,
        rivals: ROSTER.map((entry, index) => rival(entry, {}, machines(index), index >> (mixed ? 1 : 0))) };
}

// The routes that can also be run as an open road (marked in roadRacing.js).
export const STREET_ROUTES = ROAD_TRACKS.filter((track) => track.streetRoute);

// True when every machine on the grid is the class the race is for. Mixed grids are only ever
// legal where the race says so.
export const gridIsPure = (race) => race.mixed === true || race.rivals.every((entry) => vehicleById(entry.vehicleId).type === race.vehicleType);

// ----------------------------------------------------------------------------- scoring

const byTargets = (value, targets) => (value >= targets[2] ? 3 : value >= targets[1] ? 2 : value >= targets[0] ? 1 : 0);

// Stars (0-3) and a one-line summary for a finished event. `result` is what the race engine
// reports: position, time, driftPoints, takedowns, wrecks, busted, gap.
export function scoreEvent(item, result) {
    const race = eventRace(item);
    switch (item.type) {
        case 'timeTrial': {
            const [one, two, three] = race.targets;
            const stars = result.timedOut ? 0 : result.time <= three ? 3 : result.time <= two ? 2 : result.time <= one ? 1 : 0;
            return { stars, summary: `Targets ${three}s · ${two}s · ${one}s` };
        }
        case 'drift':
            return { stars: byTargets(result.driftPoints || 0, race.targets), summary: `${Math.round(result.driftPoints || 0).toLocaleString()} drift points · targets ${race.targets.join(' / ')}` };
        case 'takedown':
            return { stars: byTargets(result.takedowns || 0, race.targets), summary: `${result.takedowns || 0} takedowns · targets ${race.targets.join(' / ')}` };
        case 'pursuit': {
            const stars = result.busted ? 0 : result.wrecks === 0 ? 3 : result.wrecks === 1 ? 2 : 1;
            return { stars, summary: result.busted ? 'Busted: wrecked three times' : `Escaped with ${result.wrecks} wreck${result.wrecks === 1 ? '' : 's'}` };
        }
        case 'duel': {
            const won = result.position === 1;
            const stars = won ? 3 : result.gap !== null && result.gap <= 3 ? 2 : 1;
            return { stars, summary: won ? `Beat ${race.bossName}` : `Lost to ${race.bossName}${result.gap !== null ? ` by ${result.gap.toFixed(1)}s` : ''}` };
        }
        case 'elimination': {
            const stars = result.position === 1 ? 3 : result.position <= 2 ? 2 : result.position <= 4 ? 1 : 0;
            return { stars, summary: result.position === 1 ? 'Last one running' : `Knocked out in position ${result.position}` };
        }
        default: {
            const stars = result.position === 1 ? 3 : result.position === 2 ? 2 : result.position === 3 ? 1 : 0;
            return { stars, summary: `Finished ${result.position} of ${result.totalRacers}` };
        }
    }
}

// Credits for newly earned stars: later tiers pay more.
export const starBonus = (item, newStars) => newStars * 450 * (item.level + 1);

export const vehicleById = (id) => ROAD_VEHICLES.find((item) => item.id === id) || ROAD_VEHICLES[0];
