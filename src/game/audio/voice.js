// Spoken lines and the score. Voices are recorded files in public/voice (tools/voice); music
// is in public/music. One line speaks at a time. Both follow the player's volume settings.

const BASE = import.meta.env.BASE_URL || '/';
const files = new Map();

function file(path) {
    if (!files.has(path)) {
        const audio = new Audio(`${BASE}${path}`);
        audio.preload = 'auto';
        files.set(path, audio);
        // Keep a few dozen at most: a whole career is hundreds of lines.
        if (files.size > 40) { const oldest = files.keys().next().value; if (oldest !== path) files.delete(oldest); }
    }
    return files.get(path);
}

export const voice = {
    volume: 0.9,
    current: null,
    speaking: false,
    onDuck: null,          // told when speech starts and stops, so the engine can make room

    setVolume(value) { this.volume = value; if (this.current) this.current.volume = value; },
    preload(ids) { for (const id of ids) file(`voice/${id}.mp3`); },
    duck(on) { this.speaking = on; this.onDuck?.(on); music.duck(on); },

    // Speaks a line. Resolves when it ends, is stopped, or could not be played at all.
    say(line) {
        this.stop();
        return new Promise((resolve) => {
            const audio = file(`voice/${line.id}.mp3`);
            let finished = false;
            const done = () => {
                if (finished) return;
                finished = true;
                window.clearTimeout(guard);
                audio.onended = audio.onerror = null;
                if (this.current === audio) { this.current = null; this.finish = null; this.duck(false); }
                resolve();
            };
            // Muted, missing or blocked by the browser: hold the subtitle for as long as it takes to read.
            const guard = window.setTimeout(done, (line.seconds + 1.2) * 1000);
            audio.currentTime = 0;
            audio.volume = this.volume;
            audio.onended = done;
            this.current = audio;
            this.finish = done;
            this.duck(true);
            audio.play().catch(() => {});
        });
    },
    stop() {
        if (!this.current) return;
        const audio = this.current;
        const finish = this.finish;
        audio.pause();
        finish?.();
    },
    pause(on) { if (!this.current) return; if (on) this.current.pause(); else this.current.play().catch(() => {}); }
};

export const music = {
    volume: 0.6,
    track: null,
    audio: null,
    ducked: false,
    timer: null,

    level() { return this.volume * (this.ducked ? 0.42 : 1); },
    setVolume(value) { this.volume = value; if (this.audio && !this.timer) this.audio.volume = this.level(); },
    duck(on) { this.ducked = on; if (this.audio) this.fade(this.audio, this.level(), 350); },

    fade(audio, to, ms, then) {
        window.clearInterval(audio.fader);
        const from = audio.volume;
        const start = performance.now();
        audio.fader = window.setInterval(() => {
            const t = Math.min(1, (performance.now() - start) / ms);
            audio.volume = Math.min(1, Math.max(0, from + (to - from) * t));
            if (t >= 1) { window.clearInterval(audio.fader); then?.(); }
        }, 40);
    },

    // Crossfades to a piece ('theme', 'tension', 'triumph') or to silence (null).
    play(name, { loop = true } = {}) {
        if (this.track === name) { if (this.audio?.paused) this.audio.play().catch(() => {}); return; }
        const old = this.audio;
        if (old) this.fade(old, 0, 900, () => old.pause());
        this.track = name;
        this.audio = null;
        if (!name) return;
        const audio = new Audio(`${BASE}music/${name}.mp3`);
        audio.loop = loop;
        audio.volume = 0;
        this.audio = audio;
        audio.play().then(() => { if (this.audio === audio) this.fade(audio, this.level(), 1200); else audio.pause(); })
            // Browsers hold sound back until the first click: try again then.
            .catch(() => { if (this.audio === audio) window.addEventListener('pointerdown', () => { if (this.audio === audio) audio.play().then(() => this.fade(audio, this.level(), 1200)).catch(() => {}); }, { once: true }); });
    }
};
