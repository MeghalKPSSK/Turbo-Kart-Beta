import { useEffect, useRef, useState } from 'react';
import { CAST } from '../game/data/story';

// Black bars, the chapter card and the subtitles over a story scene. Click or Space moves to
// the next line; Skip or Escape goes straight on.
export default function SceneOverlay({ line, title, subtitles, onAdvance, onSkip }) {
    const [card, setCard] = useState(Boolean(title));
    const handlers = useRef({ onAdvance, onSkip });
    useEffect(() => { handlers.current = { onAdvance, onSkip }; });
    useEffect(() => {
        const timer = window.setTimeout(() => setCard(false), 3600);
        return () => window.clearTimeout(timer);
    }, []);
    useEffect(() => {
        const key = (event) => {
            if (event.key === 'Escape') { event.preventDefault(); event.stopPropagation(); handlers.current.onSkip(); }
            else if ((event.key === ' ' || event.key === 'Enter') && !event.repeat) { event.preventDefault(); event.stopPropagation(); handlers.current.onAdvance(); }
        };
        window.addEventListener('keydown', key, true);
        return () => window.removeEventListener('keydown', key, true);
    }, []);
    const who = line ? CAST[line.who] : null;
    return (
        <div className="scene-overlay" onClick={onAdvance}>
            <div className="scene-bar top" /><div className="scene-bar bottom" />
            {title && <div className={`scene-card ${card ? 'on' : ''}`}><small>{title.kicker}</small><b>{title.name}</b></div>}
            {line && subtitles && (
                <div className="scene-line" key={line.id}>
                    <b>{who.name}{who.role && <small>{who.role}</small>}</b>
                    <p>{line.text}</p>
                </div>
            )}
            <button className="scene-skip" onClick={(event) => { event.stopPropagation(); onSkip(); }}>SKIP<kbd className="keys-only">ESC</kbd></button>
        </div>
    );
}
