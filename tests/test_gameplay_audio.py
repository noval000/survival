"""Проверки поставляемых звуков V11 без Unity."""
import importlib.util
import math
from pathlib import Path
import tempfile
import unittest
import wave
from array import array
import sys

ROOT = Path(__file__).resolve().parents[1]
AUDIO = ROOT / "IslandSurvival/Assets/_Game/Resources/IslandAudio"
SPEC = importlib.util.spec_from_file_location("author_gameplay_audio", ROOT / "tools/author_gameplay_audio.py")
AUTHOR = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(AUTHOR)
LOOPS = {"Wind": 8, "Sea": 10, "Rain": 6}
TRANSIENTS = {
    **{surface + str(variant): .27 for surface in ("Grass", "Sand", "Stone", "Wet", "Snow") for variant in range(2)},
    "Landing": .33, "Swing": .18, "Hurt": .29, "Wood": .31, "Rock": .33,
    "Berries": .24, "Water": .34, "Explosion": 1.25, "HeavyExplosion": 1.8,
}


class GameplayAudioTests(unittest.TestCase):
    def test_clips(self):
        expected = {**TRANSIENTS, **LOOPS}
        self.assertEqual({p.stem for p in AUDIO.glob("*.wav")}, set(expected))
        total = 0
        for name, duration in expected.items():
            with self.subTest(name=name), wave.open(str(AUDIO / (name + ".wav")), "rb") as stream:
                self.assertEqual((stream.getnchannels(), stream.getsampwidth(), stream.getframerate()), (1, 2, 24000))
                self.assertEqual(stream.getnframes(), round(duration * 24000))
                samples = array("h", stream.readframes(stream.getnframes()))
                if sys.byteorder != "little":
                    samples.byteswap()
                total += len(samples) * 2
                peak = max(abs(v) for v in samples)
                self.assertGreater(peak, .3 * 32767)
                self.assertLess(peak, .99 * 32767)
                rms = math.sqrt(sum(v * v for v in samples) / len(samples))
                self.assertGreater(rms, .01 * 32767)
                if name in LOOPS:
                    # Шов фонового шума не должен быть сильнее обычного перепада.
                    largest_step = max(abs(a - b) for a, b in zip(samples, samples[1:]))
                    self.assertLessEqual(abs(samples[0] - samples[-1]), largest_step)
                else:
                    self.assertEqual((samples[0], samples[-1]), (0, 0))
        self.assertLess(total, 2 * 1024 * 1024)

    def test_reproducibility_and_import_metadata(self):
        with tempfile.TemporaryDirectory() as temporary:
            destination = Path(temporary) / "IslandAudio"
            old = AUTHOR.OUT
            try:
                AUTHOR.OUT = destination
                AUTHOR.main()
            finally:
                AUTHOR.OUT = old
            files = sorted(p.name for p in AUDIO.iterdir())
            self.assertEqual(files, sorted(p.name for p in destination.iterdir()))
            for name in files:
                with self.subTest(name=name):
                    self.assertEqual((AUDIO / name).read_bytes(), (destination / name).read_bytes())
            self.assertEqual(AUDIO.with_suffix(".meta").read_bytes(), destination.with_suffix(".meta").read_bytes())


if __name__ == "__main__":
    unittest.main()
