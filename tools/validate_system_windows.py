#!/usr/bin/env python3
"""Validate R30's unified system windows and notifications.

The fourth R30 block gives the pause panel, its exit confirmation and the
connection-failure dialog one shared visual hierarchy — a SystemPanel surface,
the shared amber-tick system heading and a thin accent divider, composed by
`SystemArtwork.Window` — and unifies every notice (menu and in-game) on the
single SystemUI notice surface/icon family. This validator verifies, without
Unity:

  * the `SystemArtwork.Window`/`SystemArtwork.WindowDivider` components exist
    and compose the surface/heading/divider pieces in the expected order;
  * the system heading carries the same amber accent tick as the gameplay
    `GameplayHud.Heading`;
  * the pause, exit-confirmation and connection-failure windows call
    `SystemArtwork.Window` instead of drawing the surface and heading by hand;
  * all five menu notices (home, LAN, account, password, server) are built with
    `system: true`, so they resolve to the SystemUI family;
  * the divider geometry stays inside the panel and below the header across the
    representative system-panel sizes;
  * the notice/glyph assets resolve to real authored PNGs, and the Editor
    command plus its deterministic self-check are wired up.

Run from the repository root:  python3 tools/validate_system_windows.py
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SCRIPTS = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Scripts"
EDITOR = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Editor"
SYSTEM = SCRIPTS / "UI" / "SystemArtwork.cs"
HUD = SCRIPTS / "UI" / "GameplayHud.cs"
PAUSE = SCRIPTS / "Player" / "GamePause.cs"
NETWORK = SCRIPTS / "Player" / "SandboxNetwork.cs"
ACCESS = SCRIPTS / "UI" / "MainMenu.Access.cs"
PRESENTATION = SCRIPTS / "UI" / "MainMenu.Presentation.cs"
CHECKS = EDITOR / "SystemWindowsChecks.cs"
SYSTEMUI = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Resources" / "IslandUI" / "SystemUI"

# (file, marker) — every runtime call site of the shared system window.
WINDOW_SITES = (
    (PAUSE, 'SystemArtwork.Window(layout.Panel, new Rect(header.x, header.y, header.width * .50f, h), "Пауза", "pause")'),
    (PAUSE, 'SystemArtwork.Window(layout.Panel, layout.Header, "Выход в главное меню", "exit")'),
    (NETWORK, 'SystemArtwork.Window(panel, StartupFailureHeader(panel), title, "error")'),
)

# (file, marker) — every menu notice must use the SystemUI family.
NOTICE_SITES = (
    (PRESENTATION, 'system: true);'),
    (ACCESS, 'system: true);'),
)

SYSTEM_GLYPHS = ("pause", "play", "exit", "back", "save", "success", "error", "retry")
NOTICE_TONES = ("info", "waiting", "success", "offline", "error")

SAFES = (
    (0, 0, 480, 240), (0, 0, 568, 320), (40, 12, 844, 366), (80, 40, 2300, 1060),
    (0, 0, 1024, 768), (48, 24, 320, 568), (0, 0, 1136, 640), (0, 0, 2796, 1290),
)


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


# --- geometry helpers (rect = (x, y, w, h)) ---------------------------------

def clamp(value, low, high):
    return max(low, min(high, value))


def fit_rect_to_area(rect, area):
    x, y, w, h = rect
    ax, ay, aw, ah = area
    width = min(max(0.0, w), aw)
    height = min(max(0.0, h), ah)
    nx = clamp(x, ax, ax + aw - width)
    ny = clamp(y, ay, ay + ah - height)
    return (nx, ny, width, height)


def pause_panel(safe):
    sx, sy, sw, sh = safe
    wide = sw >= sh
    if wide:
        width = min(sw * 0.45, sh * 0.85)
        height = sh * clamp(430.0 / sh, 0.70, 0.92)
        rect = (sx + sw - width - sw * 0.025, sy + (sh - height) / 2, width, height)
    else:
        width = min(max(320.0, sh * 0.76), sw)
        height = sh * 0.8
        rect = (sx + (sw - width) / 2, sy + (sh - height) / 2, width, height)
    return fit_rect_to_area(rect, safe)


def pause_header(safe):
    panel = pause_panel(safe)
    px, py, pw, ph = panel
    row = clamp(safe[3] * 0.065, 48.0, 68.0)
    pad = clamp(ph * 0.035, 8.0, 24.0)
    return (px + pad, py + pad, pw - pad * 2, row)


def failure_panel(safe):
    sx, sy, sw, sh = safe
    width = min(sw * 0.90, sh * 1.65)
    height = sh * 0.82
    return (sx + (sw - width) / 2, sy + (sh - height) / 2, width, height)


def failure_header(panel):
    px, py, pw, ph = panel
    pad = ph * 0.04
    return (px + pad, py + pad, pw - pad * 2, ph * 0.20)


def divider(panel, header):
    px, py, pw, ph = panel
    hx, hy, hw, hh = header
    inset = pw * 0.03
    return (px + inset, hy + hh + hh * 0.08, pw - inset * 2, max(1.0, hh * 0.12))


def contains(outer, inner, eps=0.011):
    return (inner[0] >= outer[0] - eps and inner[1] >= outer[1] - eps and
            inner[0] + inner[2] <= outer[0] + outer[2] + eps and
            inner[1] + inner[3] <= outer[1] + outer[3] + eps)


def check_component(source):
    window = re.search(
        r"internal static void Window\(Rect panel, Rect header, string title, string glyph, string readout = null\)\s*\{(.*?)\n        \}",
        source, re.S)
    if not window:
        raise SystemExit("SystemArtwork.Window component not found")
    body = window.group(1)
    for token in ("IslandArt.DrawStill(panel, ArtSurface.SystemPanel)",
                  "Heading(header, title, glyph, readout)",
                  "GameplayHud.Divider(WindowDivider(panel, header)", "IslandTheme.WithAlpha"):
        if token not in body:
            raise SystemExit(f"SystemArtwork.Window lost its {token!r} piece")
    if "internal static Rect WindowDivider(Rect panel, Rect header)" not in source:
        raise SystemExit("SystemArtwork.WindowDivider component not found")
    heading = re.search(
        r"internal static void Heading\(Rect rect, string title, string glyph, string readout = null\)\s*\{(.*?)\n        \}",
        source, re.S)
    if not heading or "GameplayHud.Fill(" not in heading.group(1):
        raise SystemExit("SystemArtwork.Heading lost its amber accent tick")


def check_call_sites():
    for path, marker in WINDOW_SITES:
        if marker not in read(path):
            raise SystemExit(f"Window call site missing in {path.relative_to(ROOT)}: {marker}")


def check_notice_sites():
    access = read(ACCESS)
    for name in ("authNotice", "passwordNotice", "serverNotice"):
        # Each BuildNotice for the account screens now requests the SystemUI family.
        pattern = re.compile(
            rf"{name} = BuildNotice\([^;]*?system: true\);", re.S)
        if not pattern.search(access):
            raise SystemExit(f"Menu notice not unified to SystemUI: {name}")
    presentation = read(PRESENTATION)
    for name in ("homeNotice", "lanNotice"):
        pattern = re.compile(
            rf"{name} = BuildNotice\([^;]*?system: true\);", re.S)
        if not pattern.search(presentation):
            raise SystemExit(f"Menu notice not unified to SystemUI: {name}")


def check_geometry():
    cases = checks = 0
    for safe in SAFES:
        for panel, header in ((pause_panel(safe), pause_header(safe)),
                              (failure_panel(safe), failure_header(failure_panel(safe)))):
            div = divider(panel, header)
            if not contains(panel, div) or div[1] < header[1] + header[3]:
                raise SystemExit("Делитель системного окна выходит за панель или пересекает заголовок")
            checks += 1
        cases += 1
    return cases, checks


def check_assets():
    for tone in NOTICE_TONES:
        if not (SYSTEMUI / f"notice_{tone}.png").is_file():
            raise SystemExit(f"Notice surface PNG missing: notice_{tone}.png")
        if not (SYSTEMUI / f"system_{tone}.png").is_file():
            raise SystemExit(f"Notice glyph PNG missing: system_{tone}.png")
    for glyph in SYSTEM_GLYPHS:
        if not (SYSTEMUI / f"system_{glyph}.png").is_file():
            raise SystemExit(f"System glyph PNG missing: system_{glyph}.png")


def check_self_checks():
    system = read(SYSTEM)
    if "internal static void CheckSystemWindowContract()" not in system:
        raise SystemExit("SystemArtwork.CheckSystemWindowContract not found")
    if "SystemArtwork.NoticeSurface(tone)" not in read(ACCESS):
        raise SystemExit("CheckAccessArtwork does not verify the SystemUI notice surfaces")
    checks = read(CHECKS)
    if 'MenuItem("Island Survival/Проверить системные окна и уведомления")' not in checks:
        raise SystemExit("SystemWindowsChecks menu item missing")
    meta = CHECKS.with_suffix(".cs.meta")
    if not meta.is_file() or "guid: 3877b174a7c149c8a114e4cd900a0ea9" not in meta.read_text():
        raise SystemExit("SystemWindowsChecks meta GUID missing or changed")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.parse_args()

    check_component(read(SYSTEM))
    check_call_sites()
    check_notice_sites()
    cases, checks = check_geometry()
    check_assets()
    check_self_checks()

    print(f"{len(WINDOW_SITES)} системных окон используют SystemArtwork.Window; "
          f"5 уведомлений меню унифицированы на SystemUI; {cases} раскладок, {checks} проверок делителя; "
          "пауза, подтверждение выхода и диалог ошибки разделяют единую иерархию «поверхность → заголовок → делитель».")


if __name__ == "__main__":
    sys.exit(main())
