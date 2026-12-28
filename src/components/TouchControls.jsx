import { useEffect, useRef, useState } from 'react';
import './TouchControls.css';

// On-screen driving controls for phones and tablets. Each button holds its action for as long
// as a finger stays on it; pointer capture keeps it held if the finger slides off the edge.
function TouchButton({ action, label, className = '', press, children }) {
    const [held, setHeld] = useState(false);
    const down = (event) => {
        event.preventDefault();
        event.currentTarget.setPointerCapture?.(event.pointerId);
        setHeld(true);
        press(action, true);
    };
    const up = (event) => {
        event.preventDefault();
        setHeld(false);
        press(action, false);
    };
    return (
        <button
            type="button"
            className={`touch-button ${className} ${held ? 'held' : ''}`}
            aria-label={label}
            onPointerDown={down}
            onPointerUp={up}
            onPointerCancel={up}
            onLostPointerCapture={up}
            onContextMenu={(event) => event.preventDefault()}
        >{children}</button>
    );
}

const Arrow = ({ flip }) => <svg viewBox="0 0 24 24" aria-hidden="true" style={flip ? { transform: 'scaleX(-1)' } : undefined}><path d="M15.5 4 7 12l8.5 8" /></svg>;

// One thumb across both arrows: sliding from left to right changes direction without lifting.
function SteerButtons({ press }) {
    const [side, setSide] = useState(0);
    const now = useRef(0);
    const turn = (next) => {
        if (next === now.current) return;
        if (now.current) press(now.current < 0 ? 'left' : 'right', false);
        if (next) press(next < 0 ? 'left' : 'right', true);
        now.current = next;
        setSide(next);
    };
    const read = (event) => {
        event.preventDefault();
        const box = event.currentTarget.getBoundingClientRect();
        turn(event.clientX < box.left + box.width / 2 ? -1 : 1);
    };
    const end = (event) => { event.preventDefault(); turn(0); };
    return (
        <div className="touch-arrows" role="group" aria-label="Steer"
            onPointerDown={(event) => { event.currentTarget.setPointerCapture?.(event.pointerId); read(event); }}
            onPointerMove={(event) => { if (now.current) read(event); }}
            onPointerUp={end} onPointerCancel={end} onLostPointerCapture={end} onContextMenu={(event) => event.preventDefault()}>
            <span className={side < 0 ? 'held' : ''}><Arrow /></span><span className={side > 0 ? 'held' : ''}><Arrow flip /></span>
        </div>
    );
}

const REACH = 62;        // how far a thumb slides for full lock, in CSS pixels

function SteerSlide({ press }) {
    const start = useRef(null);
    const [thumb, setThumb] = useState(null);
    const move = (event) => {
        if (!start.current || event.pointerId !== start.current.id) return;
        event.preventDefault();
        let offset = event.clientX - start.current.x;
        // The centre follows a thumb that goes past the end, so turning back answers at once.
        if (Math.abs(offset) > REACH) { start.current.x += offset - Math.sign(offset) * REACH; offset = Math.sign(offset) * REACH; }
        const share = offset / REACH;
        press('steer', -Math.sign(share) * Math.abs(share) ** 1.35);
        setThumb({ x: start.current.x - start.current.left, y: start.current.y, offset });
    };
    const end = (event) => {
        if (!start.current || event.pointerId !== start.current.id) return;
        start.current = null;
        setThumb(null);
        press('steer', 0);
    };
    return (
        <div className="touch-slide" aria-label="Slide to steer"
            onPointerDown={(event) => {
                event.preventDefault();
                event.currentTarget.setPointerCapture?.(event.pointerId);
                const box = event.currentTarget.getBoundingClientRect();
                start.current = { id: event.pointerId, x: event.clientX, y: event.clientY - box.top, left: box.left };
                move(event);
            }}
            onPointerMove={move} onPointerUp={end} onPointerCancel={end} onContextMenu={(event) => event.preventDefault()}>
            {thumb
                ? <div className="slide-pad" style={{ left: thumb.x, top: thumb.y }}><i style={{ transform: `translateX(${thumb.offset}px)` }} /></div>
                : <div className="slide-pad idle"><Arrow /><i /><Arrow flip /></div>}
        </div>
    );
}

// Steering by turning the phone: how far its long edge is off level.
function TiltSteer({ press }) {
    useEffect(() => {
        let smooth = 0;
        const read = (event) => {
            if (event.beta === null || event.gamma === null) return;
            const angle = window.screen.orientation?.angle ?? window.orientation ?? 0;
            const beta = event.beta * Math.PI / 180, gamma = event.gamma * Math.PI / 180;
            // Gravity in the phone's own axes, then along the edge that is level just now.
            const gx = Math.cos(beta) * Math.sin(gamma), gy = -Math.sin(beta);
            const roll = angle === 90 ? -gy : angle === 270 || angle === -90 ? gy : gx;
            smooth += (Math.asin(Math.max(-1, Math.min(1, roll))) - smooth) * 0.35;
            const turn = Math.max(0, Math.abs(smooth) - 0.035) / 0.4;
            press('steer', -Math.sign(smooth) * Math.min(1, turn) ** 1.2);
        };
        window.addEventListener('deviceorientation', read);
        return () => { window.removeEventListener('deviceorientation', read); press('steer', 0); };
    }, [press]);
    return null;
}

export default function TouchControls({ press, steering = 'buttons', autoGas = true }) {
    return (
        <div className={`touch-controls ${autoGas ? 'auto' : 'manual'}`}>
            {steering === 'slide' ? <SteerSlide press={press} /> : steering === 'tilt' ? <TiltSteer press={press} /> : <SteerButtons press={press} />}
            <div className="touch-pedals">
                <TouchButton action="drift" label="Drift" className="drift" press={press}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 18c5 0 5-5 9-5s4-6 9-7M3 22c6 0 7-5 11-6s4-5 7-6" /></svg>DRIFT</TouchButton>
                <TouchButton action="boost" label="Nitro" className="nitro" press={press}><svg viewBox="0 0 24 24" aria-hidden="true"><path className="solid" d="M13.5 2 5 13.5h5.5L9 22l9.5-12.5H13z" /></svg>NITRO</TouchButton>
                <TouchButton action="brake" label="Brake" className="brake" press={press}>BRAKE</TouchButton>
                {!autoGas && <TouchButton action="accelerate" label="Accelerate" className="gas" press={press}>GAS</TouchButton>}
            </div>
            <TouchButton action="reset" label="Put me back on the road" className="touch-reset" press={press}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12a7 7 0 1 0 2.5-5.4M5 4v4.5h4.5" /></svg></TouchButton>
        </div>
    );
}
