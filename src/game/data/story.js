// Which scenes, briefings and radio lines go with a race. The words are in script.json, which
// is written by tools/voice/record.py from tools/voice/script.py.
import SCRIPT from './script.json' with { type: 'json' };
import { CAREER_TIERS, LEAGUES } from './career.js';

export const CAST = SCRIPT.cast;
export const scene = (id) => SCRIPT.scenes[id] || [];
export const mentorOf = (league) => LEAGUES[league]?.mentor || 'dell';

// Scenes before a career event: the prologue and chapter opening the first time they are due,
// the face-off before every duel, and otherwise the crew chief's briefing over a look at the
// circuit. `seen` is the save's list of scenes already watched.
export function scenesBefore(event, seen = []) {
    const tier = CAREER_TIERS[event.tierIndex];
    const list = [];
    if (event.index === 0) {
        if (event.level === 0) list.push(`${tier.league.toLowerCase()}-prologue`);
        list.push(`${tier.id}-open`);
    }
    if (event.type === 'duel') list.push(`${tier.id}-boss`);
    const due = list.filter((id) => !seen.includes(id));
    const lines = due.flatMap(scene);
    const brief = SCRIPT.briefs[event.id];
    if (brief) {
        const shots = ['track', 'grid', 'player'];
        lines.push({ ...brief, shot: shots[(event.index + event.level) % shots.length] });
    }
    return { ids: due, lines };
}

// After a duel: the boss's answer, win or lose.
export const sceneAfter = (event, won) => (event?.type === 'duel' ? scene(`${CAREER_TIERS[event.tierIndex].id}-${won ? 'win' : 'loss'}`) : []);

export const radioLines = (who) => SCRIPT.radio[who] || {};

// Every scene of a league in order, for the story replay screen.
export function storyIndex(league) {
    const tiers = CAREER_TIERS.filter((tier) => tier.league === league);
    return [
        { id: `${league.toLowerCase()}-prologue`, title: 'PROLOGUE', tier: tiers[0] },
        ...tiers.flatMap((tier, index) => [
            { id: `${tier.id}-open`, title: `CHAPTER ${index + 1} · ${tier.name}`, tier },
            { id: `${tier.id}-boss`, title: `${tier.crew.boss.name.toUpperCase()} · THE FACE-OFF`, tier },
            { id: `${tier.id}-win`, title: `${tier.crew.boss.name.toUpperCase()} · AFTERMATH`, tier }
        ])
    ];
}
