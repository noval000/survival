"""Dependency-free regression checks for the R30 screen-coverage summary.

The unified components live in C# (`GameplayHud`, `SystemArtwork`, `IslandArt`,
the artwork helpers) and are applied across the runtime screens, so they cannot
execute without Unity here. These checks pin the committed coverage contract
instead: the shared-component composition, a representative marker per screen
group, the Editor command wiring, and the static validator that re-reads the
sources.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
HUD = SCRIPTS / "UI/GameplayHud.cs"
SYSTEM = SCRIPTS / "UI/SystemArtwork.cs"
PRESENTATION = SCRIPTS / "UI/MainMenu.Presentation.cs"
PANEL = SCRIPTS / "Player/PlayerInventory.Panel.cs"
RESEARCH = SCRIPTS / "Player/PlayerInventory.ResearchUI.cs"
BUILDER = SCRIPTS / "Player/HouseBuilder.cs"
STORAGE = SCRIPTS / "Player/PlayerInventory.Storage.cs"
PAUSE = SCRIPTS / "Player/GamePause.cs"
CHECKS = ROOT / "IslandSurvival/Assets/_Game/Editor/UiCoverageChecks.cs"


class UiCoverageTests(unittest.TestCase):
    def test_shared_components_exist(self) -> None:
        hud = HUD.read_text(encoding="utf-8")
        for token in (
            "internal static void Heading(Rect rect, string title, string icon, Color accent, string readout = null)",
            "internal static void Divider(Rect rect, Color color)",
            "internal static void Card(Rect panel, Rect header, string title, string icon, string readout = null,",
            "internal static void DrawMapBase(GameplayMapLayout layout, Texture2D texture, bool[] visible)",
        ):
            self.assertIn(token, hud)
        system = SYSTEM.read_text(encoding="utf-8")
        for token in (
            "internal static void Window(Rect panel, Rect header, string title, string glyph, string readout = null)",
            "internal static void Notice(Rect rect, string message, NoticeTone tone, float fontSize, float pulse = 0f)",
        ):
            self.assertIn(token, system)

    def test_screen_groups_use_unified_components(self) -> None:
        self.assertIn(
            "primary ? ArtSurface.MenuPrimary : ArtSurface.MenuSecondary",
            PRESENTATION.read_text(encoding="utf-8"),
        )
        self.assertIn(
            'GameplayHud.Heading(layout.Row(layout.Equipment, .04f, .54f), "Экипировка", "equipment", IslandTheme.Accent)',
            PANEL.read_text(encoding="utf-8"),
        )
        self.assertIn(
            'GameplayHud.Card(card, layout.Title, cardTitle, "hammer", cardReadout, ArtSurface.CraftPanel)',
            RESEARCH.read_text(encoding="utf-8"),
        )
        self.assertIn(
            'GameplayHud.Card(picker, layout.RightHeader, "Постройка", "build", free ? null : $"{wood} дер.", ArtSurface.BuildPanel)',
            BUILDER.read_text(encoding="utf-8"),
        )
        self.assertIn(
            "StationArtwork.Heading(StationArtwork.Region(title, 0, 0, .73f, 1), activeStorage.name, glyph, IslandTheme.Accent)",
            STORAGE.read_text(encoding="utf-8"),
        )
        self.assertIn(
            'SystemArtwork.Window(layout.Panel, new Rect(header.x, header.y, header.width * .50f, h), "Пауза", "pause")',
            PAUSE.read_text(encoding="utf-8"),
        )

    def test_editor_command_wired(self) -> None:
        text = CHECKS.read_text(encoding="utf-8")
        self.assertIn('MenuItem("Island Survival/Проверить охват всех экранов")', text)
        self.assertIn("CheckCoverageContract()", text)
        meta = CHECKS.with_suffix(".cs.meta")
        self.assertTrue(meta.is_file())
        self.assertRegex(meta.read_text(encoding="utf-8"), r"guid: [0-9a-f]{32}")

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_ui_coverage.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
