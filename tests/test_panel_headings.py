"""Dependency-free regression checks for the shared panel heading (R30).

The heading component lives in C# (`GameplayHud.cs`) and is applied to the
runtime inventory/map panels, so it cannot execute without Unity here. These
checks pin the committed contract instead: the component's composition order,
its three call sites, the icon resolution, and the static validator that
enforces them.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HUD = ROOT / "IslandSurvival/Assets/_Game/Scripts/UI/GameplayHud.cs"
PANEL = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/PlayerInventory.Panel.cs"


class PanelHeadingTests(unittest.TestCase):
    def test_heading_component_composition(self) -> None:
        text = HUD.read_text(encoding="utf-8")
        for token in (
            "internal static void Heading(Rect rect, string title, string icon, Color accent, string readout = null)",
            "Fill(new Rect(rect.x, rect.y + rect.height * .12f, tick, rect.height * .76f), accent)",
            "IslandArt.DrawIcon(new Rect(rect.x + tick + pad, rect.center.y - size * .5f, size, size), icon, accent)",
            "GameplayHud.Label(titleRect, title, rect.height * .5f, IslandTheme.TextColor, TextAnchor.MiddleLeft, true)",
        ):
            self.assertIn(token, text)

    def test_inventory_headings_use_shared_component(self) -> None:
        text = PANEL.read_text(encoding="utf-8")
        self.assertIn(
            'GameplayHud.Heading(layout.Row(layout.Equipment, .04f, .54f), "Экипировка", "equipment", IslandTheme.Accent)',
            text,
        )
        self.assertIn(
            'GameplayHud.Heading(layout.Row(layout.Pack, .04f, .54f), "Инвентарь", "bag", IslandTheme.Accent,',
            text,
        )

    def test_map_title_uses_shared_component(self) -> None:
        text = HUD.read_text(encoding="utf-8")
        self.assertIn('Heading(layout.Title, "Карта острова", "map", IslandTheme.Accent)', text)
        self.assertNotIn('Label(layout.Title, "Карта острова"', text)

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_panel_headings.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
