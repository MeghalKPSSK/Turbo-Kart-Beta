"""Record every line of script.py, acted as acting.py says, and write the game's copy of the script.

    pip install "sherpa-onnx<2" numpy pyworld      (and ffmpeg)
    python3 tools/voice/record.py <kokoro-en-v0_19> <sherpa-onnx-pocket-tts-int8-2026-01-26> <sherpa-onnx-whisper-base.en> [part/parts]

The models: https://github.com/k2-fsa/sherpa-onnx/releases (tts-models, asr-models). Kokoro
(Apache 2.0) gives each character a voice, Pocket TTS by Kyutai (CC BY 4.0) performs the line in
that voice and the line's mood, and Whisper listens back so that a garbled take is never kept.
Lines already recorded are skipped unless their text, voice or mood has changed. To share the
work, run with 0/2 and 1/2 side by side, then once without a part to write the script.
"""
import fcntl
import hashlib
import json
import re
import subprocess
import sys
import tempfile
import wave
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from acting import MOODS, READ, mood  # noqa: E402
from script import B, CAST, R, S  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "public" / "voice"
DATA = ROOT / "src" / "game" / "data" / "script.json"
EFFECTS = {
    "clean": "highpass=f=70,acompressor=threshold=-20dB:ratio=3:attack=6:release=120:makeup=2,equalizer=f=3200:t=q:w=1:g=2",
    "tannoy": "highpass=f=260,lowpass=f=5200,acompressor=threshold=-22dB:ratio=5:makeup=3,aecho=0.8:0.5:70|130:0.22|0.12",
    "radio": "highpass=f=420,lowpass=f=3300,acompressor=threshold=-26dB:ratio=8:makeup=4,acrusher=bits=11:mix=0.25",
}


def lines():
    for scene, items in S.items():
        for i, item in enumerate(items):
            yield f"{scene}-{i + 1}", item[0], item[1], item[3] if len(item) > 3 else item[1], None
    for event, text in B.items():
        yield f"brief-{event}", "dell" if event.startswith("car") else "wren", text, text, None
    for who, groups in R.items():
        for group, texts in groups.items():
            for i, text in enumerate(texts):
                yield f"radio-{who}-{group}-{i + 1}", who, text, text, "radio"


def shaped(samples, rate, spread, shift):
    """The same words with a livelier melody: pitch range widened by `spread`, moved by `shift` semitones."""
    import pyworld as world
    x = np.asarray(samples, dtype=np.float64)
    f0, t = world.dio(x, rate)
    f0 = world.stonemask(x, f0, t, rate)
    envelope, noise = world.cheaptrick(x, f0, t, rate), world.d4c(x, f0, t, rate)
    on = f0 > 0
    middle = np.exp(np.log(f0[on]).mean())
    f0[on] = middle * (f0[on] / middle) ** spread * 2 ** (shift / 12)
    return world.synthesize(f0, envelope, noise, rate).astype(np.float32)


def melody(samples, rate):
    """Middle pitch in Hz and how far the voice travels, in semitones."""
    import pyworld as world
    f0, _ = world.dio(np.asarray(samples, dtype=np.float64), rate, frame_period=10)
    f0 = f0[f0 > 0]
    if len(f0) < 12:
        return 1.0, 0.0
    steps = 12 * np.log2(f0 / np.median(f0))
    return float(np.median(f0)), float(np.percentile(steps, 95) - np.percentile(steps, 5))


words = lambda text: re.sub(r"[^a-z0-9 ]", "", text.lower().replace("-", " ")).split()


def misread(said, wanted):
    """Share of the words that a listener (Whisper) got differently."""
    a, b = words(said), words(wanted)
    row = list(range(len(b) + 1))
    for i, x in enumerate(a, 1):
        last, row[0] = row[0], i
        for j, y in enumerate(b, 1):
            last, row[j] = row[j], min(row[j] + 1, row[j - 1] + 1, last + (x != y))
    return row[-1] / max(1, len(b))


