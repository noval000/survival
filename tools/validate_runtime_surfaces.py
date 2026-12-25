#!/usr/bin/env python3
"""Check the material cache shared by IMGUI and uGUI, and the source art catalogue.

The original PNGs are kept for reference and tools. Runtime surfaces use generated
textures. Navigation glyphs and item art are independent from panel backgrounds.
"""

import argparse
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Scripts" / "UI" / "IslandArt.cs"
UI = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Resources" / "IslandUI"

SUFFIXES = ("_normal", "_pressed", "_active", "_disabled")
SCREEN_FAMILIES = ("Menu/", "Access/", "Hud/", "Inventory/", "Craft/",
                   "Construction/", "Stations/", "SystemUI/")


def read_source():
    return ART.read_text(encoding="utf-8")


def parse_enum(source):
    match = re.search(r"enum ArtSurface\s*\{(.*?)\}", source, re.S)
    if not match:
        raise SystemExit("ArtSurface enum not found in IslandArt.cs")
    return [name.strip() for name in match.group(1).split(",") if name.strip()]


def parse_families(source):
    match = re.search(r"string\[\] Families\s*=\s*\{(.*?)\};", source, re.S)
    if not match:
        raise SystemExit("Families catalogue not found in IslandArt.cs")
    return [name.strip().strip('"') for name in match.group(1).split(",") if name.strip()]


def parse_panel_index(source):
    match = re.search(r"enum ArtSurface\s*\{(.*?)\}", source, re.S)
    members = [name.strip() for name in match.group(1).split(",") if name.strip()]
    return members.index("Panel")


def family_prefix(family):
    # Relative to Resources/IslandUI: the Art/* families live under Art/,
    # while the screen families (Hud/, Inventory/, …) sit at the top level.
    return "" if family.startswith(SCREEN_FAMILIES) else "Art/"


def check_draw_still(source):
    """Both renderers must use cached materials, including selection and pressed states."""
    section = source.split("internal static void DrawStill(", 1)[1].split("private static Color32 MaterialColor(", 1)[0]
    for token in ("Sprite(surface, state)", "sprite.texture", "frame.Draw(", "ScaleMode.StretchToFill"):
        if token not in section:
            raise SystemExit(f"IMGUI material path lost {token}")
    for token in ("image.sprite = Sprite(surface, state)", "if (!Sprites[family, index])",
                  "Sprites[family, index] = MakeSurface(surface, (ArtState)index)",
                  "MaterialColor(surface, state)", "selected && y < 2", "SpriteMeshType.FullRect",
                  "texture.Apply(false, true)", "ArtState.Disabled", "ArtState.Pressed"):
        if token not in source:
            raise SystemExit(f"Runtime material path lost {token}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--art", type=Path, default=ART)
    parser.add_argument("--ui", type=Path, default=UI)
    args = parser.parse_args()

    source = read_source()
    surfaces = parse_enum(source)
    families = parse_families(source)
    panel = parse_panel_index(source)

    if len(surfaces) != len(families):
        raise SystemExit(f"Surface/family misalignment: {len(surfaces)} surfaces vs {len(families)} families")
    if surfaces[panel] != "Panel":
        raise SystemExit("Panel index changed; the state/suffix split is invalid")

    check_draw_still(source)

    seen = set()
    for index, (surface, family) in enumerate(zip(surfaces, families)):
        if not family or family in seen:
            raise SystemExit(f"Empty or duplicate family for {surface}: {family!r}")
        seen.add(family)
        states = SUFFIXES if index < panel else ("",)
        for suffix in states:
            path = args.ui / (family_prefix(family) + family + suffix + ".png")
            if not path.is_file():
                raise SystemExit(f"Missing authored surface PNG: {path.relative_to(ROOT)}")

    print(f"{len(surfaces)} ArtSurface entries align with {len(families)} families; "
          "shared UI material and nine-slice paths present, reference PNGs present.")


if __name__ == "__main__":
    main()
