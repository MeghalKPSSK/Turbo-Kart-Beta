import { useEffect, useState } from 'react';

const query = () => window.matchMedia('(orientation: portrait)');

// Whether the screen is taller than it is wide, kept up to date.
export function useUpright() {
    const [upright, setUpright] = useState(() => query().matches);
    useEffect(() => {
        const media = query();
        const change = () => setUpright(media.matches);
        media.addEventListener('change', change);
        change();
        return () => media.removeEventListener('change', change);
    }, []);
    return upright;
}
