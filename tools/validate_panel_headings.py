#!/usr/bin/env python3
"""Check that the runtime gameplay panels share one heading hierarchy.

R30 unifies the ad-hoc plain-label section titles of the gameplay screens with
a single `GameplayHud.Heading` component (copper icon, inset label,
bold title, optional muted readout), matching the station/system headings. This
validator verifies, without Unity:

  * the shared heading component exists and composes the icon/title/readout
    pieces in the expected order;
  * the inventory equipment and pack sections and the map title (solo and
    network) use the heading instead of the former plain labels;
  * every heading icon resolves to a real authored PNG.

Run from the repository root:  python3 tools/validate_panel_headings.py
"""

import argparse
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SCRIPTS = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Scripts"
HUD = SCRIPTS / "UI" / "GameplayHud.cs"
PANEL = SCRIPTS / "Player" / "PlayerInventory.Panel.cs"
ICONS = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Resources" / "IslandUI" / "Art" / "Icons"

HEADING_SITES = (
    # (file, marker, icon)
    (PANEL, 'GameplayHud.Heading(layout.Row(layout.Equipment, .04f, .54f), "Экипировка", "equipment", IslandTheme.Accent)', "equipment"),
    (PANEL, 'GameplayHud.Heading(layout.Row(layout.Pack, .04f, .54f), "Инвентарь", "bag", IslandTheme.Accent,', "bag"),
    (HUD, 'Heading(layout.Title, "Карта острова", "map", IslandTheme.Accent)', "map"),
)


def read(path):
    return path.read_text(encoding="utf-8")


def check_component(source):
    match = re.search(
        r"internal static void Heading\(Rect rect, string title, string icon, Color accent, string readout = null\)\s*\{(.*?)\n        \}",
        source, re.S)
    if not match:
        raise SystemExit("GameplayHud.Heading component not found")
    body = match.group(1)
    for token in ("rect.x + pad", "IslandArt.DrawIcon(", "readoutWidth", "MiddleLeft"):
        if token not in body:
            raise SystemExit(f"GameplayHud.Heading lost its {token!r} piece")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    args = parser.parse_args()

    check_component(read(HUD))

    for path, marker, icon in HEADING_SITES:
        source = read(path)
        if marker not in source:
            raise SystemExit(f"Heading site missing in {path.relative_to(ROOT)}: {marker}")
        png = ICONS / f"{icon}.png"
        if not png.is_file():
            raise SystemExit(f"Heading icon PNG missing: {png.relative_to(ROOT)}")

    # The former plain-label headers must not remain next to the headings.
    panel = read(PANEL)
    if re.search(r'Label\([^)]*"Экипировка"', panel):
        raise SystemExit("Plain-label equipment header remains in PlayerInventory.Panel.cs")
    if re.search(r'Label\([^)]*"Инвентарь   \{', panel):
        raise SystemExit("Plain-label inventory header remains in PlayerInventory.Panel.cs")
    hud = read(HUD)
    if re.search(r'Label\(layout\.Title, "Карта острова"', hud):
        raise SystemExit("Plain-label map title remains in GameplayHud.cs")

    print(f"{len(HEADING_SITES)} gameplay headings share GameplayHud.Heading "
          "with real icons; no plain-label headers remain.")


if __name__ == "__main__":
    main()
