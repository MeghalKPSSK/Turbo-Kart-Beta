// Spoken lines and the score. Voices are recorded files in public/voice (tools/voice); music
// is in public/music. One line speaks at a time. Both follow the player's volume settings.
import { audioContext, audioRunning, recording } from './context.js';

const gainFor = (value) => {
    const ctx = audioContext();
    if (!ctx) return null;
    const gain = ctx.createGain();
    gain.gain.value = value;
    gain.connect(ctx.destination);
    return gain;
};

export const voice = {
    volume: 0.9,
    out: null,
    current: null,         // the line being spoken: { finish, source }
    speaking: false,
    onDuck: null,          // told when speech starts and stops, so the engine can make room

    setVolume(value) { this.volume = value; if (this.out) this.out.gain.value = value; },
    preload(ids) { if (audioContext()) for (const id of ids) recording(`voice/${id}.mp3`).catch(() => {}); },
    duck(on) { this.speaking = on; this.onDuck?.(on); music.duck(on); },

    // Speaks a line. Resolves when it ends, is stopped, or could not be played at all.
    say(line) {
        this.stop();
        return new Promise((resolve) => {
            const speech = { source: null, finish: null };
            // Muted, missing or blocked by the browser: hold the subtitle for as long as it takes to read.
            const guard = window.setTimeout(() => speech.finish(), (line.seconds + 1.4) * 1000);
            speech.finish = () => {
                if (!speech.finish) return;
                speech.finish = null;
                window.clearTimeout(guard);
                if (speech.source) { speech.source.onended = null; try { speech.source.stop(); } catch { /* not started */ } }
                if (this.current === speech) { this.current = null; this.duck(false); }
                resolve();
            };
            this.current = speech;
            this.duck(true);
            if (!audioContext()) return;
            recording(`voice/${line.id}.mp3`).then((buffer) => {
                if (this.current !== speech || !audioRunning()) return;
                this.out = this.out || gainFor(this.volume);
                speech.source = audioContext().createBufferSource();
                speech.source.buffer = buffer;
                speech.source.connect(this.out);
                speech.source.onended = () => speech.finish?.();
                speech.source.start();
            }).catch(() => {});
        });
    },
    stop() { this.current?.finish?.(); }
};

export const music = {
    volume: 0.6,
    track: null,
    playing: null,         // { source, gain }
    ducked: false,

    level() { return this.volume * (this.ducked ? 0.42 : 1); },
    fade(gain, to, seconds) {
        const now = audioContext().currentTime;
        gain.gain.cancelScheduledValues(now);
        gain.gain.setValueAtTime(gain.gain.value, now);
        gain.gain.linearRampToValueAtTime(to, now + seconds);
    },
    setVolume(value) { this.volume = value; if (this.playing) this.fade(this.playing.gain, this.level(), 0.1); },
    duck(on) { this.ducked = on; if (this.playing) this.fade(this.playing.gain, this.level(), 0.35); },

    // Crossfades to a piece ('theme', 'tension', 'triumph') or to silence (null). A piece asked
    // for before the first tap starts by itself once the tap has unlocked the sound.
    play(name, { loop = true } = {}) {
        if (this.track === name || !audioContext()) return;
        this.track = name;
        const old = this.playing;
        this.playing = null;
        if (old) { this.fade(old.gain, 0, 0.9); old.source.stop(audioContext().currentTime + 1); }
        if (!name) return;
        recording(`music/${name}.mp3`).then((buffer) => {
            if (this.track !== name || this.playing) return;
            const source = audioContext().createBufferSource();
            source.buffer = buffer;
            source.loop = loop;
            const gain = gainFor(0);
            source.connect(gain);
            source.onended = () => { gain.disconnect(); if (this.playing?.source === source) this.playing = null; };
            source.start();
            this.playing = { source, gain };
            this.fade(gain, this.level(), 1.2);
        }).catch(() => { if (this.track === name) this.track = null; });
    }
};
