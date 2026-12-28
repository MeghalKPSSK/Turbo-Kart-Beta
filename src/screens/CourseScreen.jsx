import { ROAD_TRACKS } from '../game/data/roadRacing';
import { CONDITIONS, TRACK_CONDITIONS } from '../game/data/conditions';
import { CreditChip, SetupHeader } from '../components/Chrome';
import { pad2 } from '../utils/format';

// Quick Race: the route, the weather, and the only place in the game where bikes and cars can
// share a grid, if the player asks for it.
export default function CourseScreen({ profile, vehicle, track, mixed, condition, onMixed, onCondition, onTrack, onBack, onStart }) {
    const plural = vehicle.type === 'CAR' ? 'CARS' : 'BIKES';
    return (
        <section className="setup-screen course-screen">
            <SetupHeader back="GARAGE" onBack={onBack} eyebrow="QUICK RACE" title="CHOOSE YOUR ROAD"><CreditChip credits={profile.credits} /></SetupHeader>
            <div className="race-options">
                <div><span>THE GRID</span>
                    <div className="segmented-control">
                        <button className={mixed ? '' : 'active'} onClick={() => onMixed(false)}>{plural} ONLY</button>
                        <button className={mixed ? 'active' : ''} onClick={() => onMixed(true)}>MIXED</button>
                    </div>
                </div>
                <div><span>CONDITIONS</span>
                    <div className="segmented-control">
                        <button className={condition ? '' : 'active'} onClick={() => onCondition(null)}>USUAL</button>
                        {Object.entries(CONDITIONS).map(([id, item]) => <button key={id} className={condition === id ? 'active' : ''} onClick={() => onCondition(id)}>{item.label.toUpperCase()}</button>)}
                    </div>
                </div>
                <div className="course-loadout"><span>{vehicle.type}</span><b>{vehicle.name}</b></div>
            </div>
            <div className="course-grid">
                {ROAD_TRACKS.map((item, index) => (
                    <button key={item.id} className={`course-card ${item.id === track.id ? 'selected' : ''}`} style={{ '--course-tone': item.tone, '--course-sky': item.sky }} onClick={() => onTrack(item.id)}>
                        <div className="course-card-art photo" style={{ backgroundImage: `url(${import.meta.env.BASE_URL}cards/${item.id}.jpg)` }}><span className="course-number">{pad2(index + 1)}</span><span className="course-grade">{item.grade}</span></div>
                        <div className="course-info"><small>{item.region} · {item.biome}</small><b>{item.name}</b><p>{item.description}</p><div><span>{item.laps} {item.laps === 1 ? 'LAP' : 'LAPS'}</span><span>{CONDITIONS[TRACK_CONDITIONS[item.id]].label.toUpperCase()}</span></div></div>
                    </button>
                ))}
            </div>
            <div className="course-launch-bar"><div><span>{mixed ? 'MIXED GRID · CARS AND BIKES' : `${plural} ONLY`}</span><b>{track.name}</b></div><button className="button-primary" onClick={onStart}>ENTER THE RACE <span>↗</span></button></div>
        </section>
    );
}
