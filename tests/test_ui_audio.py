"""Проверки поставляемых звуков интерфейса (R32) без Unity."""
import importlib.util
import math
from pathlib import Path
import sys
import tempfile
import unittest
import wave
from array import array

ROOT = Path(__file__).resolve().parents[1]
AUDIO = ROOT / "IslandSurvival/Assets/_Game/Resources/IslandUiAudio"
SPEC = importlib.util.spec_from_file_location("author_ui_audio", ROOT / "tools/author_ui_audio.py")
AUTHOR = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(AUTHOR)

TRANSIENTS = {
    "UiClick": .08,
    "UiConfirm": .22,
    "UiBack": .20,
    "UiError": .24,
}


class UiAudioTests(unittest.TestCase):
    def test_clips(self):
        self.assertEqual({p.stem for p in AUDIO.glob("*.wav")}, set(TRANSIENTS))
        total = 0
        for name, duration in TRANSIENTS.items():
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
                self.assertEqual((samples[0], samples[-1]), (0, 0))
        self.assertLess(total, 256 * 1024)

    def test_reproducibility_and_import_metadata(self):
        with tempfile.TemporaryDirectory() as temporary:
            destination = Path(temporary) / "IslandUiAudio"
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
