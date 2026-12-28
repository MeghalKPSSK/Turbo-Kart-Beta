import { useCallback, useEffect, useRef, useState } from 'react';
import { wakeAudio } from '../game/audio/context';
import './StudioIntro.css';

const BASE = import.meta.env?.BASE_URL || '/';

// The Lunara Studios and Phoenix Dragon Games logos, once per visit. Browsers only allow sound
// after a click, so it waits for one; from then on any key or click skips to the menu.
export default function StudioIntro({ volume, onDone }) {
    const video = useRef(null);
    const began = useRef(0);
    const [playing, setPlaying] = useState(false);

    const press = useCallback(() => {
        const film = video.current;
        if (!began.current && film && !film.error) {
            began.current = performance.now();
            setPlaying(true);
            wakeAudio();
            film.volume = volume;
            film.play().catch(onDone);
        } else if (!began.current || performance.now() - began.current > 350) onDone();
    }, [volume, onDone]);

    useEffect(() => {
        const key = (event) => {
            if (event.repeat || event.metaKey || event.ctrlKey || event.altKey) return;
            event.preventDefault();
            event.stopPropagation();
            press();
        };
        window.addEventListener('keydown', key, true);
        return () => window.removeEventListener('keydown', key, true);
    }, [press]);

    // A connection too slow for the film must not keep anyone out of the game.
    useEffect(() => {
        if (!playing) return undefined;
        const timer = window.setInterval(() => {
            if (performance.now() - began.current > 6000 && !video.current?.currentTime) onDone();
        }, 500);
        return () => window.clearInterval(timer);
    }, [playing, onDone]);

    return (
        <button type="button" className={`studio-intro ${playing ? 'is-playing' : ''}`} onClick={press} aria-label={playing ? 'Skip the intro' : 'Start the game'}>
            <video ref={video} src={`${BASE}intro/studios.mp4`} poster={`${BASE}intro/wall.jpg`} preload="auto" playsInline disablePictureInPicture onEnded={onDone} />
            {playing ? <small>PRESS ANY KEY TO SKIP</small> : <span className="studio-start"><b>TURBO ROAD LEAGUE</b><i>CLICK TO START</i></span>}
        </button>
    );
}
