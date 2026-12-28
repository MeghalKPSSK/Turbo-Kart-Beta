// Procedural Web Audio: an RPM-driven engine, nitro whoosh, wind, tyre squeal and one-shot
// effects. Nothing is loaded from disk, and audio only starts after the first tap or key press.
// On a phone the bigger hits are felt as well as heard.
import { audioContext } from './context.js';

export class GameAudio {
    // options: bike (higher, thinner engine note), city (street ambience under everything)
    constructor(volume = 1, { bike = false, city = false, haptics = false } = {}) {
        this.haptics = haptics;
        this.bike = bike;
        this.city = city;
        this.gear = 1;
        this.context = null;
        this.nodes = null;
        this.volume = volume;
        this.muted = false;
    }

    // Player volume setting, 0..1.
    setVolume(volume) {
        this.volume = Math.min(1, Math.max(0, Number(volume) || 0));
        this.applyGain();
    }

    // Makes room for a voice.
    duck(on) {
        this.ducked = Boolean(on);
        this.applyGain();
    }

    applyGain() {
        if (!this.nodes) return;
        this.nodes.master.gain.setTargetAtTime(this.muted ? 0 : 0.55 * this.volume * (this.ducked ? 0.45 : 1), this.context.currentTime, 0.08);
    }

    ensure() {
        if (this.context || typeof window === 'undefined') return;
        const ctx = audioContext();
        if (!ctx) return;
        try {
            const running = [];          // everything to stop when the race is over
            const master = ctx.createGain();
            master.gain.value = this.muted ? 0 : 0.55 * this.volume;
            const compressor = ctx.createDynamicsCompressor();
            master.connect(compressor);
            compressor.connect(ctx.destination);

            // White noise source shared by wind, nitro and squeal.
            const noiseBuffer = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate);
            const data = noiseBuffer.getChannelData(0);
            for (let i = 0; i < data.length; i += 1) data[i] = Math.random() * 2 - 1;
            const makeNoise = () => {
                const source = ctx.createBufferSource();
                source.buffer = noiseBuffer;
                source.loop = true;
                source.start();
                running.push(source);
                return source;
            };

            // Engine: two saws a fifth apart plus a triangle sub, through a lowpass.
            const engineGain = ctx.createGain(); engineGain.gain.value = 0;
            const engineFilter = ctx.createBiquadFilter(); engineFilter.type = 'lowpass'; engineFilter.frequency.value = 900; engineFilter.Q.value = 2.2;
            const saw1 = ctx.createOscillator(); saw1.type = 'sawtooth';
            const saw2 = ctx.createOscillator(); saw2.type = 'sawtooth'; saw2.detune.value = 9;
            const sub = ctx.createOscillator(); sub.type = 'triangle';
            const g1 = ctx.createGain(); g1.gain.value = 0.5;
            const g2 = ctx.createGain(); g2.gain.value = 0.32;
            const g3 = ctx.createGain(); g3.gain.value = 0.55;
            saw1.connect(g1); saw2.connect(g2); sub.connect(g3);
            g1.connect(engineFilter); g2.connect(engineFilter); g3.connect(engineFilter);
            engineFilter.connect(engineGain); engineGain.connect(master);
            saw1.start(); saw2.start(); sub.start();

            // Wind.
            const windGain = ctx.createGain(); windGain.gain.value = 0;
            const windFilter = ctx.createBiquadFilter(); windFilter.type = 'lowpass'; windFilter.frequency.value = 500;
            const wind = makeNoise();
            wind.connect(windFilter); windFilter.connect(windGain); windGain.connect(master);

            // Nitro whoosh + roar.
            const nitroGain = ctx.createGain(); nitroGain.gain.value = 0;
            const nitroFilter = ctx.createBiquadFilter(); nitroFilter.type = 'bandpass'; nitroFilter.frequency.value = 1200; nitroFilter.Q.value = 0.9;
            const nitroNoise = makeNoise();
            nitroNoise.connect(nitroFilter); nitroFilter.connect(nitroGain); nitroGain.connect(master);
            const roar = ctx.createOscillator(); roar.type = 'sawtooth'; roar.frequency.value = 70;
            const roarGain = ctx.createGain(); roarGain.gain.value = 0;
            roar.connect(roarGain); roarGain.connect(master); roar.start();

            // Tyre squeal.
            const squealGain = ctx.createGain(); squealGain.gain.value = 0;
            const squealFilter = ctx.createBiquadFilter(); squealFilter.type = 'bandpass'; squealFilter.frequency.value = 1900; squealFilter.Q.value = 5;
            const squealNoise = makeNoise();
            squealNoise.connect(squealFilter); squealFilter.connect(squealGain); squealGain.connect(master);

            // City ambience: a low, steady street rumble.
            const cityGain = ctx.createGain(); cityGain.gain.value = 0;
            const cityFilter = ctx.createBiquadFilter(); cityFilter.type = 'lowpass'; cityFilter.frequency.value = 170;
            const cityNoise = makeNoise();
            cityNoise.connect(cityFilter); cityFilter.connect(cityGain); cityGain.connect(master);

            // Pursuit siren: one oscillator swept between two notes.
            const siren = ctx.createOscillator(); siren.type = 'square'; siren.frequency.value = 650;
            const sirenFilter = ctx.createBiquadFilter(); sirenFilter.type = 'bandpass'; sirenFilter.frequency.value = 900; sirenFilter.Q.value = 1.2;
            const sirenGain = ctx.createGain(); sirenGain.gain.value = 0;
            siren.connect(sirenFilter); sirenFilter.connect(sirenGain); sirenGain.connect(master); siren.start();

            running.push(saw1, saw2, sub, roar, siren);
            this.running = running;
            this.noiseBuffer = noiseBuffer;
            this.context = ctx;
            this.nodes = { master, engineGain, engineFilter, saw1, saw2, sub, windGain, windFilter, nitroGain, nitroFilter, roar, roarGain, squealGain, squealFilter, cityGain, siren, sirenGain };
            ctx.resume().catch(() => {});
        } catch (error) {
            console.warn('Audio is unavailable in this browser.', error);
        }
    }

    resume() {
        this.context?.resume().catch(() => {});
    }

    setMuted(muted) {
        this.muted = Boolean(muted);
        this.applyGain();
    }

    // state: { rpm, throttle, speedRatio, nitro (0..1), slip (0..1), airborne, running }
    update(state) {
        if (!this.nodes) return;
        const { context: ctx, nodes: n } = this;
        const now = ctx.currentTime;
        const running = state.running;
        const rpm = state.rpm;
        const base = (38 + rpm * 118 + state.speedRatio * 24) * (this.bike ? 1.55 : 1);
        n.saw1.frequency.setTargetAtTime(base, now, 0.04);
        n.saw2.frequency.setTargetAtTime(base * 1.503, now, 0.04);
        n.sub.frequency.setTargetAtTime(base * 0.5, now, 0.04);
        n.engineFilter.frequency.setTargetAtTime(420 + rpm * 1500 + state.throttle * 900, now, 0.06);
        // A gear change cuts the drive for an instant before the note picks up again.
        const shifted = running && state.gear !== undefined && state.gear !== this.gear;
        if (state.gear !== undefined) this.gear = state.gear;
        const engineLevel = running ? 0.05 + state.throttle * 0.085 + rpm * 0.03 : 0;
        if (shifted) {
            n.engineGain.gain.cancelScheduledValues(now);
            n.engineGain.gain.setValueAtTime(engineLevel * 0.35, now);
            n.engineGain.gain.linearRampToValueAtTime(engineLevel, now + 0.14);
        } else {
            n.engineGain.gain.setTargetAtTime(engineLevel, now, 0.06);
        }
        n.cityGain.gain.setTargetAtTime(running && this.city ? 0.05 : 0, now, 0.4);
        // Siren: louder the closer the nearest pursuit unit is (state.siren is 0..1).
        const siren = running ? Math.min(1, Math.max(0, state.siren || 0)) : 0;
        n.sirenGain.gain.setTargetAtTime(siren * 0.045, now, 0.12);
        n.siren.frequency.setTargetAtTime(Math.floor(now * 1.7) % 2 ? 870 : 650, now, 0.05);
        n.windGain.gain.setTargetAtTime(running ? Math.min(0.16, state.speedRatio * state.speedRatio * 0.2) : 0, now, 0.1);
        n.windFilter.frequency.setTargetAtTime(300 + state.speedRatio * 1400, now, 0.1);
        n.nitroGain.gain.setTargetAtTime(state.nitro * 0.22, now, 0.05);
        n.nitroFilter.frequency.setTargetAtTime(900 + state.nitro * 1800 + state.speedRatio * 500, now, 0.08);
        n.roarGain.gain.setTargetAtTime(state.nitro * 0.1, now, 0.06);
        n.roar.frequency.setTargetAtTime(62 + state.speedRatio * 60, now, 0.06);
        n.squealGain.gain.setTargetAtTime(running && !state.airborne ? state.slip * 0.1 : 0, now, 0.04);
        n.squealFilter.frequency.setTargetAtTime(1500 + state.slip * 900 + state.speedRatio * 400, now, 0.08);
    }

    tone(frequency, duration, type = 'sine', end = frequency, volume = 0.2, attack = 0.012) {
        // An exponential ramp to (near) zero throws, and a sound that quiet is inaudible anyway.
        if (!this.context || !(volume > 0.0001)) return;
        const ctx = this.context;
        const t = ctx.currentTime;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = type;
        osc.frequency.setValueAtTime(frequency, t);
        osc.frequency.exponentialRampToValueAtTime(Math.max(20, end), t + duration);
        gain.gain.setValueAtTime(0.0001, t);
        gain.gain.exponentialRampToValueAtTime(volume, t + attack);
        gain.gain.exponentialRampToValueAtTime(0.0001, t + duration);
        osc.connect(gain); gain.connect(this.nodes.master);
        osc.start(t); osc.stop(t + duration + 0.03);
    }

    noiseBurst(duration, frequency, volume, q = 1, type = 'bandpass') {
        if (!this.context || !(volume > 0.0001)) return;
        const ctx = this.context;
        const t = ctx.currentTime;
        const source = ctx.createBufferSource();
        source.buffer = this.noiseBuffer;
        const filter = ctx.createBiquadFilter();
        filter.type = type; filter.frequency.value = frequency; filter.Q.value = q;
        const gain = ctx.createGain();
        gain.gain.setValueAtTime(volume, t);
        gain.gain.exponentialRampToValueAtTime(0.0001, t + duration);
        source.connect(filter); filter.connect(gain); gain.connect(this.nodes.master);
        source.start(t, Math.random()); source.stop(t + duration + 0.05);
    }

    coin() { this.tone(1318, 0.09, 'sine', 1318, 0.16); setTimeout(() => this.tone(1760, 0.16, 'sine', 1760, 0.16), 55); }
    nitroPickup() { this.tone(420, 0.35, 'sawtooth', 1500, 0.1); this.tone(840, 0.35, 'sine', 2400, 0.12); }
    nitroStart() { this.buzz(25); this.noiseBurst(0.55, 1400, 0.3, 0.7); this.tone(120, 0.5, 'sawtooth', 380, 0.12); }
    impact(severity = 1) {
        this.buzz(Math.round(18 + severity * 30));
        this.noiseBurst(0.22 + severity * 0.2, 260 + severity * 200, 0.28 + severity * 0.3, 0.6, 'lowpass');
        this.tone(95, 0.25, 'square', 42, 0.16 + severity * 0.12);
    }
    scrape() { this.noiseBurst(0.14, 2600, 0.1, 1.5); }
    landing(severity = 1) { this.buzz(Math.round(20 * Math.min(2, severity))); this.noiseBurst(0.3, 180, 0.3 * Math.min(1.4, severity), 0.5, 'lowpass'); this.tone(70, 0.28, 'sine', 40, 0.25 * Math.min(1.4, severity)); }
    takedown() { this.impact(1.4); this.tone(220, 0.5, 'sawtooth', 880, 0.16); setTimeout(() => this.tone(660, 0.35, 'square', 990, 0.1), 120); }
    wrecked() { this.buzz([70, 40, 110]); this.noiseBurst(0.7, 400, 0.4, 0.5, 'lowpass'); this.tone(150, 0.7, 'sawtooth', 40, 0.22); }
    countdown(final = false) { this.tone(final ? 880 : 520, final ? 0.5 : 0.18, 'square', final ? 880 : 520, 0.12); }
    // A crowd reacting: band-passed noise that swells and dies away.
    crowd(strength = 1) { this.noiseBurst(1.6, 1100, 0.16 * strength, 0.7); this.noiseBurst(1.1, 2300, 0.07 * strength, 0.9); }
    horn() { this.tone(330, 0.4, 'square', 330, 0.07); }

    buzz(pattern) { if (this.haptics) navigator.vibrate?.(pattern); }

    dispose() {
        if (!this.nodes) return;
        const { master } = this.nodes;
        const now = this.context.currentTime;
        master.gain.cancelScheduledValues(now);
        master.gain.setTargetAtTime(0, now, 0.03);
        for (const source of this.running) source.stop(now + 0.25);
        window.setTimeout(() => master.disconnect(), 400);
        this.context = null;
        this.nodes = null;
    }
}
