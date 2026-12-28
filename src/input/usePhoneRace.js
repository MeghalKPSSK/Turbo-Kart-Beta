import { useEffect } from 'react';
import { isTouchDevice } from '../state/settings';

// Takes over the whole screen, sideways, where the browser allows it (Android). It has to be
// called from a tap. iPhones only do this for a game added to the home screen.
export function fillPhone() {
    if (!isTouchDevice() || document.fullscreenElement) return;
    const page = document.documentElement;
    const request = page.requestFullscreen || page.webkitRequestFullscreen;
    try {
        Promise.resolve(request?.call(page, { navigationUI: 'hide' })).then(() => window.screen.orientation?.lock?.('landscape')).catch(() => {});
    } catch { /* not offered here */ }
}

// iPhones ask before a page may read how the phone is held, and only from a tap.
export function askForTilt() {
    const Motion = window.DeviceOrientationEvent;
    return Motion?.requestPermission ? Motion.requestPermission().catch(() => 'denied') : Promise.resolve('granted');
}

// While a race is on, the screen does not dim or lock.
export function usePhoneRace(racing) {
    useEffect(() => {
        if (!racing || !navigator.wakeLock) return undefined;
        let lock = null;
        let live = true;
        const hold = () => {
            if (document.hidden) return;
            navigator.wakeLock.request('screen').then((held) => { if (live) lock = held; else held.release(); }).catch(() => {});
        };
        hold();
        document.addEventListener('visibilitychange', hold);
        return () => {
            live = false;
            document.removeEventListener('visibilitychange', hold);
            lock?.release().catch(() => {});
        };
    }, [racing]);
}
