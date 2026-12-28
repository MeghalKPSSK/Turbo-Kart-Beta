import { useState } from 'react';

// Shown over a race while the phone is upright (mobile.css hides it otherwise).
export default function TurnPhone() {
    const [dismissed, setDismissed] = useState(false);
    if (dismissed) return null;
    return (
        <div className="turn-phone" role="status">
            <i />
            <b>TURN YOUR PHONE SIDEWAYS</b>
            <span>You see twice as much of the road.</span>
            <button onClick={() => setDismissed(true)}>RACE UPRIGHT</button>
        </div>
    );
}
