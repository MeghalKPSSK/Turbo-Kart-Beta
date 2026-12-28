import { radioLines } from '../data/story.js';
import { voice } from './voice.js';

// The voice in the player's helmet. It watches the race and speaks when something worth
// saying happens, never over itself and never twice in quick succession.
const COOLDOWN = { start: 0, final: 0, takedown: 14, wreck: 12, lead: 22, lost: 20, air: 45, nitro: 60, drift: 50, last: 45, pursuit: 26, busted: 0, escaped: 0, win: 0, lose: 0 };
const URGENT = new Set(['start', 'final', 'win', 'lose', 'busted', 'escaped']);

export class RaceRadio {
    constructor(who) {
        this.lines = { ...radioLines(who), ...radioLines('police') };
        this.last = {};
        this.turn = {};
        this.quiet = 0;          // seconds until the channel is free again
        this.time = 0;
        this.line = null;
        this.rank = null;
        this.rankTime = 0;
        this.full = false;
        voice.preload(Object.values(this.lines).flat().filter((line) => /-(start|final|lead)-/.test(line.id)).map((line) => line.id));
    }

    say(kind) {
        const options = this.lines[kind];
        if (!options?.length) return false;
        if (this.quiet > 0 && !URGENT.has(kind)) return false;
        if (this.last[kind] !== undefined && this.time - this.last[kind] < COOLDOWN[kind]) return false;
        this.turn[kind] = ((this.turn[kind] ?? Math.floor(Math.random() * options.length)) + 1) % options.length;
        const line = options[this.turn[kind]];
        this.last[kind] = this.time;
        this.quiet = line.seconds + 2.6;
        this.line = line;
        voice.say(line).then(() => { if (this.line === line) this.line = null; });
        return true;
    }

    // state: { elapsed, rank, total, lap, laps, airTime, nitro, drifting, solo, pursuit }
    update(dt, state) {
        this.time += dt;
        this.quiet = Math.max(0, this.quiet - dt);
        if (state.elapsed > 1.4 && this.last.start === undefined) { this.say('start'); this.rank = state.rank; return; }
        if (state.laps > 1 && state.lap === state.laps && this.last.final === undefined) this.say('final');
        if (state.pursuit && state.elapsed > 8) this.say('pursuit');
        if (!state.solo && state.elapsed > 9) {
            // A change of place counts once it has held for a moment.
            if (state.rank !== this.rank) {
                this.rankTime += dt;
                if (this.rankTime > 1.6) {
                    if (state.rank === 1) this.say('lead');
                    else if (this.rank !== null && state.rank > this.rank && this.rank <= 4) this.say('lost');
                    this.rank = state.rank;
                    this.rankTime = 0;
                }
            } else this.rankTime = 0;
            if (state.rank === state.total && state.total > 3 && state.elapsed > 20) this.say('last');
        }
        if (state.airTime > 0.9) this.say('air');
        if (state.nitro > 0.98 && !this.full && state.elapsed > 12) this.say('nitro');
        this.full = state.nitro > 0.9;
        this.sliding = state.drifting ? (this.sliding || 0) + dt : 0;
        if (this.sliding > 2.4) this.say('drift');
    }

    dispose() { voice.stop(); this.line = null; }
}
