"""Создание оригинальных синтетических звуков интерфейса (R32), без сторонних записей.

Звуки шагов, окружения и действий уже поставлялись V11 (`author_gameplay_audio.py`,
каталог `Resources/IslandAudio`). Здесь создаются недостающие звуки интерфейса —
короткие и ненавязчивые сигналы касания, подтверждения, возврата и ошибки — в
отдельном каталоге `Resources/IslandUiAudio`, чтобы не задевать существующий
набор V11 и его проверки.
"""
import math
import random
import sys
import uuid
import wave
from array import array
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "IslandSurvival/Assets/_Game/Resources/IslandUiAudio"
RATE = 24000
TAU = 2 * math.pi


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "island-survival/v12/ui-audio/" + name).hex


def write(name, samples, peak):
    scale = peak / max(abs(v) for v in samples)
    pcm = array("h", (round(v * scale * 32767) for v in samples))
    if sys.byteorder != "little":
        pcm.byteswap()
    path = OUT / (name + ".wav")
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(pcm.tobytes())
    path.with_suffix(".wav.meta").write_text(f"""fileFormatVersion: 2
guid: {guid(name)}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 24000
    compressionFormat: 0
    quality: 1
    conversionMode: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8")


def transient(name, seconds, seed, layers, peak):
    # Несколько отдельных касаний, фильтрованный шум и резонанс — как в V11,
    # но с короткой длительностью и мягким уровнем для интерфейса.
    count = round(seconds * RATE)
    samples = [0.0] * count
    rng = random.Random(seed)
    for delay, gain, decay, frequency, noise_mix, smooth in layers:
        low = 0.0
        start = round(delay * RATE)
        for i in range(start, count):
            t = (i - start) / RATE
            noise = rng.uniform(-1, 1)
            low = smooth * low + (1 - smooth) * noise
            envelope = min(1, t * 850) * math.exp(-t * decay)
            tone = math.sin(TAU * frequency * t + .7 * math.sin(TAU * frequency * .37 * t))
            samples[i] += gain * envelope * (noise_mix * low * 1.8 + (1 - noise_mix) * tone)
    for i in range(count):
        samples[i] *= min(1, i / 80, (count - 1 - i) / 360)
    write(name, samples, peak)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    OUT.with_suffix(".meta").write_text(
        f"fileFormatVersion: 2\nguid: {guid('folder')}\nfolderAsset: yes\n"
        f"DefaultImporter:\n  externalObjects: {{}}\n  userData:\n"
        f"  assetBundleName:\n  assetBundleVariant:\n"
    )
    sounds = {
        "UiClick": (.08, [(0, 1, 55, 940, .55, .35), (.012, .5, 80, 1480, .8, .2)]),
        "UiConfirm": (.22, [(0, .9, 22, 660, .2, .5), (.09, .85, 22, 880, .2, .5)]),
        "UiBack": (.20, [(0, .9, 24, 660, .2, .5), (.08, .8, 26, 440, .2, .5)]),
        "UiError": (.24, [(0, .95, 26, 320, .35, .3), (.03, .9, 24, 300, .35, .3),
                           (.08, .7, 22, 400, .4, .2)]),
    }
    for index, (name, (seconds, layers)) in enumerate(sounds.items()):
        transient(name, seconds, 90 + index, layers, .62)


if __name__ == "__main__":
    main()
