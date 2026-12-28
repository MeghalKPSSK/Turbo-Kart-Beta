// Player settings: volumes, graphics quality, touch controls and key bindings.

const SETTINGS_KEY = 'turbo-road-league-settings-v1';
// Bumped when the default keys change, so saved defaults follow and custom keys are kept.
const KEYS_VERSION = 3;

export const ACTIONS = [
    { id: 'accelerate', label: 'Accelerate' },
    { id: 'brake', label: 'Brake / reverse' },
    { id: 'left', label: 'Steer left' },
    { id: 'right', label: 'Steer right' },
    { id: 'boost', label: 'Nitro' },
    { id: 'drift', label: 'Handbrake (drift)' },
    { id: 'reset', label: 'Reset to track' },
    { id: 'pause', label: 'Pause' }
];

// Inputs the game holds down (everything except the one-shot reset and pause).
export const HELD_ACTIONS = ['accelerate', 'brake', 'left', 'right', 'boost', 'drift'];

export const DEFAULT_KEYS = {
    accelerate: ['w', 'ArrowUp'],
    brake: ['s', 'ArrowDown'],
    left: ['a', 'ArrowLeft'],
    right: ['d', 'ArrowRight'],
    // Nitro is Shift or Control, the handbrake is Space. Command is deliberately not offered: browsers reserve
    // Command+W (close tab) and stop reporting other key releases while it is held.
    boost: ['Shift', 'Control'],
    drift: [' '],
    reset: ['r'],
    pause: ['Escape']
};

// What each graphics level costs the renderer.
// pixelRatio is where the scene starts, in pixels per CSS pixel; it moves between minRatio and
// maxRatio with the machine's speed. The finished picture is always sharpened up to the screen.
export const QUALITY_LEVELS = {
    low: { label: 'Low', detail: 'The lightest picture, for older phones and laptops. No shadows.', pixelRatio: 1, minRatio: 0.7, maxRatio: 1, antialias: false, shadows: 0, particles: 0.4, film: false, ao: false, reflections: false, motionBlur: 0, probes: 0, simpleMaterials: true, textures: 512, skyWidth: 1024, canvas: 1.5 },
    mobile: { label: 'Phone', detail: 'Made for phones: sharp, with shadows and full colour, easy on the battery.', pixelRatio: 1.25, minRatio: 0.85, maxRatio: 1.6, antialias: true, shadows: 1024, particles: 0.5, ao: false, reflections: false, motionBlur: 0, probes: 3, simpleMaterials: true, textures: 1024, skyWidth: 2048, sharpness: 0.7, smaa: false },
    medium: { label: 'Medium', detail: 'Soft shadows, ambient occlusion and film grading.', pixelRatio: 1.25, minRatio: 0.8, maxRatio: 1.5, antialias: true, shadows: 1024, particles: 0.8, motionBlur: 0, probes: 6 },
    high: { label: 'High', detail: 'Sharp shadows and wet-road reflections, close to full resolution.', pixelRatio: 1.6, minRatio: 1, maxRatio: 2, antialias: true, shadows: 2048, particles: 1, motionBlur: 0.12, probes: 10 },
    ultra: { label: 'Ultra', detail: 'Everything at full resolution. For a strong graphics card.', pixelRatio: 2, minRatio: 1.25, maxRatio: 2, antialias: true, shadows: 4096, particles: 1.3, motionBlur: 0.15, probes: 16, fullAO: true }
};

// Phones and tablets: a touch screen is the main pointer.
export const isTouchDevice = () => typeof window !== 'undefined' && Boolean(window.matchMedia?.('(pointer: coarse)').matches) && (navigator.maxTouchPoints || 0) > 0;
export const defaultQuality = () => (isTouchDevice() ? 'mobile' : 'high');

// How a phone steers.
export const STEERING_MODES = {
    buttons: { label: 'Buttons', detail: 'Two big arrows under your left thumb.' },
    slide: { label: 'Slide', detail: 'Rest your left thumb anywhere on the left and slide it. Steers as gently as you move.' },
    tilt: { label: 'Tilt', detail: 'Turn the phone like a steering wheel. Your phone may ask for permission.' }
};

export const TOUCH_MODES = {
    auto: { label: 'Auto', detail: 'Shown on touch screens only.' },
    on: { label: 'Always', detail: 'Always show the on-screen buttons.' },
    off: { label: 'Never', detail: 'Keyboard or gamepad only.' }
};

