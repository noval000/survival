"""Dependency-free regression checks for the unified system windows (R30).

The system-window component lives in C# (`SystemArtwork.cs`) and is applied to
the pause panel, its exit confirmation and the connection-failure dialog, so it
cannot execute without Unity here. These checks pin the committed contract
instead: the component composition, its call sites, the notice unification on
the SystemUI family, and the static validator that re-implements the divider
geometry.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SYSTEM = ROOT / "IslandSurvival/Assets/_Game/Scripts/UI/SystemArtwork.cs"
PAUSE = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/GamePause.cs"
NETWORK = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/SandboxNetwork.cs"
ACCESS = ROOT / "IslandSurvival/Assets/_Game/Scripts/UI/MainMenu.Access.cs"


class SystemWindowsTests(unittest.TestCase):
    def test_window_component_composition(self) -> None:
        text = SYSTEM.read_text(encoding="utf-8")
        for token in (
            "internal static Rect WindowDivider(Rect panel, Rect header)",
            "internal static void Window(Rect panel, Rect header, string title, string glyph, string readout = null)",
            "IslandArt.DrawStill(panel, ArtSurface.SystemPanel)",
            "Heading(header, title, glyph, readout)",
            "GameplayHud.Divider(WindowDivider(panel, header), IslandTheme.WithAlpha(IslandTheme.Accent, .34f))",
        ):
            self.assertIn(token, text)
        self.assertIn("GameplayHud.Fill(new Rect(rect.x, rect.y + rect.height * .12f, tick, rect.height * .76f), IslandTheme.Accent)", text)

    def test_pause_windows_use_window(self) -> None:
        text = PAUSE.read_text(encoding="utf-8")
        self.assertIn(
            'SystemArtwork.Window(layout.Panel, new Rect(header.x, header.y, header.width * .50f, h), "Пауза", "pause")',
            text,
        )
        self.assertIn(
            'SystemArtwork.Window(layout.Panel, layout.Header, "Выход в главное меню", "exit")',
            text,
        )

    def test_connection_failure_uses_window(self) -> None:
        text = NETWORK.read_text(encoding="utf-8")
        self.assertIn(
            'SystemArtwork.Window(panel, StartupFailureHeader(panel), title, "error")',
            text,
        )

    def test_menu_notices_unified_on_systemui(self) -> None:
        access = ACCESS.read_text(encoding="utf-8")
        for name in ("authNotice", "passwordNotice", "serverNotice"):
            self.assertRegex(access, rf"{name} = BuildNotice\([^;]*?system: true\);")
        self.assertIn("SystemArtwork.NoticeSurface(tone)", access)

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_system_windows.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
