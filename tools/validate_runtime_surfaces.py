#!/usr/bin/env python3
"""Check that the runtime game screens render their authored textured surfaces.

R30 replaced the flat procedural placeholder in `IslandArt.DrawStill` with the
authored `Resources/IslandUI` sprites. This validator verifies, without Unity:

  * `DrawStill` resolves surfaces through `Sprite(...)` first and only falls back
    to the flat rounded rectangle when the sprite is missing;
  * the `ArtSurface` enum and the `Families` catalogue stay aligned one-to-one;
  * every family resolves to real PNG files for each required state.

Run from the repository root:  python3 tools/validate_runtime_surfaces.py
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
    """Confirm the authored sprite is the primary path and flat is the fallback."""
    body = re.search(r"void DrawStill\(.*?\n(.*?)\n\s+\}\n", source, re.S)
    if not body:
        raise SystemExit("DrawStill body not found")
    body = body.group(1)
    sprite_load = re.search(r"Sprite\(surface,\s*state\)", body)
    flat_fallback = re.search(r"DrawFlatSurface\(rect,\s*surface,\s*state\)", body)
    if not sprite_load:
        raise SystemExit("DrawStill no longer loads the authored surface sprite")
    if not flat_fallback:
        raise SystemExit("DrawStill lost the flat fallback for a missing sprite")
    # The sprite check must precede the flat fallback.
    if body.index("Sprite(surface") > body.index("DrawFlatSurface("):
        raise SystemExit("DrawStill uses the flat placeholder before the authored sprite")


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
          "DrawStill renders the authored sprites with a flat fallback; all PNGs present.")


if __name__ == "__main__":
    main()