const cloneKeys = (keys) => Object.fromEntries(ACTIONS.map(({ id }) => [id, [...(keys?.[id] || DEFAULT_KEYS[id])]]));

export const defaultSettings = () => ({ volume: 0.8, voice: 0.9, music: 0.55, subtitles: true, quality: defaultQuality(), phoneTier: true, touch: 'auto', steering: 'buttons', autoGas: true, haptics: true, assist: true, keys: cloneKeys(DEFAULT_KEYS) });

// Version 1 defaults were Shift = nitro and Space = drift. A save that still has exactly those
// moves to the new defaults; anything the player rebound is left alone.
function migrateKeys(stored) {
    const keys = cloneKeys(stored.keys);
    // Version 2 had nitro on Space and the handbrake on Shift. Keys the player chose are kept.
    if ((stored.keysVersion || 1) < 3 && keys.boost.join() === ' ,Control' && keys.drift.join() === 'Shift') {
        keys.boost = [...DEFAULT_KEYS.boost];
        keys.drift = [...DEFAULT_KEYS.drift];
    }
    return keys;
}

export function loadSettings() {
    try {
        const stored = JSON.parse(localStorage.getItem(SETTINGS_KEY) || 'null');
        if (stored) {
            const base = defaultSettings();
            return {
                volume: Number.isFinite(stored.volume) ? Math.min(1, Math.max(0, stored.volume)) : base.volume,
                voice: Number.isFinite(stored.voice) ? Math.min(1, Math.max(0, stored.voice)) : base.voice,
                music: Number.isFinite(stored.music) ? Math.min(1, Math.max(0, stored.music)) : base.music,
                subtitles: stored.subtitles !== false,
                // Phones used to start on the desktop picture; move those to the one made for them.
                quality: !QUALITY_LEVELS[stored.quality] || (isTouchDevice() && !stored.phoneTier && stored.quality === 'high') ? base.quality : stored.quality,
                phoneTier: true,
                touch: TOUCH_MODES[stored.touch] ? stored.touch : base.touch,
                steering: STEERING_MODES[stored.steering] ? stored.steering : base.steering,
                autoGas: stored.autoGas !== false,
                haptics: stored.haptics !== false,
                assist: stored.assist !== false,
                keys: migrateKeys(stored)
            };
        }
    } catch {
        // fall through to the defaults
    }
    return defaultSettings();
}

export function saveSettings(settings) {
    try {
        localStorage.setItem(SETTINGS_KEY, JSON.stringify({ ...settings, keysVersion: KEYS_VERSION }));
    } catch {
        // Storage can be blocked; settings then last for this visit only.
    }
}

// One identifier per physical key: letters are case-insensitive, everything else is the key name.
export const keyId = (event) => (event.key.length === 1 ? event.key.toLowerCase() : event.key);

export function keyLabel(key) {
    if (key === ' ') return 'SPACE';
    if (key.startsWith('Arrow')) return { ArrowUp: '↑', ArrowDown: '↓', ArrowLeft: '←', ArrowRight: '→' }[key];
    if (key === 'Escape') return 'ESC';
    if (key === 'Control') return 'CTRL';
    if (key === 'Meta') return 'CMD';
    return key.toUpperCase();
}

// key -> action lookup for the input handler.
export function keyLookup(keys) {
    const lookup = {};
    for (const { id } of ACTIONS) for (const key of keys[id] || []) lookup[key] = id;
    return lookup;
}

// Binds `key` as the only key for `action`, removing it from any other action. An action that
// would be left with no key gets its default back so the game can always be played.
export function rebindKey(keys, action, key) {
    const next = cloneKeys(keys);
    for (const { id } of ACTIONS) next[id] = next[id].filter((k) => k !== key);
    next[action] = [key];
    for (const { id } of ACTIONS) {
        if (!next[id].length) next[id] = DEFAULT_KEYS[id].filter((k) => !Object.values(next).flat().includes(k));
    }
    return next;
}

export function wantsTouchControls(mode) {
    if (mode === 'on') return true;
    if (mode === 'off' || typeof window === 'undefined') return false;
    return isTouchDevice();
}

// The studio logos play once per visit. Automated tests go straight to the menu; ?intro shows them there too.
export const wantsIntro = () => new URLSearchParams(window.location.search).has('intro') || !navigator.webdriver;
