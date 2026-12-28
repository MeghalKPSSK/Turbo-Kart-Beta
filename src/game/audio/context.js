// One Web Audio context for the whole game: effects, voices and music. Phones only allow sound
// that a tap started, and give each page one chance to prove it, so everything plays through
// this context and the first tap anywhere unlocks it for good.

let context = null;
let unlocked = false;

export function audioContext() {
    if (context || typeof window === 'undefined') return context;
    const AudioContextClass = window.AudioContext || window.webkitAudioContext;
    if (!AudioContextClass) return null;
    try {
        // Game sound, not a ringtone: iPhones would otherwise mute it with the silent switch.
        if (navigator.audioSession) navigator.audioSession.type = 'playback';
        context = new AudioContextClass({ latencyHint: 'interactive' });
    } catch { context = null; }
    return context;
}

export const audioRunning = () => context?.state === 'running';

export function wakeAudio() {
    const ctx = audioContext();
    if (!ctx) return;
    if (ctx.state !== 'running') ctx.resume().catch(() => {});
    if (!unlocked) {
        // iOS wants an actual sound inside the tap: one silent sample will do.
        unlocked = true;
        const source = ctx.createBufferSource();
        source.buffer = ctx.createBuffer(1, 1, 22050);
        source.connect(ctx.destination);
        source.start();
    }
}

if (typeof window !== 'undefined') {
    for (const kind of ['pointerdown', 'pointerup', 'touchend', 'keydown']) window.addEventListener(kind, wakeAudio, { capture: true, passive: true });
    // Silence while the game is in the background, sound again when it is back.
    document.addEventListener('visibilitychange', () => {
        if (!context) return;
        if (document.hidden) context.suspend().catch(() => {});
        else context.resume().catch(() => {});
    });
}

const BASE = import.meta.env?.BASE_URL || '/';
const buffers = new Map();

// A recording from public/, decoded. The newest few dozen are kept.
export function recording(path) {
    if (!buffers.has(path)) {
        const pending = fetch(`${BASE}${path}`).then((response) => {
            if (!response.ok) throw new Error(`Missing sound ${path}`);
            return response.arrayBuffer();
        }).then((data) => audioContext().decodeAudioData(data));
        pending.catch(() => buffers.delete(path));
        buffers.set(path, pending);
        if (buffers.size > 40) for (const old of buffers.keys()) if (old !== path && old.startsWith('voice/')) { buffers.delete(old); break; }
    }
    return buffers.get(path);
}
