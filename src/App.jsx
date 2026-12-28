import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { ROAD_TRACKS, ROAD_VEHICLES } from './game/data/roadRacing';
import { CAREER_TIERS, CLOSED, CUPS, EVENT_TYPES, LEAGUES, STREET, STREET_ROUTES, cupRace, eventRace, findEvent, quickRace, trackById } from './game/data/career';
import { mentorOf, sceneAfter, scenesBefore } from './game/data/story';
import { music, voice } from './game/audio/voice';
import { RoadRaceGame, preloadRace } from './game/systems/RoadRaceGame';
import { preloadCityLook } from './game/effects/cityLook';
import { preloadTrackside } from './game/effects/trackside';
import { abandonCup, applyRaceResult, buyUpgrade, buyVehicle, loadProfile, ownsVehicle, saveProfile, startCup } from './state/profile';
import { QUALITY_LEVELS, isTouchDevice, loadSettings, saveSettings, wantsIntro, wantsTouchControls } from './state/settings';
import { useRaceInput } from './input/useRaceInput';
import { fillPhone, usePhoneRace } from './input/usePhoneRace';
import { useUpright } from './input/useUpright';
import { uiAudio } from './state/uiAudio';
import HomeScreen from './screens/HomeScreen';
import CareerScreen from './screens/CareerScreen';
import CupsScreen from './screens/CupsScreen';
import GarageScreen from './screens/GarageScreen';
import CourseScreen from './screens/CourseScreen';
import RaceScreen from './screens/RaceScreen';
import ResultScreen from './screens/ResultScreen';
import RecordsScreen from './screens/RecordsScreen';
import SettingsScreen from './screens/SettingsScreen';
import StoryScreen from './screens/StoryScreen';
import StudioIntro from './screens/StudioIntro';
import './App.css';
import './mobile.css';

// Race phases in which the player's inputs are tracked (see useRaceInput).
const INPUT_PHASES = ['loading', 'countdown', 'running', 'paused'];

