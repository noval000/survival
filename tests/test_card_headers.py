"""Dependency-free regression checks for the unified panel card (R30).

The card component lives in C# (`GameplayHud.cs`) and is applied to the craft
and construction runtime panels, so it cannot execute without Unity here. These
checks pin the committed contract instead: the component composition, its five
call sites, and the static validator that enforces the shared hierarchy and
re-implements the runtime geometry.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HUD = ROOT / "IslandSurvival/Assets/_Game/Scripts/UI/GameplayHud.cs"
RESEARCH = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/PlayerInventory.ResearchUI.cs"
BUILDER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/HouseBuilder.cs"
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/PlayerInventory.cs"


class CardHeaderTests(unittest.TestCase):
    def test_card_component_composition(self) -> None:
        text = HUD.read_text(encoding="utf-8")
        for token in (
            "internal static void Divider(Rect rect, Color color)",
            "internal static void Card(Rect panel, Rect header, string title, string icon, string readout = null,",
            "ArtSurface surface = ArtSurface.Panel)",
            "IslandArt.DrawStill(panel, surface)",
            "Heading(header, title, icon, IslandTheme.Accent, readout)",
            "Divider(new Rect(panel.x + inset, header.yMax + header.height * .08f,",
            "IslandTheme.WithAlpha(IslandTheme.Accent, .34f)",
        ):
            self.assertIn(token, text)

    def test_craft_panel_uses_card(self) -> None:
        text = RESEARCH.read_text(encoding="utf-8")
        self.assertIn(
            'GameplayHud.Card(layout.Card, layout.Title, cardTitle, cardIcon, cardReadout, ArtSurface.CraftPanel)',
            text,
        )
        self.assertIn("internal Rect Card => R(.025f, .105f, .95f, .885f)", text)
        self.assertIn("internal Rect Title => R(.025f, .11f, .95f, .045f)", text)

    def test_construction_panels_use_card(self) -> None:
        builder = BUILDER.read_text(encoding="utf-8")
        self.assertIn(
            'GameplayHud.Card(layout.LeftPanel, layout.LeftHeader, "Обслуживание", "repair", null, ArtSurface.BuildPanel)',
            builder,
        )
        self.assertIn(
            'GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Постройка", "build", null, ArtSurface.BuildPanel)',
            builder,
        )
        player = PLAYER.read_text(encoding="utf-8")
        self.assertIn(
            'GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Замок", "lock", null, ArtSurface.BuildPanel)',
            player,
        )

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_card_headers.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
