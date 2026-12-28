import { useState } from 'react';
import { ROAD_TRACKS, ROAD_VEHICLES } from '../game/data/roadRacing';
import RoadVehiclePreview from '../components/RoadVehiclePreview';
import { CreditChip } from '../components/Chrome';
import { pad2 } from '../utils/format';
import { isTouchDevice, keyLabel } from '../state/settings';
import { ALL_EVENTS, CUPS, LEAGUES, leagueStars, totalStars } from '../game/data/career';

export default function HomeScreen({ profile, vehicle, paint, keys, onCareer, onCups, onQuickRace, onGarage, onRecords, onSettings }) {
    const [showTips, setShowTips] = useState(false);
    const key = (action) => keyLabel(keys[action][0]);
    return (
        <section className="home-screen">
            <header className="topbar">
                <div className="brand-lockup"><span className="brand-mark">TR</span><span>TURBO <b>ROAD LEAGUE</b></span></div>
                <div className="topbar-meta"><span className="season-tag">SEASON 01 · MERIDIAN</span><CreditChip credits={profile.credits} /><button className="topbar-settings" onClick={onSettings}>SETTINGS</button></div>
            </header>
            <div className="home-hero">
                <div className="hero-copy">
                    <div className="eyebrow"><i /> THE ROAD IS YOURS TO TAKE</div>
                    <h1>OWN THE<br /><em>ROAD.</em></h1>
                    <p>Two leagues, two stories. Cars race cars and bikes race bikes, through a city that never closes its roads quite early enough.</p>
                    <div className="league-cards">
                        {Object.values(LEAGUES).map((league) => (
                            <button key={league.id} className="league-card" style={{ '--league': league.colour, backgroundImage: `linear-gradient(180deg, rgba(8,12,15,0) 20%, rgba(8,12,15,.94) 62%), url(${import.meta.env.BASE_URL}cards/story_${league.id.toLowerCase()}.jpg)` }} onClick={() => onCareer(league.id)}>
                                <small>{league.id === 'CAR' ? 'CAR CAMPAIGN' : 'BIKE CAMPAIGN'} · {leagueStars(league.id, profile.stars)} / 72 ★</small>
                                <b>{league.title}</b><span>{league.blurb}</span>
                                <em>{leagueStars(league.id, profile.stars) ? 'CONTINUE' : 'BEGIN'} ↗</em>
                            </button>
                        ))}
                    </div>
                    <div className="home-actions">
                        <button className="button-secondary" onClick={onQuickRace}>QUICK RACE</button>
                        <button className="button-secondary" onClick={onCups}>TOURNAMENTS</button>
                    </div>
                    <button className="text-button" onClick={() => setShowTips((current) => !current)}>{showTips ? 'CLOSE RIDER GUIDE' : 'RACE CONTROLS + RULES'} <span>＋</span></button>
                    {showTips && <div className="home-tips">
                        {isTouchDevice()
                            ? 'Your thumbs do it all: steer on the left, nitro, brake and drift on the right. The car accelerates by itself. In Settings you can slide or tilt to steer, or get a gas pedal.'
                            : `${key('accelerate')} accelerate · ${key('brake')} brake, then reverse · ${key('left')}/${key('right')} steer · hold ${key('boost')} for nitro · ${key('drift')} while steering drifts · ${key('reset')} puts you back on the road. On a gamepad: left stick, triggers, A for nitro, X to drift.`}
                        <br /><b>Go faster:</b> tap nitro the instant the lights go out for a perfect start. Sit behind a rival for a slipstream, then pull out and pass. On open street races, skim past traffic for near-miss nitro. Ram rivals for takedowns.
                    </div>}
                    <div className="home-stats"><div><b>{pad2(ROAD_TRACKS.length)}</b><span>ROUTES</span></div><i /><div><b>{pad2(ROAD_VEHICLES.length)}</b><span>VEHICLES</span></div><i /><div><b>{pad2(totalStars(profile.stars))}</b><span>CAREER STARS</span></div></div>
                </div>
                <div className="home-machine-wrap">
                    <div className="hero-vehicle-halo" />
                    <RoadVehiclePreview vehicle={vehicle} paint={paint} className="hero-vehicle" />
                    <div className="hero-sweep-line" />
                    <div className="hero-model-label"><span>GARAGE SPOTLIGHT</span><b>{vehicle.name}</b><small>{vehicle.type} · YOUR MACHINE</small></div>
                    <button className="hero-garage-link" onClick={onGarage}>CHANGE VEHICLE <span>→</span></button>
                </div>
            </div>
            <div className="home-footer">
                <div><span className="live-dot" /> CAREER OPEN</div>
                <p>TWO CAMPAIGNS · {ALL_EVENTS.length} EVENTS · {CUPS.length} CUPS</p>
                <button onClick={onRecords}>RACE RECORDS ↗</button>
            </div>
        </section>
    );
}
