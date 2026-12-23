"""Создание оригинальных синтетических звуков V11, без сторонних записей."""
import math
import random
import uuid
import wave
from pathlib import Path
from array import array

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "IslandSurvival/Assets/_Game/Resources/IslandAudio"
RATE = 24000
TAU = 2 * math.pi


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "island-survival/v11/audio/" + name).hex


def write(name, samples, peak):
    scale = peak / max(abs(v) for v in samples)
    pcm = array("h", (round(v * scale * 32767) for v in samples))
    import sys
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
    # Несколько отдельных касаний, фильтрованный шум и резонанс.
    # (задержка, амплитуда, затухание, частота, доля шума, сглаживание)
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


def ambience(name, seconds, seed, smooth, rate, peak):
    # Кольцевая фильтрация и периодическая огибающая дают бесшовный фон.
    count = round(seconds * RATE)
    rng = random.Random(seed)
    noise = [rng.uniform(-1, 1) for _ in range(count)]
    low = 0.0
    for v in noise[-4000:]:
        low = smooth * low + (1 - smooth) * v
    result = []
    for i, v in enumerate(noise):
        low = smooth * low + (1 - smooth) * v
        phase = TAU * i / count
        swell = .65 + .22 * math.sin(phase * rate) + .13 * math.sin(phase * (rate + 2) + .8)
        result.append((low + .06 * v) * swell)
    write(name, result, peak)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    OUT.with_suffix(".meta").write_text(f"fileFormatVersion: 2\nguid: {guid('folder')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")
    surfaces = {
        "Grass": [(0, .8, 24, 90, .88, .68), (.055, .65, 33, 180, .96, .18)],
        "Sand": [(0, .75, 35, 75, .95, .82), (.045, .85, 24, 120, .97, .44)],
        "Stone": [(0, 1, 45, 205, .66, .35), (.035, .6, 55, 460, .82, .18)],
        "Wet": [(0, .85, 22, 105, .69, .82), (.04, .8, 32, 260, .93, .26), (.09, .3, 35, 650, .9, .15)],
        "Snow": [(0, .8, 28, 145, .73, .5), (.035, .9, 25, 410, .94, .36)],
    }
    for index, (surface, layers) in enumerate(surfaces.items()):
        for variant in range(2):
            varied = [(d * (1 + variant * .13), a, k, f * (1 - variant * .08), n, s)
                      for d, a, k, f, n, s in layers]
            transient(surface + str(variant), .27, 100 + index * 2 + variant, varied, .62)
    transient("Landing", .33, 50, [(0, 1, 20, 67, .6, .84), (.03, .7, 25, 165, .9, .45)], .73)
    transient("Swing", .18, 51, [(.018, 1, 22, 165, .98, .73), (.055, .6, 24, 240, 1, .47)], .48)
    transient("Wood", .31, 52, [(0, 1, 28, 125, .45, .64), (.01, .53, 38, 290, .75, .34), (.047, .5, 42, 470, .95, .18)], .82)
    transient("Rock", .33, 53, [(0, 1, 30, 230, .45, .4), (.008, .7, 23, 740, .4, .45), (.04, .32, 38, 1310, .85, .15)], .80)
    transient("Berries", .24, 54, [(0, .7, 23, 170, .95, .3), (.044, .6, 32, 270, .96, .1)], .52)
    transient("Water", .34, 55, [(0, .8, 19, 130, .72, .6), (.04, .5, 23, 430, .76, .25), (.10, .45, 29, 660, .7, .3)], .65)
    transient("Hurt", .29, 56, [(0, 1, 23, 68, .47, .83), (.05, .6, 19, 104, .8, .64)], .66)
    transient("Explosion", 1.25, 57, [(0, 1, 8, 54, .65, .92), (0, .65, 47, 150, .94, .3), (.09, .8, 5, 80, .93, .89), (.27, .3, 4, 110, .94, .8)], .93)
    transient("HeavyExplosion", 1.8, 58, [(0, 1, 5, 42, .62, .94), (0, .72, 39, 130, .95, .35), (.07, .8, 4, 60, .9, .92), (.22, .45, 3, 72, .98, .87)], .96)
    ambience("Wind", 8, 70, .987, 1, .70)
    ambience("Sea", 10, 71, .967, 3, .72)
    ambience("Rain", 6, 72, .63, 1, .62)


if __name__ == "__main__":
    main()
