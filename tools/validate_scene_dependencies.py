#!/usr/bin/env python3
"""Validate Unity scenes and asset dependencies without Unity.

Checks, across `IslandSurvival/`:

  * build scenes (EditorBuildSettings) exist or are the known generated scene;
  * checked-in build scenes reference only GUIDs that resolve to a `.meta` file;
  * every importable asset has a sibling `.meta` (GUID preservation);
  * `.meta` GUIDs are unique and well-formed;
  * required direct packages are present in Packages/manifest.json and the
    transitive Unity Transport dependency is resolved in packages-lock.json.

The generated scene `Assets/_Game/Generated/Island 39.unity` is intentionally
excluded from Git and is produced by `WorldSetupEditor` on the Mac; its absence
is reported as an expected note, not an error. Non-build scenes (Unity's
`SampleScene` and the `_Recovery` backup) may reference package or legacy
assets and are reported separately.

Run from any directory with: python3 tools/validate_scene_dependencies.py
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "IslandSurvival"
ASSETS = PROJECT / "Assets"

GUID_RE = re.compile(r"\bguid:\s*([0-9a-fA-F]{32})\b")
META_GUID_RE = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.M)

BUILTIN_GUIDS = {
    "0000000000000000f000000000000000",
    "0000000000000000e000000000000000",
    "0000000000000000c000000000000000",
    "0000000000000000d000000000000000",
    "00000000000000001000000000000000",
    "0000000000000000b000000000000000",
}

# Direct packages the game code imports.
REQUIRED_PACKAGES = {
    "com.unity.netcode.gameobjects",
    "com.unity.render-pipelines.universal",
    "com.unity.inputsystem",
    "com.unity.ugui",
    "com.unity.ai.navigation",
    "com.unity.cloud.gltfast",
    "com.unity.test-framework",
    "com.unity.timeline",
}
# Transitive dependency of Netcode for GameObjects (UnityTransport).
TRANSITIVE_PACKAGES = {"com.unity.transport"}

GENERATED_SCENE = "Assets/_Game/Generated/Island 39.unity"

IMPORTABLE_SUFFIXES = {
    ".unity", ".cs", ".prefab", ".asset", ".mat", ".shader", ".glb", ".png",
    ".jpg", ".jpeg", ".tga", ".ttf", ".wav", ".mp3", ".ogg", ".anim",
    ".controller", ".inputactions", ".terrainlayer", ".cubemap",
    ".renderTexture", ".spriteatlas", ".playable", ".signal", ".compute",
    ".cginc", ".hlsl", ".json", ".txt",
}


def read_build_settings_scenes() -> list[tuple[str, str]]:
    path = PROJECT / "ProjectSettings/EditorBuildSettings.asset"
    if not path.exists():
        return []
    text = path.read_text(encoding="utf-8")
    scenes: list[tuple[str, str]] = []
    for m in re.finditer(
        r"- enabled:\s*\d+\s*\n\s*path:\s*([^\n]+)\s*\n\s*guid:\s*([0-9a-fA-F]{32})",
        text,
    ):
        scenes.append((m.group(1).strip(), m.group(2).lower()))
    return scenes


def main() -> int:
    errors: list[str] = []
    notes: list[str] = []

    build_scenes = read_build_settings_scenes()
    if not build_scenes:
        errors.append("EditorBuildSettings.asset: no scenes listed")
    build_scene_paths = {p for p, _ in build_scenes}

    # Collect .meta GUIDs.
    meta_guids: dict[str, list[Path]] = {}
    meta_files = sorted(ASSETS.rglob("*.meta"))
    for meta in meta_files:
        m = META_GUID_RE.search(meta.read_text(encoding="utf-8"))
        if not m:
            errors.append(f"{meta.relative_to(ROOT)}: missing guid in .meta")
            continue
        meta_guids.setdefault(m.group(1).lower(), []).append(meta)

    # Unique GUIDs.
    for guid, metas in meta_guids.items():
        if len(metas) > 1:
            errors.append(
                f"duplicate GUID {guid} in "
                + ", ".join(str(x.relative_to(ROOT)) for x in metas)
            )

    # Every importable asset has a sibling .meta.
    for asset in ASSETS.rglob("*"):
        if not asset.is_file() or asset.name.endswith(".meta"):
            continue
        if asset.suffix.lower() not in IMPORTABLE_SUFFIXES:
            continue
        if not Path(str(asset) + ".meta").exists():
            errors.append(f"{asset.relative_to(ROOT)}: missing .meta")

    # Scene GUID resolution.
    for scene in sorted(ASSETS.rglob("*.unity")):
        rel = str(scene.relative_to(PROJECT)).replace("\\", "/")
        text = scene.read_text(encoding="utf-8")
        unknown = sorted(
            g for g in {x.lower() for x in GUID_RE.findall(text)}
            if g not in BUILTIN_GUIDS and g not in meta_guids
        )
        if not unknown:
            continue
        if rel in build_scene_paths:
            for g in unknown:
                errors.append(f"{rel}: build scene references unknown GUID {g}")
        else:
            notes.append(f"{rel}: non-build scene references {len(unknown)} unknown GUID(s)")

    # Build scenes on disk.
    for scene_path, _ in build_scenes:
        resolved = PROJECT / scene_path
        if resolved.exists():
            continue
        if scene_path == GENERATED_SCENE:
            notes.append(
                f"{scene_path}: generated on Mac, excluded from Git (expected)"
            )
        else:
            errors.append(f"EditorBuildSettings: scene '{scene_path}' is missing")

    # Packages.
    manifest = PROJECT / "Packages/manifest.json"
    lock = PROJECT / "Packages/packages-lock.json"
    if not manifest.exists():
        errors.append("Packages/manifest.json missing")
        deps: set[str] = set()
    else:
        try:
            deps = set(json.loads(manifest.read_text(encoding="utf-8")).get("dependencies", {}))
        except json.JSONDecodeError as exc:
            errors.append(f"Packages/manifest.json: invalid JSON ({exc})")
            deps = set()
    for package in sorted(REQUIRED_PACKAGES):
        if package not in deps:
            errors.append(f"Packages/manifest.json: missing dependency {package}")

    if lock.exists():
        lock_text = lock.read_text(encoding="utf-8")
        for package in sorted(TRANSITIVE_PACKAGES):
            if f'"{package}"' not in lock_text:
                errors.append(f"Packages/packages-lock.json: unresolved dependency {package}")
    else:
        errors.append("Packages/packages-lock.json missing")

    for note in notes:
        print("  note: " + note)
    if errors:
        print(f"{len(errors)} problem(s) found:")
        for e in errors:
            print("  " + e)
        return 1
    print(
        f"OK: {len(build_scenes)} build scene(s), {len(meta_files)} .meta files "
        f"({len(meta_guids)} unique GUIDs), required packages resolved."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
