import { useEffect, useState } from 'react';
import { ALL_EVENTS, CAREER_TIERS, STREET, TRACK_LENGTHS, EVENT_TYPES, DRIVING_STYLES, LEAGUES, eventLaps, eventUnlocked, leagueStars, leagueTiers, tierLock, tierStars, tierUnlocked, trackById, trialTargets, vehicleById } from '../game/data/career';
import { SetupHeader, Stars, Wallet } from '../components/Chrome';
import { CONDITIONS } from '../game/data/conditions';
import { pad2 } from '../utils/format';

// What three stars take, in words, for the launch bar.
function goalLine(item) {
    switch (item.type) {
        case 'timeTrial': { const [one, two, three] = trialTargets(item); return `★ ${one}s · ★★ ${two}s · ★★★ ${three}s`; }
        case 'drift': return `★ ${item.targets[0]} · ★★ ${item.targets[1]} · ★★★ ${item.targets[2]} drift points`;
        case 'takedown': return `★ ${item.targets[0]} · ★★ ${item.targets[1]} · ★★★ ${item.targets[2]} takedowns in ${item.timeLimit || 120}s`;
        case 'pursuit': return '★ finish · ★★ one wreck · ★★★ no wrecks';
        case 'duel': return '★ finish · ★★ within 3s · ★★★ win';
        case 'elimination': return '★ last four · ★★ last two · ★★★ last one running';
        default: return '★ third · ★★ second · ★★★ win';
    }
}

export default function CareerScreen({ profile, league, onLeague, selectedId, onSelect, onBack, onBuild, onStory }) {
    const stars = profile.stars;
    const info = LEAGUES[league];
    const tiers = leagueTiers(league);
    const indexOf = (tier) => CAREER_TIERS.indexOf(tier);
    const total = leagueStars(league, stars);
    const lastOpen = tiers.filter((tier) => tierUnlocked(indexOf(tier), stars)).pop() || tiers[0];
    const chosen = tiers.find((tier) => tier.events.some((item) => item.id === selectedId) && tierUnlocked(indexOf(tier), stars)) || lastOpen;
    const [tierId, setTierId] = useState(chosen.id);
    const tier = tiers.find((item) => item.id === tierId) || lastOpen;
    const tierIndex = indexOf(tier);
    const open = tierUnlocked(tierIndex, stars);
    const beaten = profile.bosses.includes(tier.id);
    const boss = tier.crew.boss;
    const selected = ALL_EVENTS.find((item) => item.tierIndex === tierIndex && item.id === selectedId && eventUnlocked(item, stars)) || null;
    // The next event to do is picked already, so the way into the garage is open from the start.
    const nextUp = open ? tier.events.find((item) => !stars[item.id] && eventUnlocked(item, stars)) : null;
    const suggestion = open && !selected ? (nextUp || tier.events[0]).id : null;
    useEffect(() => { if (suggestion) onSelect(suggestion); }, [suggestion]); // eslint-disable-line react-hooks/exhaustive-deps

    return (
        <section className="setup-screen career-screen">
            <SetupHeader back="LEAGUE" onBack={onBack} eyebrow={`${info.name} · ${total} OF ${tiers.length * 18} STARS`} title={info.title}><Wallet profile={profile} /></SetupHeader>
            <div className="league-bar">
                <div className="league-switch">
                    {Object.values(LEAGUES).map((item) => (
                        <button key={item.id} className={item.id === league ? 'active' : ''} style={{ '--league': item.colour }} onClick={() => onLeague(item.id)}>
                            <b>{item.id === 'CAR' ? 'CARS' : 'BIKES'}</b><span>{item.title}</span>
                        </button>
                    ))}
                </div>
                <button className="button-secondary" onClick={onStory}>STORY JOURNAL</button>
            </div>
            <div className="tier-tabs">
                {tiers.map((item, index) => {
                    const unlocked = tierUnlocked(indexOf(item), stars);
                    return (
                        <button key={item.id} className={`${item === tier ? 'active' : ''} ${unlocked ? '' : 'locked'}`} disabled={!unlocked} onClick={() => setTierId(item.id)}>
                            <small>CHAPTER {pad2(index + 1)}</small><b>{item.name}</b>
                            <span>{unlocked ? `${tierStars(indexOf(item), stars)} / 18 ★` : `LOCKED · ${tierLock(indexOf(item), stars)}`}</span>
                        </button>
                    );
                })}
            </div>
            <div className="story-intro crew-intro" style={{ '--crew': tier.crew.colour }}>
                <div><span>RIVAL CREW · {tier.crew.name}</span><h2>{beaten ? `${boss.name} is beaten` : `Boss: ${boss.name}`}</h2><p>{open ? tier.story : `Locked: ${tierLock(tierIndex, stars).toLowerCase()}.`}</p></div>
                <b>{DRIVING_STYLES[boss.style].label}<small>{vehicleById(boss.vehicleId).name.toUpperCase()} · {beaten ? 'DEFEATED' : boss.prize ? `¢${boss.prize.toLocaleString()} IF YOU WIN` : 'YOURS IF YOU WIN'}</small></b>
            </div>
            <div className="story-grid event-grid">
                {tier.events.map((raw, index) => {
                    const item = ALL_EVENTS.find((entry) => entry.id === raw.id);
                    const track = trackById(item.trackId);
                    const earned = stars[item.id] || 0;
                    const ready = eventUnlocked(item, stars);
                    return (
                        <button key={item.id} className={`story-card ${item.id === selectedId ? 'selected' : ''} ${ready ? '' : 'locked'}`} disabled={!ready} onClick={() => onSelect(item.id)} style={{ '--course-tone': track.tone, '--course-sky': track.sky }}>
                            <div className="story-card-art photo" style={{ backgroundImage: `url(${import.meta.env.BASE_URL}cards/${track.id}.jpg)` }}><span>EVENT {pad2(index + 1)} · {EVENT_TYPES[item.type].label}</span><b><Stars count={earned} /></b></div>
                            <div className="story-card-copy"><small>{track.name} · {CONDITIONS[item.condition].label.toUpperCase()}</small><strong>{item.name}</strong><p>{item.brief}</p><div><span>{item.type === 'takedown' ? `${item.timeLimit || 120} SECONDS` : item.type === 'elimination' ? 'LAST ONE RUNNING' : item.eventKind === STREET ? `${(TRACK_LENGTHS[item.trackId] * eventLaps(item) / 1000).toFixed(1)} KM RUN · TRAFFIC` : `${eventLaps(item)} ${eventLaps(item) === 1 ? 'LAP' : 'LAPS'}`}</span><span>{earned === 3 ? 'MASTERED' : earned ? 'CLEARED' : !ready ? `LOCKED · FINISH EVENT ${pad2(index)}` : 'NEXT UP'}</span></div></div>
                        </button>
                    );
                })}
            </div>
            <div className="story-launch">
                <div><span>{selected ? `${EVENT_TYPES[selected.type].label} · ${EVENT_TYPES[selected.type].rule}` : 'CHOOSE AN EVENT'}</span><b>{selected ? `${selected.name} · ${goalLine(selected)}` : 'A star on each event opens the next one.'}</b></div>
                <button className="button-primary" disabled={!selected || !open} onClick={onBuild}>{!open ? `LOCKED · ${tierLock(tierIndex, stars)}` : selected ? <>BUILD YOUR RIDE <span>↗</span></> : 'PICK AN EVENT FIRST'}</button>
            </div>
        </section>
    );
}
