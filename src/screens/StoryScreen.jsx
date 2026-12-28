import { useEffect, useState } from 'react';
import { LEAGUES } from '../game/data/career';
import { CAST, scene, storyIndex } from '../game/data/story';
import { voice } from '../game/audio/voice';
import { SetupHeader } from '../components/Chrome';

// Everything said so far in a campaign, to read or hear again.
export default function StoryScreen({ profile, league, onBack }) {
    const [playing, setPlaying] = useState(null);
    useEffect(() => () => voice.stop(), []);
    const play = async (id, from = 0) => {
        const lines = scene(id);
        for (let i = from; i < lines.length; i += 1) {
            setPlaying(lines[i].id);
            const turn = lines[i].id;
            await voice.say(lines[i]);
            let stopped = false;
            setPlaying((now) => { stopped = now !== turn; return now; });
            await Promise.resolve();
            if (stopped) return;
        }
        setPlaying(null);
    };
    const chapters = storyIndex(league).filter((item) => profile.seen?.includes(item.id));
    return (
        <section className="setup-screen story-screen">
            <SetupHeader back="CAREER" onBack={onBack} eyebrow={LEAGUES[league].name} title="STORY JOURNAL">{playing ? <button className="button-secondary" onClick={() => { setPlaying(null); voice.stop(); }}>STOP</button> : <span />}</SetupHeader>
            {!chapters.length && <p className="journal-empty">Nothing here yet. Start the first event of the campaign and the story begins.</p>}
            {chapters.map((item) => (
                <article key={item.id} className="journal-scene" style={{ '--crew': item.tier.crew.colour }}>
                    <header><h2>{item.title}</h2><button className="button-secondary" onClick={() => play(item.id)}>PLAY SCENE</button></header>
                    {scene(item.id).map((line, index) => (
                        <button key={line.id} className={`journal-line ${playing === line.id ? 'on' : ''}`} onClick={() => play(item.id, index)}><b>{CAST[line.who].name}</b><span>{line.text}</span></button>
                    ))}
                </article>
            ))}
        </section>
    );
}