export default function App() {
    const [screen, setScreen] = useState('home');
    const [intro, setIntro] = useState(wantsIntro);
    const endIntro = useCallback(() => setIntro(false), []);
    // What the player is setting up a race for: 'career' (one event), 'cup' (the next round of
    // the cup in progress), 'quick' (any route) or 'garage' (just visiting the garage).
    const [mode, setMode] = useState('quick');
    const [eventId, setEventId] = useState(null);
    const [league, setLeague] = useState('CAR');
    const [mixed, setMixed] = useState(false);
    // Quick Race: a closed circuit unless the player asks for a street race.
    const [eventKind, setEventKind] = useState(CLOSED);
    const [condition, setCondition] = useState(null);
    const [sceneLine, setSceneLine] = useState(null);
    const [sceneTitle, setSceneTitle] = useState(null);
    const [category, setCategory] = useState('CAR');
    const [vehicleId, setVehicleId] = useState('car_apex_gp');
    const [paint, setPaint] = useState(ROAD_VEHICLES.find((item) => item.id === 'car_apex_gp').defaultPaint);
    const [trackId, setTrackId] = useState(ROAD_TRACKS[0].id);
    const [profile, setProfile] = useState(loadProfile);
    const [settings, setSettings] = useState(loadSettings);
    // Everything one race needs, fixed when it starts: route, rules, vehicle and labels.
    const [setup, setSetup] = useState(null);
    const [racePhase, setRacePhase] = useState('idle');
    const [raceSession, setRaceSession] = useState(0);
    const [countdown, setCountdown] = useState(3);
    const [hud, setHud] = useState(null);
    const [result, setResult] = useState(null);
    const [gameError, setGameError] = useState('');
    const [minimapPath, setMinimapPath] = useState([]);
    const [loadFraction, setLoadFraction] = useState(0);
    const appShellRef = useRef(null);
    const gameHostRef = useRef(null);
    const gameRef = useRef(null);

    const vehicle = useMemo(() => ROAD_VEHICLES.find((item) => item.id === vehicleId) || ROAD_VEHICLES[0], [vehicleId]);
    const track = useMemo(() => ROAD_TRACKS.find((item) => item.id === trackId) || ROAD_TRACKS[0], [trackId]);
    const garageEntry = profile.garage?.[vehicleId];
    const upgradeKey = JSON.stringify(garageEntry || {});
    // eslint-disable-next-line react-hooks/exhaustive-deps
    const vehicleUpgrades = useMemo(() => garageEntry || {}, [upgradeKey]);
    const touch = useMemo(() => wantsTouchControls(settings.touch), [settings.touch]);
    // A phone held upright is asked about it before anything of the race starts.
    const upright = useUpright();
    const [stayUpright, setStayUpright] = useState(false);
    const askTurn = touch && upright && !stayUpright;
    const askTurnRef = useRef(askTurn);
    const turnWaiters = useRef([]);
    useEffect(() => {
        askTurnRef.current = askTurn;
        if (!askTurn) turnWaiters.current.splice(0).forEach((go) => go());
    }, [askTurn]);
    // The graphics level a race falls back to when the picture is lost, and what to say about it.
    const lighterRef = useRef(null);
    const lossesRef = useRef(0);
    const [notice, setNotice] = useState('');
    const activeCup = profile.activeCup ? CUPS.find((cup) => cup.id === profile.activeCup.id) : null;

    useEffect(() => { saveProfile(profile); }, [profile]);
    useEffect(() => { saveSettings(settings); }, [settings]);
    useEffect(() => {
        gameRef.current?.setVolume(settings.volume);
        uiAudio.setVolume(settings.volume);
    }, [settings.volume]);
    useEffect(() => { voice.setVolume(settings.voice); }, [settings.voice]);
    useEffect(() => { music.setVolume(settings.music); }, [settings.music]);
    // The theme plays in the menus, the darker piece under story scenes, and the races are left
    // to the engines.
    useEffect(() => {
        if (intro) return;
        if (screen !== 'race') music.play('theme');
        else if (racePhase === 'loading') music.play('tension');
        else if (racePhase !== 'scene') music.play(null);
    }, [intro, screen, racePhase]);

    // Fetch what every race needs while the player is still in the menus: first the physics
    // engine, then the city sky, textures and trees, then the vehicle models. Skipped when the
    // browser reports a data-saver connection.
    useEffect(() => {
        // Phones fetch only what the race they pick needs: everything at once would fill their memory.
        if (navigator.connection?.saveData || isTouchDevice()) return undefined;
        let cancelled = false;
        const timer = window.setTimeout(async () => {
            await preloadRace();
            if (cancelled) return;
            await preloadCityLook();
            await preloadTrackside();
            if (!cancelled) preloadRace({ vehicles: true });
        }, 1500);
        return () => { cancelled = true; window.clearTimeout(timer); };
    }, []);

    // Every button ticks. Race controls are excluded: they have the engine to listen to.
    useEffect(() => {
        const handleClick = (event) => {
            const button = event.target instanceof Element ? event.target.closest('button') : null;
            if (button && !button.disabled && !button.closest('.touch-controls')) uiAudio.click();
        };
        document.addEventListener('click', handleClick, true);
        return () => document.removeEventListener('click', handleClick, true);
    }, []);

    // Results are applied to the latest save, and settings never restart a race: both are read
    // through refs from inside the race callbacks.
    const profileRef = useRef(profile);
    const settingsRef = useRef(settings);
    useEffect(() => { profileRef.current = profile; }, [profile]);
    useEffect(() => { settingsRef.current = settings; }, [settings]);

    useLayoutEffect(() => {
        if (appShellRef.current) {
            appShellRef.current.scrollTop = 0;
            const screenElement = appShellRef.current.firstElementChild;
            if (screenElement instanceof HTMLElement) screenElement.scrollTop = 0;
        }
    }, [screen]);

    const openGarage = (nextMode) => {
        setMode(nextMode);
        setScreen('garage');
    };

    // Builds the race for the current mode with the vehicle chosen in the garage.
    const buildSetup = () => {
        const machine = { vehicle, paint, upgrades: vehicleUpgrades, mentor: mentorOf(vehicle.type) };
        if (mode === 'career') {
            const item = findEvent(eventId);
            if (!item || vehicle.type !== item.vehicleType) return null;
            const tier = CAREER_TIERS[item.tierIndex];
            const boss = tier.crew.boss;
            const before = scenesBefore(item, profile.seen);
            // Everybody who has a line, before or after: the boss first.
            const extras = { ivy: 0xd54567, mara: 0xf1bd42 };
            const speaking = new Set([...before.lines, ...sceneAfter(item, true)].map((line) => line.who));
            const cast = [{ who: boss.who, paint: boss.paint }, ...Object.keys(extras).filter((who) => who !== boss.who && speaking.has(who)).map((who) => ({ who, paint: extras[who] }))];
            return { ...machine, mode, event: item, track: trackById(item.trackId), rules: eventRace(item),
                label: `${LEAGUES[item.vehicleType].name} · ${EVENT_TYPES[item.type].label}`, title: item.name, rule: EVENT_TYPES[item.type].rule,
                story: { cast, rival: boss.name, before }, kicker: `CHAPTER ${item.level + 1} · ${tier.name}` };
        }
        if (mode === 'cup' && activeCup) {
            if (vehicle.type !== activeCup.league) return null;
            const round = profile.activeCup.round;
            const cupTrack = trackById(activeCup.tracks[round]);
            return { ...machine, mode, track: cupTrack, rules: cupRace(activeCup, round),
                label: `${activeCup.name} · ROUND ${round + 1} OF ${activeCup.tracks.length}`, title: cupTrack.name, rule: 'Points for every finishing position. Most points after the last round takes the cup.' };
        }
        const kind = eventKind === STREET && track.streetRoute ? STREET : CLOSED;
        return { ...machine, mode: 'quick', track, rules: quickRace({ vehicleType: vehicle.type, mixed, condition, eventKind: kind }),
            label: `${kind === STREET ? 'STREET RACE' : 'QUICK RACE'} · ${mixed ? 'MIXED GRID' : vehicle.type === 'CAR' ? 'CARS' : 'BIKES'}`, title: track.name, rule: kind === STREET ? EVENT_TYPES.street.rule.split(' Podium')[0] : '' };
    };

    // Also restarts: a new session number tears the running race down and builds a fresh one.
    const startRace = useCallback((nextSetup) => {
        if (nextSetup) setSetup(nextSetup);
        setResult(null);
        setHud(null);
        setGameError('');
        setLoadFraction(0);
        setRacePhase('loading');
        setCountdown(3);
        setSceneLine(null);
        setSceneTitle(null);
        setRaceSession((value) => value + 1);
        setScreen('race');
    }, []);

    const launch = () => {
        const next = buildSetup();
        if (next) { fillPhone(); startRace(next); }
    };

    useEffect(() => {
        if (screen !== 'race' || !setup || !gameHostRef.current || gameRef.current) return undefined;
        let live = true;
        const game = new RoadRaceGame(gameHostRef.current, {
            track: setup.track,
            vehicle: setup.vehicle,
            paint: setup.paint,
            upgrades: setup.upgrades,
            event: setup.rules,
            quality: { ...QUALITY_LEVELS[lighterRef.current || settingsRef.current.quality] },
            volume: settingsRef.current.volume,
            assist: settingsRef.current.assist,
            haptics: settingsRef.current.haptics && isTouchDevice(),
            story: setup.story,
            mentor: setup.mentor,
            resume: setup.resume || null,
            onReady: async (info) => {
                if (!live) return;
                setMinimapPath(info?.minimapPath || []);
                if (askTurnRef.current) { setRacePhase('waiting'); await new Promise((go) => { turnWaiters.current.push(go); }); if (!live) return; }
                // Scenes first, if this event has any the player has not watched.
                const before = setup.story?.before;
                if (before?.lines.length && setup.scenes !== false) {
                    setSceneTitle({ kicker: setup.kicker, name: setup.title });
                    setRacePhase('scene');
                    await gameRef.current?.playScene(before.lines, (line) => { if (live) setSceneLine(line); });
                    if (!live) return;
                    if (before.ids.length) setProfile((now) => ({ ...now, seen: [...new Set([...(now.seen || []), ...before.ids])] }));
                }
                setSceneTitle(null);
                setRacePhase('countdown');
                setCountdown(3);
            },
            onProgress: (fraction) => { if (live) setLoadFraction(fraction); },
            onHUD: (data) => { if (live) setHud(data); },
            onFinish: async (raceResult) => {
                if (!live) return;
                const outcome = applyRaceResult(profileRef.current, raceResult, setup);
                profileRef.current = outcome.profile;
                setProfile(outcome.profile);
                setResult({ ...raceResult, summary: outcome.summary });
                const won = raceResult.position === 1 && !raceResult.busted;
                const after = sceneAfter(setup.event, won);
                if (after.length) {
                    // The boss has something to say, there on the grid.
                    music.play(won ? 'triumph' : 'tension', { loop: !won });
                    setRacePhase('scene');
                    await gameRef.current?.playScene(after, (line) => { if (live) setSceneLine(line); });
                    if (!live) return;
                    if (won) setProfile((now) => ({ ...now, seen: [...new Set([...(now.seen || []), after[0].id.replace(/-\d+$/, '')])] }));
                } else if (setup.rules?.type === 'pursuit') gameRef.current?.signOff(raceResult.busted ? 'busted' : 'escaped');
                else gameRef.current?.signOff(won || (outcome.summary.stars || 0) >= 2 ? 'win' : 'lose');
                if (outcome.summary.mode === 'career') uiAudio.stars(outcome.summary.stars);
                else uiAudio.finish(raceResult.position);
                setRacePhase('results');
                setScreen('result');
            },
            onPictureTrouble: () => { if (live) { setNotice('One moment: getting the 3D picture back.'); setRacePhase('waiting'); } },
            onPictureLost: (reason, state, restored) => {
                if (!live) return;
                lossesRef.current += 1;
                const lightest = lighterRef.current === 'low' || settingsRef.current.quality === 'low';
                if (lossesRef.current > 4 || (lightest && reason === 'black')) {
                    setNotice('');
                    setGameError('This browser stopped drawing the 3D picture, even on the lightest graphics. Close other tabs and apps, or open the game in Chrome or Safari itself rather than inside another app.');
                    setRacePhase('error');
                    return;
                }
                // Carry on from the same place on a fresh canvas. The first time a picture is taken away
                // and handed back the graphics stay as they are; after that they get lighter.
                const lighter = !lightest && (reason === 'black' || !restored || lossesRef.current > 1);
                if (lighter) lighterRef.current = 'low';
                setNotice(`The 3D picture was lost for a moment. ${state ? 'Carrying on from where you were' : 'Starting again'}${lighter ? ', with lighter graphics' : ''}.`);
                startRace({ ...setup, scenes: false, resume: state });
            },
            onError: (error) => {
                if (!live) return;
                setGameError(error?.no3d ? 'This browser has 3D graphics turned off or does not offer them, so races cannot be drawn. Open the game in an up-to-date Chrome, Safari, Edge or Firefox. If you are already in one, turn on graphics (hardware) acceleration in its settings.' : error?.message || 'The race scene could not be loaded.');
                setRacePhase('error');
            }
        });
        gameRef.current = game;
        return () => {
            live = false;
            game.dispose();
            gameRef.current = null;
        };
    }, [screen, raceSession, setup, startRace]);

    useEffect(() => {
        if (!notice || racePhase !== 'running') return undefined;
        const timer = window.setTimeout(() => setNotice(''), 6000);
        return () => window.clearTimeout(timer);
    }, [notice, racePhase]);

    useEffect(() => {
        if (screen !== 'race' || racePhase !== 'countdown' || askTurn) return undefined;
        let live = true;
        // Each count waits for a real frame, so the numbers never run over a picture that is not there.
        const timer = window.setTimeout(async () => {
            await gameRef.current?.nextPicture();
            if (!live) return;
            if (countdown > 1) {
                gameRef.current?.countBeep();
                setCountdown(countdown - 1);
            } else {
                setCountdown(0);
                setRacePhase('running');
                gameRef.current?.setPaused(false);
            }
        }, 850);
        return () => { live = false; window.clearTimeout(timer); };
    }, [screen, racePhase, countdown, askTurn]);

    const pauseRace = useCallback(() => {
        setRacePhase('paused');
        gameRef.current?.setPaused(true);
    }, []);

    // Turned upright in the middle of a race: hold it there.
    useEffect(() => { if (askTurn && racePhase === 'running') pauseRace(); }, [askTurn, racePhase, pauseRace]);

    const resumeRace = useCallback(() => {
        gameRef.current?.setPaused(false);
        setRacePhase('running');
    }, []);

    // The pause key and the gamepad Start button toggle.
    const togglePause = useCallback(() => {
        if (racePhase === 'running') pauseRace();
        else if (racePhase === 'paused') resumeRace();
    }, [racePhase, pauseRace, resumeRace]);

    const press = useRaceInput({
        active: screen === 'race' && INPUT_PHASES.includes(racePhase),
        running: screen === 'race' && racePhase === 'running',
        gameRef,
        keys: settings.keys,
        onPause: togglePause,
        autoGas: touch && settings.autoGas
    });
    usePhoneRace(screen === 'race');

    // Pause when the tab is hidden so the race does not run on unseen.
    useEffect(() => {
        if (screen !== 'race' || racePhase !== 'running') return undefined;
        const handleVisibility = () => { if (document.hidden) pauseRace(); };
        document.addEventListener('visibilitychange', handleVisibility);
        return () => document.removeEventListener('visibilitychange', handleVisibility);
    }, [screen, racePhase, pauseRace]);

    const exitRace = (nextScreen) => {
        // The race effect's cleanup disposes the game exactly once when the screen changes.
        setRacePhase('idle');
        setHud(null);
        setScreen(nextScreen);
    };

    // Where a race was entered from, for the quit and back buttons.
    const advanceScene = useCallback(() => gameRef.current?.advanceScene(false), []);
    const skipScene = useCallback(() => gameRef.current?.advanceScene(true), []);

    const lobby = setup?.mode === 'career' ? 'career' : setup?.mode === 'cup' ? 'cups' : 'courses';

    const continueFromResult = () => {
        if (result?.summary.cup && !result.summary.cup.finished) {
            // Straight into the next round with the same machine.
            const cup = result.summary.cup.cup;
            const round = result.summary.cup.round;
            const cupTrack = trackById(cup.tracks[round]);
            startRace({ ...setup, resume: null, track: cupTrack, rules: cupRace(cup, round), title: cupTrack.name, label: `${cup.name} · ROUND ${round + 1} OF ${cup.tracks.length}` });
            return;
        }
        setScreen(lobby);
    };

    // One step back from wherever the player is. Escape and the browser's Back button both
    // do this, so neither ever drops the player out of the game from a menu.
    const goBack = () => {
        if (screen === 'race') {
            if (racePhase === 'scene') skipScene();
            else if (racePhase === 'running') pauseRace();
            else if (racePhase === 'paused' || racePhase === 'error') exitRace(lobby);
            return;
        }
        if (screen === 'result') { continueFromResult(); return; }
        if (screen === 'garage') { setScreen(mode === 'career' ? 'career' : mode === 'cup' ? 'cups' : 'home'); return; }
        if (screen === 'courses') { setScreen('garage'); return; }
        if (screen === 'story') { setScreen('career'); return; }
        if (screen !== 'home') setScreen('home');
    };
    const goBackRef = useRef(goBack);
    goBackRef.current = goBack;

    // Escape steps back through the menus (in a race it is the pause key, handled with the controls).
    useEffect(() => {
        if (screen === 'race' || screen === 'home') return undefined;
        const handleKey = (event) => {
            if (event.key !== 'Escape' || event.defaultPrevented || document.querySelector('[data-listening="true"]')) return;
            goBackRef.current();
        };
        window.addEventListener('keydown', handleKey);
        return () => window.removeEventListener('keydown', handleKey);
    }, [screen]);

    // The browser's Back button: away from the home screen there is always one history entry
    // of ours to consume, so Back means "back one screen" until the player is home again.
    useEffect(() => {
        if (screen === 'home') return undefined;
        if (!window.history.state?.trl) window.history.pushState({ trl: true }, '');
        const handlePop = () => { goBackRef.current(); };
        window.addEventListener('popstate', handlePop);
        return () => window.removeEventListener('popstate', handlePop);
    }, [screen, racePhase]);

    const selectVehicle = (item) => {
        setVehicleId(item.id);
        setPaint(item.defaultPaint);
    };

    const selectCareerEvent = (id) => {
        const item = findEvent(id);
        setEventId(id);
        if (item?.vehicleType) {
            setCategory(item.vehicleType);
            if (vehicle.type !== item.vehicleType) {
                const next = ROAD_VEHICLES.find((entry) => entry.type === item.vehicleType && ownsVehicle(profile, entry.id))
                    || ROAD_VEHICLES.find((entry) => entry.type === item.vehicleType);
                if (next) selectVehicle(next);
            }
        }
        if (item?.trackId) preloadRace({ trackId: item.trackId });
    };

    // A cup belongs to a league: have one of its machines ready.
    const enterCup = (cupId) => {
        const wanted = CUPS.find((cup) => cup.id === cupId)?.league;
        if (wanted && vehicle.type !== wanted) selectCategory(wanted);
        else if (wanted) setCategory(wanted);
        openGarage('cup');
    };

    const selectCategory = (item) => {
        setCategory(item);
        const first = ROAD_VEHICLES.find((entry) => entry.type === item && ownsVehicle(profile, entry.id)) || ROAD_VEHICLES.find((entry) => entry.type === item);
        if (first) selectVehicle(first);
    };

    const continueLabel = mode === 'career' ? 'START EVENT' : mode === 'cup' ? 'START ROUND' : mode === 'quick' ? 'PICK A ROUTE' : 'DONE';
    const leaveGarage = () => {
        if (mode === 'quick') setScreen('courses');
        else if (mode === 'garage') setScreen('home');
        else launch();
    };

    return (
        <main ref={appShellRef} className={`app-shell ${screen === 'race' ? 'app-racing' : ''}`}>
            {intro && <StudioIntro volume={settings.music > 0 ? Math.min(1, settings.music * 1.5) : 0} onDone={endIntro} />}
            {screen === 'home' && (
                <HomeScreen profile={profile} vehicle={vehicle} paint={paint} keys={settings.keys}
                    onCareer={(id) => { setLeague(id); setScreen('career'); }} onCups={() => setScreen('cups')} onQuickRace={() => openGarage('quick')}
                    onGarage={() => openGarage('garage')} onRecords={() => setScreen('records')} onSettings={() => setScreen('settings')} />
            )}
            {screen === 'career' && (
                <CareerScreen key={league} profile={profile} league={league} onLeague={setLeague} onStory={() => setScreen('story')} selectedId={eventId} onSelect={selectCareerEvent}
                    onBack={() => setScreen('home')} onBuild={() => {
                        const item = findEvent(eventId);
                        if (item?.vehicleType) setCategory(item.vehicleType);
                        openGarage('career');
                    }} />
            )}
            {screen === 'cups' && (
                <CupsScreen profile={profile} onBack={() => setScreen('home')}
                    onStart={(cupId) => { setProfile((current) => startCup(current, cupId)); enterCup(cupId); }}
                    onContinue={() => enterCup(activeCup.id)} onAbandon={() => setProfile(abandonCup)} />
            )}
            {screen === 'garage' && (
                <GarageScreen profile={profile} continueLabel={continueLabel} vehicle={vehicle} paint={paint} category={category} lockedCategory={mode === 'career' ? findEvent(eventId)?.vehicleType : mode === 'cup' ? activeCup?.league : null} upgrades={vehicleUpgrades}
                    onCategory={selectCategory} onVehicle={selectVehicle} onPaint={setPaint}
                    onUpgrade={(key) => { uiAudio.buy(); setProfile((current) => buyUpgrade(current, vehicleId, key)); }}
                    onBuy={(id) => { uiAudio.buy(); setProfile((current) => buyVehicle(current, id)); }}
                    onBack={() => setScreen(mode === 'career' ? 'career' : mode === 'cup' ? 'cups' : 'home')} onContinue={leaveGarage} />
            )}
            {screen === 'courses' && (
                <CourseScreen profile={profile} vehicle={vehicle} track={track} mixed={mixed} condition={condition} eventKind={eventKind}
                    onEventKind={(kind) => { setEventKind(kind); if (kind === STREET && !track.streetRoute) setTrackId(STREET_ROUTES[0].id); }} onMixed={setMixed} onCondition={setCondition}
                    onTrack={(id) => { setTrackId(id); preloadRace({ trackId: id }); }} onBack={() => setScreen('garage')} onStart={launch} />
            )}
            {screen === 'race' && setup && (
                <RaceScreen hostRef={gameHostRef} phase={racePhase} countdown={countdown} hud={hud} vehicle={setup.vehicle} track={setup.track}
                    label={setup.label} title={setup.title} rule={setup.rule} progress={loadFraction} minimapPath={minimapPath} error={gameError} keys={settings.keys} touch={touch} steering={settings.steering} autoGas={settings.autoGas} askTurn={askTurn} onStayUpright={() => setStayUpright(true)} notice={notice} press={press}
                    line={sceneLine} sceneTitle={sceneTitle} subtitles={settings.subtitles} onAdvance={advanceScene} onSkip={skipScene}
                    onPause={pauseRace} onResume={resumeRace} onRestart={() => startRace(setup && { ...setup, scenes: false, resume: null })} onQuit={() => exitRace('home')} onBackToRoutes={() => exitRace(lobby)} />
            )}
            {screen === 'result' && result && (
                <ResultScreen result={result} profile={profile} onContinue={continueFromResult} onRetry={() => startRace({ ...setup, scenes: false, resume: null })}
                    onGarage={() => openGarage('garage')} onHome={() => setScreen('home')} />
            )}
            {screen === 'story' && <StoryScreen profile={profile} league={league} onBack={() => setScreen('career')} />}
            {screen === 'records' && <RecordsScreen profile={profile} onBack={() => setScreen('home')} onRace={() => setScreen('career')} />}
            {screen === 'settings' && <SettingsScreen settings={settings} onChange={setSettings} onBack={() => setScreen('home')} />}
        </main>
    );
}
