// Time of day and weather. A condition sets the sky, the light, the air and how wet the road
// is, for city and scenic circuits alike. Career events name one; Quick Race lets the player
// pick; otherwise a circuit uses its own usual conditions (TRACK_CONDITIONS).

export const CONDITIONS = {
    day: {
        label: 'Clear day', sky: 'day', exposure: 1.02, environment: 0.7, background: 1.25,
        sun: [0xfff1dc, 3.9], hemisphere: [0xcfe0f5, 0x5a5346, 0.42], fill: [0xa9c6ea, 0.22],
        fog: null, wet: 0, rain: 0, lamps: 0, windows: 0.02, headlights: false,
        grade: { lift: [0, 0.002, 0.008], gain: [1.03, 1.0, 0.965], saturation: 1.22, contrast: 1.2, vignette: 0.14 }
    },
    sunset: {
        label: 'Sunset', sky: 'sunset', exposure: 1.45, environment: 1.0, background: 1.35,
        sun: [0xffbe8a, 3.6], hemisphere: [0xb7b4d8, 0x4a3a34, 0.4], fill: [0x7f9be0, 0.35],
        fog: 0xc4a294, wet: 0, rain: 0, lamps: 0.75, windows: 0.8, headlights: true,
        grade: { lift: [0.0, 0.0, 0.014], gain: [1.03, 1.0, 0.98], saturation: 1.16, contrast: 1.17, vignette: 0.18 }
    },
    night: {
        label: 'Night', sky: 'night', exposure: 2.1, environment: 2.0, background: 0.85,
        sun: [0xa9bcff, 0.55], hemisphere: [0x5f74a8, 0x2b2622, 0.5], fill: [0xffa860, 0.16],
        fog: 0x17161d, wet: 0.25, rain: 0, lamps: 1, windows: 1, headlights: true,
        grade: { lift: [0.0, 0.003, 0.012], gain: [1.02, 1.0, 1.01], saturation: 1.18, contrast: 1.16, vignette: 0.22 }
    },
    rain: {
        label: 'Storm', sky: 'storm', exposure: 1.5, environment: 1.7, background: 1,
        sun: [0xd5e0ee, 0.75], hemisphere: [0xa6b4c4, 0x3c3e40, 0.75], fill: [0x9fb4cc, 0.25],
        fog: 0x7e8891, fogScale: 0.75, wet: 1, rain: 1, lamps: 0.8, windows: 0.8, headlights: true,
        grade: { lift: [0.002, 0.005, 0.01], gain: [0.97, 1.0, 1.03], saturation: 1.0, contrast: 1.16, vignette: 0.2 }
    },
    nightRain: {
        label: 'Night rain', sky: 'night', exposure: 2.0, environment: 2.0, background: 0.7,
        sun: [0x9fb2e8, 0.4], hemisphere: [0x5a6f9c, 0x262628, 0.55], fill: [0xff9c5a, 0.16],
        fog: 0x15171f, fogScale: 0.8, wet: 1, rain: 1, lamps: 1, windows: 1, headlights: true,
        grade: { lift: [0.0, 0.004, 0.013], gain: [1.0, 1.0, 1.03], saturation: 1.14, contrast: 1.17, vignette: 0.24 }
    }
};

export const TRACK_CONDITIONS = {
    downtown_circuit: 'night', harbour_docks: 'sunset', hillside_suburbs: 'sunset', industrial_zone: 'nightRain',
    park_boulevard: 'day', highway_ring: 'night', crosstown_sprint: 'sunset', riverside_sprint: 'day',
    rovers_rift: 'day', canyon_springs: 'sunset', jungle_falls: 'rain', sunset_shores: 'sunset',
    frost_harbor: 'day', rivet_factory: 'night', coral_bay: 'day', ember_crater: 'sunset',
    meridian_gp: 'day', harbour_gp: 'night', kestrel_tt: 'day', serpent_pass: 'sunset'
};

export const conditionFor = (trackId, wanted = null) => CONDITIONS[wanted] || CONDITIONS[TRACK_CONDITIONS[trackId]] || CONDITIONS.day;
