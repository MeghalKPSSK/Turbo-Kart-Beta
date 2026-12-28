import { useEffect, useState } from 'react';
import { SetupHeader } from '../components/Chrome';
import { askForTilt } from '../input/usePhoneRace';
import { ACTIONS, QUALITY_LEVELS, STEERING_MODES, TOUCH_MODES, defaultSettings, keyId, keyLabel, rebindKey } from '../state/settings';

const ON_OFF = { on: { label: 'On' }, off: { label: 'Off' } };

function Choice({ options, value, onChange }) {
    return (
        <div className="segmented-control settings-choice">
            {Object.entries(options).map(([id, option]) => <button key={id} className={value === id ? 'active' : ''} onClick={() => onChange(id)}>{option.label.toUpperCase()}</button>)}
        </div>
    );
}

function Volume({ label, note, value, onChange }) {
    return (
        <label className="settings-row">
            <span>{label}<small>{note}</small></span>
            <input type="range" min="0" max="100" step="5" value={Math.round(value * 100)} onChange={(event) => onChange(Number(event.target.value) / 100)} />
            <b>{Math.round(value * 100)}%</b>
        </label>
    );
}

export default function SettingsScreen({ settings, onChange, onBack }) {
    // The action waiting for a key press, or null.
    const [listening, setListening] = useState(null);

    useEffect(() => {
        if (!listening) return undefined;
        const capture = (event) => {
            event.preventDefault();
            event.stopPropagation();
            // Escape cancels, unless it is the pause key itself being rebound.
            if (event.key !== 'Escape' || listening === 'pause') onChange({ ...settings, keys: rebindKey(settings.keys, listening, keyId(event)) });
            setListening(null);
        };
        window.addEventListener('keydown', capture, true);
        return () => window.removeEventListener('keydown', capture, true);
    }, [listening, settings, onChange]);

    return (
        <section className="setup-screen settings-screen">
            <SetupHeader back="LEAGUE" onBack={onBack} eyebrow="SOUND · GRAPHICS · CONTROLS" title="SETTINGS">
                <button className="button-secondary settings-reset" onClick={() => onChange(defaultSettings())}>RESET ALL</button>
            </SetupHeader>
            <div className="settings-grid">
                <div className="settings-panel">
                    <div className="section-kicker">01 / SOUND</div>
                    <Volume label="Effects" note="Engines, tyres, impacts and crowd. Races have no music." value={settings.volume} onChange={(volume) => onChange({ ...settings, volume })} />
                    <Volume label="Voices" note="Story scenes, briefings and race radio. Performed with Pocket TTS by Kyutai (CC BY 4.0)." value={settings.voice} onChange={(voice) => onChange({ ...settings, voice })} />
                    <Volume label="Music" note="Punk rock in the menus and story scenes." value={settings.music} onChange={(music) => onChange({ ...settings, music })} />
                    <div className="settings-row">
                        <span>Subtitles<small>Show what is said, and who says it.</small></span>
                        <Choice options={{ on: { label: 'On' }, off: { label: 'Off' } }} value={settings.subtitles ? 'on' : 'off'} onChange={(value) => onChange({ ...settings, subtitles: value === 'on' })} />
                    </div>
                    <div className="section-kicker">02 / GRAPHICS</div>
                    <div className="settings-row">
                        <span>Quality<small>{QUALITY_LEVELS[settings.quality].detail} Applies from the next race.</small></span>
                        <Choice options={QUALITY_LEVELS} value={settings.quality} onChange={(quality) => onChange({ ...settings, quality })} />
                    </div>
                    <div className="section-kicker">03 / TOUCH</div>
                    <div className="settings-row">
                        <span>On-screen buttons<small>{TOUCH_MODES[settings.touch].detail}</small></span>
                        <Choice options={TOUCH_MODES} value={settings.touch} onChange={(touch) => onChange({ ...settings, touch })} />
                    </div>
                    <div className="settings-row">
                        <span>Steering<small>{STEERING_MODES[settings.steering].detail}</small></span>
                        <Choice options={STEERING_MODES} value={settings.steering} onChange={(steering) => { if (steering === 'tilt') askForTilt(); onChange({ ...settings, steering }); }} />
                    </div>
                    <div className="settings-row">
                        <span>Accelerate for me<small>You steer, brake and boost. Turn it off for a GAS pedal.</small></span>
                        <Choice options={ON_OFF} value={settings.autoGas ? 'on' : 'off'} onChange={(value) => onChange({ ...settings, autoGas: value === 'on' })} />
                    </div>
                    <div className="settings-row">
                        <span>Vibration<small>Feel hits and landings. iPhones do not offer this to web games.</small></span>
                        <Choice options={ON_OFF} value={settings.haptics ? 'on' : 'off'} onChange={(value) => onChange({ ...settings, haptics: value === 'on' })} />
                    </div>
                    <div className="settings-row">
                        <span>Brake assist<small>Slows you when you arrive far too fast for a corner. Turn it off for full control.</small></span>
                        <Choice options={{ on: { label: 'On' }, off: { label: 'Off' } }} value={settings.assist ? 'on' : 'off'} onChange={(value) => onChange({ ...settings, assist: value === 'on' })} />
                    </div>
                    <div className="section-kicker">04 / GAMEPAD</div>
                    <p className="settings-note">Plug in a controller and press any button. Left stick or d-pad steers, right trigger accelerates, left trigger brakes, A is nitro, X or right bumper drifts, Y resets, Start pauses.</p>
                </div>
                <div className="settings-panel keys-only">
                    <div className="section-kicker">05 / KEYBOARD</div>
                    <p className="settings-note">Select an action, then press the key you want. Esc cancels.</p>
                    <div className="keybind-list">
                        {ACTIONS.map(({ id, label }) => (
                            <button key={id} className={`keybind-row ${listening === id ? 'listening' : ''}`} onClick={() => setListening(listening === id ? null : id)}>
                                <span>{label}</span>
                                <b>{listening === id ? 'PRESS A KEY…' : settings.keys[id].map((key) => <kbd key={key}>{keyLabel(key)}</kbd>)}</b>
                            </button>
                        ))}
                    </div>
                </div>
            </div>
        </section>
    );
}
