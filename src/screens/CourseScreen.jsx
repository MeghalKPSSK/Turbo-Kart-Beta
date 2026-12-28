import { ROAD_TRACKS } from '../game/data/roadRacing';
import { CONDITIONS, TRACK_CONDITIONS } from '../game/data/conditions';
import { CLOSED, STREET, STREET_ROUTES, TRACK_LENGTHS } from '../game/data/career';
import { CreditChip, SetupHeader } from '../components/Chrome';
import { pad2 } from '../utils/format';

// Quick Race: the route, the weather, and the only place in the game where bikes and cars can
// share a grid, if the player asks for it.
export default function CourseScreen({ profile, vehicle, track, mixed, condition, eventKind, onEventKind, onMixed, onCondition, onTrack, onBack, onStart }) {
    const plural = vehicle.type === 'CAR' ? 'CARS' : 'BIKES';
    const street = eventKind === STREET;
    const roads = street ? STREET_ROUTES : ROAD_TRACKS;
    return (
        <section className="setup-screen course-screen">
            <SetupHeader back="GARAGE" onBack={onBack} eyebrow="QUICK RACE" title="CHOOSE YOUR ROAD"><CreditChip credits={profile.credits} /></SetupHeader>
            <div className="race-options">
                <div><span>THE EVENT</span>
                    <div className="segmented-control">
                        <button className={street ? '' : 'active'} onClick={() => onEventKind(CLOSED)}>CLOSED CIRCUIT</button>
                        <button className={street ? 'active' : ''} onClick={() => onEventKind(STREET)}>STREET RACE</button>
                    </div>
                </div>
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
                {roads.map((item, index) => (
                    <button key={item.id} className={`course-card ${item.id === track.id ? 'selected' : ''}`} style={{ '--course-tone': item.tone, '--course-sky': item.sky }} onClick={() => onTrack(item.id)}>
                        <div className="course-card-art photo" style={{ backgroundImage: `url(${import.meta.env.BASE_URL}cards/${item.id}.jpg)` }}><span className="course-number">{pad2(index + 1)}</span><span className="course-grade">{item.grade}</span></div>
                        <div className="course-info"><small>{item.region} · {street ? 'OPEN ROAD, TRAFFIC' : item.biome}</small><b>{item.name}</b><p>{item.description}</p><div><span>{street ? `${(TRACK_LENGTHS[item.id] * item.laps / 1000).toFixed(1)} KM RUN` : `${item.laps} ${item.laps === 1 ? 'LAP' : 'LAPS'}`}</span><span>{CONDITIONS[TRACK_CONDITIONS[item.id]].label.toUpperCase()}</span></div></div>
                    </button>
                ))}
            </div>
            <div className="course-launch-bar"><div><span>{street ? 'STREET RACE · ' : 'CLOSED CIRCUIT · '}{mixed ? 'MIXED GRID · CARS AND BIKES' : `${plural} ONLY`}</span><b>{track.name}</b></div><button className="button-primary" onClick={onStart}>ENTER THE RACE <span>↗</span></button></div>
        </section>
    );
}