def main():
    import sherpa_onnx as so
    base, pocket, ears = (Path(p) for p in sys.argv[1:4])
    part, parts = (int(v) for v in (sys.argv[4].split("/") if len(sys.argv) > 4 else "0/1".split("/")))
    reader = so.OfflineTts(so.OfflineTtsConfig(model=so.OfflineTtsModelConfig(
        kokoro=so.OfflineTtsKokoroModelConfig(model=str(base / "model.onnx"), voices=str(base / "voices.bin"), tokens=str(base / "tokens.txt"), data_dir=str(base / "espeak-ng-data")),
        num_threads=1), max_num_sentences=1))
    names = {"lm_flow": "int8.onnx", "lm_main": "int8.onnx", "encoder": "encoder.onnx", "decoder": "int8.onnx", "text_conditioner": "text_conditioner.onnx", "vocab_json": "vocab.json", "token_scores_json": "token_scores.json"}
    actor = so.OfflineTts(so.OfflineTtsConfig(model=so.OfflineTtsModelConfig(
        pocket=so.OfflineTtsPocketModelConfig(**{k: str(pocket / (f"{k}.{v}" if v == "int8.onnx" else v)) for k, v in names.items()}), num_threads=1)))
    listener = so.OfflineRecognizer.from_whisper(encoder=str(next(ears.glob("*encoder.int8.onnx"))), decoder=str(next(ears.glob("*decoder.int8.onnx"))), tokens=str(next(ears.glob("*tokens.txt"))), num_threads=1)
    OUT.mkdir(parents=True, exist_ok=True)
    INDEX = OUT / "index.json"
    load = lambda: json.loads(INDEX.read_text()) if INDEX.exists() else {}
    samples_of = {}

    def sample(who, feel):
        if (who, feel) not in samples_of:
            speaker, speed, pitch = CAST[who][2:5]
            text, pace, spread, shift, _ = MOODS[feel]
            read = reader.generate(text, sid=speaker, speed=speed * pace / pitch)
            clip = shaped(read.samples, read.sample_rate, spread, shift + 12 * np.log2(pitch))
            # Stop at a pause, not inside a word: the actor carries on from wherever this ends.
            hop = int(0.02 * read.sample_rate)
            level = np.sqrt((clip[:len(clip) // hop * hop].reshape(-1, hop) ** 2).mean(1))
            quiet = [i for i in range(int(2.6 / 0.02), min(len(level) - 5, int(5.4 / 0.02))) if level[i:i + 5].max() < level.max() * 0.06]
            clip = clip[:(quiet[-1] + 2) * hop] if quiet else clip
            samples_of[who, feel] = (np.concatenate([clip, np.zeros(int(0.12 * read.sample_rate), np.float32)]), read.sample_rate)
        return samples_of[who, feel]

    def save(path, samples, rate, feel, effect):
        loud = np.flatnonzero(np.abs(samples) > 0.024 * np.abs(samples).max())
        samples = samples[max(0, loud[0] - 900):loud[-1] + 3600] / np.abs(samples).max() * 0.9
        with tempfile.NamedTemporaryFile(suffix=".wav") as f:
            with wave.open(f.name, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
                w.writeframes((samples * 32000).astype(np.int16).tobytes())
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", f.name, "-af", f"{EFFECTS[effect]},loudnorm=I={MOODS[feel][4]}:TP=-1.5:LRA=9",
                            "-ar", "24000", "-ac", "1", "-b:a", "48k", str(path)], check=True)

    def keep(key, mark, path):
        seconds = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(path)], capture_output=True, text=True).stdout)
        with open(OUT / ".lock", "w") as lock:
            fcntl.flock(lock, fcntl.LOCK_EX)
            INDEX.write_text(json.dumps({**load(), key: {"mark": mark, "seconds": round(seconds, 2)}}))
        return seconds

    everything = list(lines())
    pairs = sorted({(who, mood(key)) for key, who, *_ in everything})
    for key, who, text, say, effect in everything:
        if pairs.index((who, mood(key))) % parts != part:
            continue
        effect = effect or CAST[who][5]
        feel = mood(key)
        mark = hashlib.sha1(repr((text, CAST[who][2:5], feel, MOODS[feel], effect, EFFECTS[effect], 2, *(["read"] if key in READ else []))).encode()).hexdigest()[:12]
        path = OUT / f"{key}.mp3"
        if load().get(key, {}).get("mark") == mark and path.exists():
            continue
        if key in READ:
            speaker, speed, pitch = CAST[who][2:5]
            _, pace, spread, shift, _ = MOODS[feel]
            read = reader.generate(say, sid=speaker, speed=speed * pace / pitch)
            samples, rate = shaped(read.samples, read.sample_rate, 1 + (spread - 1) * 0.6, shift * 0.7 + 12 * np.log2(pitch)), read.sample_rate
            save(path, samples, rate, feel, effect)
            keep(key, mark, path)
            print(key, feel, "read", flush=True)
            continue
        voice, rate = sample(who, feel)
        home, _ = melody(voice, rate)
        best = None
        for take in range(7):       # like a session: several takes, keep the one that is clear and lively
            c = so.GenerationConfig()
            c.reference_audio, c.reference_sample_rate, c.num_steps = voice, rate, 4
            c.extra = {"temperature": "0.85", "seed": str(100 + take)}
            audio = actor.generate(text, c)
            x = np.array(audio.samples, dtype=np.float32)
            if len(x) < audio.sample_rate * 0.3:
                continue
            stream = listener.create_stream()
            stream.accept_waveform(audio.sample_rate, x)
            listener.decode_stream(stream)
            wrong = misread(stream.result.text, text)
            middle, travel = melody(x, audio.sample_rate)
            pace = len(words(text)) / (len(x) / audio.sample_rate)
            heard = words(stream.result.text)
            starts = heard[:1] == words(text)[:1]
            cost = wrong * 6 + (not starts) * 0.6 + max(0, abs(12 * np.log2(middle / home)) - 3) * 0.25 + max(0, pace - 4.6) * 0.8 + max(0, 1.5 - pace) * 2 - min(travel, 18) * 0.05
            if best is None or cost < best[0]:
                best = (cost, wrong, travel, x, audio.sample_rate)
            # One odd word is a name or a homophone the listener spells its own way; a dropped word is not.
            complete = wrong * len(words(text)) <= 1.01 and len(words(stream.result.text)) >= len(words(text))
            if starts and (wrong <= 0.08 and (take or travel >= 9) or complete and take):
                break
        _, wrong, travel, samples, rate = best
        save(path, samples, rate, feel, effect)
        seconds = keep(key, mark, path)
        print(key, feel, round(seconds, 2), f"misread {wrong:.2f} range {travel:.0f}", flush=True)
    if parts == 1:
        index = {key: load()[key] for key, *_ in everything}
        for path in OUT.glob("*.mp3"):
            if path.stem not in index:
                path.unlink()
        (OUT / ".lock").unlink(missing_ok=True)
        INDEX.write_text(json.dumps(index))
        write_script(index)


def write_script(index):
    seconds = lambda key: index.get(key, {}).get("seconds", 3)
    data = {
        "cast": {who: {"name": c[0], "role": c[1]} for who, c in CAST.items()},
        "scenes": {scene: [{"id": f"{scene}-{i + 1}", "who": item[0], "text": item[1], "shot": item[2], "seconds": seconds(f"{scene}-{i + 1}")} for i, item in enumerate(items)] for scene, items in S.items()},
        "briefs": {event: {"id": f"brief-{event}", "who": "dell" if event.startswith("car") else "wren", "text": text, "seconds": seconds(f"brief-{event}")} for event, text in B.items()},
        "radio": {who: {group: [{"id": f"radio-{who}-{group}-{i + 1}", "who": who, "text": text, "seconds": seconds(f"radio-{who}-{group}-{i + 1}")} for i, text in enumerate(texts)] for group, texts in groups.items()} for who, groups in R.items()},
    }
    DATA.write_text(json.dumps(data, indent=1, ensure_ascii=False) + "\n")


if __name__ == "__main__":
    main()
