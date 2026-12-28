// Racecraft rewards: the slipstream, near misses and the perfect start. Pure logic, so the
// headless simulations use the same rules.

const NEAR = 3;              // closer than this and you are on the bumper, not in the tow
const FAR = 38;
const WIDTH = 2.1;           // how far off the leader's line still counts
const TOW_SPEED = 20;        // m/s below which there is no hole in the air worth sitting in

// Builds each racer's tow, 0..1, on `vehicle.draft`. It takes about a second to build behind
// another machine and lingers for a moment after pulling out, which is what makes the pass.
export function updateDraft(racers, trackLength, dt) {
    for (const racer of racers) {
        const { vehicle, tracker } = racer;
        let best = 0;
        if (vehicle.mode === 'ok' && !vehicle.airborne && vehicle.speed > TOW_SPEED && !racer.eliminated) {
            for (const other of racers) {
                if (other === racer || other.eliminated || other.vehicle.mode !== 'ok' || other.vehicle.speed < TOW_SPEED) continue;
                let ahead = (other.tracker.total - tracker.total) % trackLength;
                if (ahead < -trackLength / 2) ahead += trackLength;
                if (ahead > trackLength / 2) ahead -= trackLength;
                if (ahead < NEAR || ahead > FAR) continue;
                const off = Math.abs(other.tracker.lane - tracker.lane);
                if (off > WIDTH) continue;
                best = Math.max(best, (1 - (ahead - NEAR) / (FAR - NEAR)) ** 0.6 * (1 - (off / WIDTH) ** 3));
            }
        }
        const now = vehicle.draft || 0;
        vehicle.draft = best > now ? Math.min(best, now + dt * 0.95) : Math.max(best, now - dt * 0.55);
    }
}

// Watches the player go past traffic and stalled vehicles. Returns the ones just missed.
export class NearMisses {
    constructor() { this.last = new Map(); this.touched = -9; this.time = 0; }

    // A contact with anything: no credit for the next moment.
    contact() { this.touched = this.time; }

    update(dt, player, obstacles, trackLength) {
        this.time += dt;
        const { vehicle, tracker } = player;
        const missed = [];
        if (vehicle.mode !== 'ok') { this.last.clear(); return missed; }
        for (const item of obstacles) {
            if (item.mode === 'knocked') { this.last.delete(item.id); continue; }
            let ahead = (item.s - tracker.s) % trackLength;
            if (ahead < -trackLength / 2) ahead += trackLength;
            if (ahead > trackLength / 2) ahead -= trackLength;
            const before = this.last.get(item.id);
            this.last.set(item.id, ahead);
            if (before === undefined || before <= 0 || ahead > 0 || before > 30) continue;
            const gap = Math.abs(item.lane - tracker.lane) - item.half[0] - (vehicle.spec.isBike ? 0.4 : 0.95);
            const closing = vehicle.speed - (item.speed || 0);
            if (gap < 1.15 && closing > 12 && !vehicle.airborne && this.time - this.touched > 0.7) missed.push({ item, gap: Math.max(0, gap), closing });
        }
        return missed;
    }
}

export const PERFECT_START = 0.42;      // seconds after the lights in which a tap of nitro counts
