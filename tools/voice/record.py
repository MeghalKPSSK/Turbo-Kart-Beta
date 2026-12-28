"""Record every line of script.py with the Kokoro voice model (Apache 2.0) and write the
game's copy of the script.

    pip install "sherpa-onnx<2" numpy      (and ffmpeg; 2.x has no English reading rules)
    python3 tools/voice/record.py <folder with the kokoro-en-v0_19 model>

The model: https://github.com/k2-fsa/sherpa-onnx/releases/tag/tts-models
Lines already recorded are skipped unless their text, voice or reading has changed.
"""
import hashlib
import json
import subprocess
import sys
import tempfile
import wave
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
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


def main():
    import sherpa_onnx
    model = Path(sys.argv[1])
    tts = sherpa_onnx.OfflineTts(sherpa_onnx.OfflineTtsConfig(model=sherpa_onnx.OfflineTtsModelConfig(
        kokoro=sherpa_onnx.OfflineTtsKokoroModelConfig(model=str(model / "model.onnx"), voices=str(model / "voices.bin"), tokens=str(model / "tokens.txt"), data_dir=str(model / "espeak-ng-data")),
        num_threads=2), max_num_sentences=1))
    OUT.mkdir(parents=True, exist_ok=True)
    known = json.loads((OUT / "index.json").read_text()) if (OUT / "index.json").exists() else {}
    index = {}
    for key, who, text, say, effect in lines():
        name, role, speaker, speed, pitch, own = CAST[who]
        effect = effect or own
        mark = hashlib.sha1(repr((say, speaker, speed, pitch, effect, EFFECTS[effect])).encode()).hexdigest()[:12]
        path = OUT / f"{key}.mp3"
        if known.get(key, {}).get("mark") == mark and path.exists():
            index[key] = known[key]
            continue
        audio = tts.generate(say, sid=speaker, speed=speed / pitch if pitch != 1 else speed)
        samples = np.array(audio.samples, dtype=np.float32)
        loud = np.flatnonzero(np.abs(samples) > 0.012)
        samples = samples[max(0, loud[0] - 900):loud[-1] + 3600]
        with tempfile.NamedTemporaryFile(suffix=".wav") as f:
            with wave.open(f.name, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(audio.sample_rate)
                w.writeframes((np.clip(samples, -1, 1) * 32000).astype(np.int16).tobytes())
            shift = f"asetrate={int(audio.sample_rate * pitch)},aresample=24000," if pitch != 1 else ""
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", f.name, "-af", f"{shift}{EFFECTS[effect]},loudnorm=I=-17:TP=-1.5:LRA=7",
                            "-ar", "24000", "-ac", "1", "-b:a", "48k", str(path)], check=True)
        seconds = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(path)], capture_output=True, text=True).stdout)
        index[key] = {"mark": mark, "seconds": round(seconds, 2)}
        (OUT / "index.json").write_text(json.dumps({**known, **index}))
        print(key, round(seconds, 2), flush=True)
    for path in OUT.glob("*.mp3"):
        if path.stem not in index:
            path.unlink()
    (OUT / "index.json").write_text(json.dumps(index))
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
