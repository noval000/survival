#!/usr/bin/env python3
"""Validate deterministic Android/iOS build configuration without Unity.

Reads `IslandSurvival/ProjectSettings/ProjectSettings.asset` and
`IslandSurvival/ProjectSettings/EditorBuildSettings.asset` as text and checks
the parts of a mobile build that are committed to the repository and can be
verified without the Unity Editor, an Android SDK/NDK or Xcode:

  * build scenes keep MainMenu at index 0 and exactly one enabled Island 39;
  * application identifiers are not Unity template placeholders;
  * Android: bundleVersionCode >= 1, minSdkVersion >= 25, IL2CPP backend and
    ARM64 architecture;
  * iOS: target OS >= 15.0 and Device SDK;
  * landscape-only orientation.

Fields that require the owner's decision (the real bundle identifier, release
signing for Android and iOS, pinning the Android target SDK and the iOS build
number) are reported as *actions*, not errors, because they do not break a
local build and their final values are chosen by the owner. Errors are reserved
for committed configuration that would break or contradict a stable mobile
build.

Run from any directory with: python3 tools/validate_build_config.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "IslandSurvival"
PROJECT_SETTINGS = PROJECT / "ProjectSettings/ProjectSettings.asset"
BUILD_SETTINGS = PROJECT / "ProjectSettings/EditorBuildSettings.asset"

TEMPLATE_MARKERS = (
    "unitytechnologies",
    "unity-technologies",
    "unity.template",
    "unity3d",
    "template",
    "urp",
    "defaultcompany",
    "com.example",
)


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def scalar_value(text: str, key: str) -> str | None:
    """Return the value after a top-level `key: value` line, or None."""
    match = re.search(rf"(?m)^[ \t]*{re.escape(key)}:[ \t]*(.*)$", text)
    if not match:
        return None
    return match.group(1).strip()


def indented_scalar_value(text: str, parent: str, key: str) -> str | None:
    """Return the value under a `parent:` block for a nested `key:` line.

    ProjectSettings.asset indents top-level fields by two spaces and nested
    fields by four. The block ends at the first line whose indentation is no
    deeper than the parent's own indentation, so a key name shared by other
    blocks (e.g. `iPhone` under `applicationIdentifier` and `buildNumber`) is
    resolved against the correct parent.
    """
    parent_match = re.search(rf"(?m)^[ \t]*{re.escape(parent)}:[ \t]*\n", text)
    if not parent_match:
        return None
    parent_indent = len(parent_match.group(0)) - len(parent_match.group(0).lstrip())
    for line in text[parent_match.end():].splitlines():
        if not line.strip():
            continue
        indent = len(line) - len(line.lstrip())
        if indent <= parent_indent:
            break
        match = re.match(rf"{re.escape(key)}:[ \t]*(.*)$", line.strip())
        if match:
            return match.group(1).strip()
    return None


def is_placeholder_identifier(identifier: str | None) -> bool:
    if not identifier or not identifier.strip():
        return True
    value = identifier.strip().lower()
    return any(marker in value for marker in TEMPLATE_MARKERS)


def read_build_scenes() -> list[tuple[int, str]]:
    if not BUILD_SETTINGS.exists():
        return []
    text = read_text(BUILD_SETTINGS)
    scenes: list[tuple[int, str]] = []
    for match in re.finditer(
        r"- enabled:\s*(\d+)\s*\n\s*path:\s*([^\n]+)", text
    ):
        scenes.append((int(match.group(1)), match.group(2).strip()))
    return scenes


def parse_version(value: str | None) -> tuple[int, ...] | None:
    if not value:
        return None
    parts = re.findall(r"\d+", value)
    if not parts:
        return None
    return tuple(int(part) for part in parts)


def main() -> int:
    errors: list[str] = []
    actions: list[str] = []

    if not PROJECT_SETTINGS.exists():
        errors.append("ProjectSettings/ProjectSettings.asset missing")
        print(f"{len(errors)} problem(s) found:")
        for error in errors:
            print("  " + error)
        return 1

    text = read_text(PROJECT_SETTINGS)

    # --- Build scenes -------------------------------------------------------
    scenes = read_build_scenes()
    if not scenes:
        errors.append("EditorBuildSettings.asset: no scenes listed")
    else:
        first = Path(scenes[0][1]).stem if scenes[0][1] else ""
        if scenes[0][0] != 1 or first != "MainMenu":
            errors.append(
                "EditorBuildSettings.asset: scene 0 must be the enabled MainMenu"
            )
        island_scenes = [
            path for enabled, path in scenes
            if enabled == 1 and Path(path).stem == "Island 39"
        ]
        if len(island_scenes) != 1:
            errors.append(
                "EditorBuildSettings.asset: expected exactly one enabled Island 39 "
                f"(found {len(island_scenes)})"
            )

    # --- Application identifiers -------------------------------------------
    android_id = indented_scalar_value(text, "applicationIdentifier", "Android")
    ios_id = indented_scalar_value(text, "applicationIdentifier", "iPhone")
    for label, identifier in (("Android", android_id), ("iOS", ios_id)):
        if identifier is None:
            errors.append(f"applicationIdentifier.{label}: missing")
        elif is_placeholder_identifier(identifier):
            actions.append(
                f"{label}: applicationIdentifier is a template placeholder "
                f"({identifier or '<empty>'}) — set a real reverse-DNS id before release"
            )

    # --- Product / company / version ---------------------------------------
    product = scalar_value(text, "productName")
    if not product:
        errors.append("productName missing")
    company = scalar_value(text, "companyName")
    if company and company.strip().lower() != "defaultcompany":
        actions.append(
            "companyName was changed from DefaultCompany — this also changes the "
            "save path and would orphan existing saves"
        )
    bundle_version = scalar_value(text, "bundleVersion")
    if not bundle_version:
        errors.append("bundleVersion missing")

    # --- Android ------------------------------------------------------------
    version_code = scalar_value(text, "AndroidBundleVersionCode")
    try:
        if version_code is None or int(version_code) < 1:
            errors.append("AndroidBundleVersionCode must be >= 1")
    except ValueError:
        errors.append(f"AndroidBundleVersionCode invalid: {version_code}")

    min_sdk = scalar_value(text, "AndroidMinSdkVersion")
    try:
        if min_sdk is None or int(min_sdk) < 25:
            errors.append("AndroidMinSdkVersion must be >= 25 (Android 7.1)")
    except ValueError:
        errors.append(f"AndroidMinSdkVersion invalid: {min_sdk}")

    target_sdk = scalar_value(text, "AndroidTargetSdkVersion")
    if target_sdk is not None and target_sdk.strip() in ("", "0"):
        actions.append(
            "Android: targetSdkVersion is not pinned (Auto) — pin an up-to-date "
            "API level for Play Store release"
        )

    backend = indented_scalar_value(text, "scriptingBackend", "Android")
    if backend is not None and backend.strip() != "1":
        errors.append("Android scriptingBackend must be IL2CPP (1)")
    elif backend is None:
        errors.append("Android scriptingBackend missing")

    architectures = scalar_value(text, "AndroidTargetArchitectures")
    try:
        arch_value = int(architectures) if architectures is not None else -1
    except ValueError:
        arch_value = -1
    if (arch_value & 2) != 2:
        errors.append("AndroidTargetArchitectures must include ARM64 (bit 2)")

    use_keystore = scalar_value(text, "androidUseCustomKeystore")
    keystore_name = scalar_value(text, "AndroidKeystoreName")
    if use_keystore != "1" or not keystore_name:
        actions.append(
            "Android: release signing (keystore) is not configured — owner action "
            "before publishing"
        )

    # --- iOS ----------------------------------------------------------------
    target_os = scalar_value(text, "iOSTargetOSVersionString")
    os_version = parse_version(target_os)
    if os_version is None or os_version < (15, 0):
        errors.append(
            f"iOSTargetOSVersionString must be >= 15.0 (got {target_os!r})"
        )

    sdk_version = scalar_value(text, "iPhoneSdkVersion")
    if sdk_version is not None and sdk_version.strip() != "988":
        errors.append("iPhoneSdkVersion must be Device SDK (988)")
    elif sdk_version is None:
        errors.append("iPhoneSdkVersion missing")

    build_number = indented_scalar_value(text, "buildNumber", "iPhone")
    if not build_number or build_number.strip() in ("", "0"):
        actions.append(
            "iOS: buildNumber is 0 — set a positive integer build number for App Store"
        )

    team_id = scalar_value(text, "appleDeveloperTeamID")
    automatic = scalar_value(text, "appleEnableAutomaticSigning")
    if (not team_id) and automatic != "1":
        actions.append(
            "iOS: signing (Apple Developer Team / provisioning profile) is not "
            "configured — owner action before publishing"
        )

    # --- Orientation --------------------------------------------------------
    portrait = scalar_value(text, "allowedAutorotateToPortrait")
    portrait_upside_down = scalar_value(text, "allowedAutorotateToPortraitUpsideDown")
    landscape_left = scalar_value(text, "allowedAutorotateToLandscapeLeft")
    landscape_right = scalar_value(text, "allowedAutorotateToLandscapeRight")
    landscape_only = (
        portrait == "0"
        and portrait_upside_down == "0"
        and (landscape_left == "1" or landscape_right == "1")
    )
    if not landscape_only:
        errors.append("Orientation must be landscape-only (portrait disabled)")

    # --- Report -------------------------------------------------------------
    for action in actions:
        print("  action: " + action)
    if errors:
        print(f"{len(errors)} problem(s) found:")
        for error in errors:
            print("  " + error)
        return 1

    print(
        f"OK: deterministic mobile build configuration passed "
        f"({len(scenes)} build scene(s)); {len(actions)} owner action(s) listed above."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
