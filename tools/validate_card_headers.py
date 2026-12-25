#!/usr/bin/env python3
"""Validate R30's unified panel card (surface + heading + divider).

The second R30 block gives the craft and construction panels one shared visual
hierarchy: a panel surface, the `GameplayHud.Heading` row and a thin accent
divider, composed by `GameplayHud.Card`. This validator verifies, without Unity:

  * the `GameplayHud.Card` and `GameplayHud.Divider` components exist and
    compose the surface/heading/divider pieces in the expected order;
  * the craft grid and the construction (build, maintenance, lock) panels call
    `GameplayHud.Card` with their panel surface and a heading row;
  * the craft card and the construction panel headers re-implement the runtime
    geometry and stay inside the Safe Area without overlapping the content,
    the navigation tabs or the network/vitals panels;
  * the heading icons resolve to real authored PNGs.

Run from the repository root:  python3 tools/validate_card_headers.py
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SCRIPTS = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Scripts"
HUD = SCRIPTS / "UI" / "GameplayHud.cs"
RESEARCH = SCRIPTS / "Player" / "PlayerInventory.ResearchUI.cs"
BUILDER = SCRIPTS / "Player" / "HouseBuilder.cs"
PLAYER = SCRIPTS / "Player" / "PlayerInventory.cs"
ICONS = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Resources" / "IslandUI" / "Art" / "Icons"

# (file, marker) — every runtime call site of the shared card.
CARD_SITES = (
    (RESEARCH, 'GameplayHud.Card(card, layout.Title, cardTitle, "hammer", cardReadout, ArtSurface.CraftPanel)'),
    (BUILDER, 'GameplayHud.Card(layout.LeftPanel, layout.LeftHeader, "Обслуживание", "repair", null, ArtSurface.BuildPanel)'),
    (BUILDER, 'GameplayHud.Card(picker, layout.RightHeader, "Постройка", "build", free ? null : $"{wood} дер.", ArtSurface.BuildPanel)'),
    (PLAYER, 'GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Взлом", "lockpick", null, ArtSurface.BuildPanel)'),
    (PLAYER, 'GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Замок", "lock", null, ArtSurface.BuildPanel)'),
)

HEADER_ICONS = ("hammer", "equipment", "build", "repair", "lock", "lockpick")

# Representative Safe Areas (x, y, w, h) matching the C# Editor audits.
SAFES = (
    (0, 0, 480, 240), (0, 0, 568, 320), (40, 12, 844, 366), (80, 40, 2300, 1060),
    (80, 20, 1120, 700), (160, 40, 1780, 850), (0, 0, 1024, 768), (48, 24, 320, 568),
    (0, 0, 1136, 640), (0, 0, 1920, 1080), (0, 0, 2796, 1290),
)


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


# --- geometry helpers (rect = (x, y, w, h)) ---------------------------------

def craft_r(safe, x, y, w, h):
    sx, sy, sw, sh = safe
    width = min(sw * (.966 if sw < sh * 1.5 else .872), sh * 1.61)
    return (sx + sw / 2 + width * (x - .5), sy + sh * y, width * w, sh * h)


def con_r(safe, x, y, w, h):
    sx, sy, sw, sh = safe
    return (sx + sw * x, sy + sh * y, sw * w, sh * h)


def contains(outer, inner, eps=0.011):
    return (inner[0] >= outer[0] - eps and inner[1] >= outer[1] - eps and
            inner[0] + inner[2] <= outer[0] + outer[2] + eps and
            inner[1] + inner[3] <= outer[1] + outer[3] + eps)


def overlap(a, b):
    return not (a[0] + a[2] <= b[0] or b[0] + b[2] <= a[0] or
                a[1] + a[3] <= b[1] or b[1] + b[3] <= a[1])


def gameplay_unit(safe):
    return min(safe[3], safe[2] * 0.75)


def gameplay_gap(safe):
    return gameplay_unit(safe) * 0.012


def tab(safe, index):
    sx, sy, sw, sh = safe
    gap = gameplay_gap(safe)
    unit = gameplay_unit(safe)
    tab_height = unit * 0.082
    u = min(tab_height, (sw * 0.49 - 7 * gap) / 7.6)
    extra = u * 1.6
    order = (1, 2, 3, 0, 4, 5)[index]
    x = sx + sw - (6 - order) * (u + gap)
    if order <= 3:
        x -= extra
    return (x, sy + gap, u + extra if index == 2 else u, u)


def network(safe):
    sx, sy, sw, sh = safe
    unit = gameplay_unit(safe)
    gap = gameplay_gap(safe)
    w = min(sw * 0.32, unit * 0.62)
    top = tab(safe, 0)[1] + tab(safe, 0)[3]
    return (sx + sw - gap - w, top + gap, w, unit * 0.09)


def vitals(safe):
    sx, sy, sw, sh = safe
    unit = gameplay_unit(safe)
    gap = gameplay_gap(safe)
    w = min(sw * .32, unit * .356)
    top = tab(safe, 0)[1] + tab(safe, 0)[3]
    return (sx + gap, top + gap, w, unit * .219)


def check_component(source):
    card = re.search(
        r"internal static void Card\(Rect panel, Rect header, string title, string icon, string readout = null,\s*\n"
        r"\s*ArtSurface surface = ArtSurface\.Panel\)\s*\{(.*?)\n        \}",
        source, re.S)
    if not card:
        raise SystemExit("GameplayHud.Card component not found")
    body = card.group(1)
    for token in ("IslandArt.DrawStill(panel, surface)", "Heading(header, title, icon",
                  "IslandTheme.Accent", "Divider(", "IslandTheme.Border"):
        if token not in body:
            raise SystemExit(f"GameplayHud.Card lost its {token!r} piece")
    if "internal static void Divider(Rect rect, Color color)" not in source:
        raise SystemExit("GameplayHud.Divider component not found")


def check_call_sites():
    for path, marker in CARD_SITES:
        if marker not in read(path):
            raise SystemExit(f"Card call site missing in {path.relative_to(ROOT)}: {marker}")


def check_geometry():
    cases = checks = 0
    for safe in SAFES:
        # Craft card and heading.
        card = craft_r(safe, 0, .11, 1, .874)
        title = craft_r(safe, .019, .117, .962, .057)
        categories = [craft_r(safe, .018, .19 + i * .086, .178, .08) for i in range(7)]
        search = craft_r(safe, .211, .19, .331, .08)
        clear = craft_r(safe, .548, .19, .061, .08)
        detail = craft_r(safe, .624, .19, .358, .596)
        recipes = [craft_r(safe, .211 + i % 2 * .203, .281 + i // 2 * .14, .195, .131) for i in range(6)]
        pages = [craft_r(safe, .211 + i * .135, .706, .128, .08) for i in range(3)]
        status = craft_r(safe, .018, .796, .964, .056)
        jobs = [craft_r(safe, .018 + i * .155, .863, .149, .105) for i in range(5)]
        cancel = craft_r(safe, .793, .863, .189, .105)

        for rect in (card, title):
            if not contains(safe, rect):
                raise SystemExit("Карточка или заголовок крафта вне безопасной области")
        if not contains(card, title):
            raise SystemExit("Заголовок крафта вне карточки")
        for rect in (categories[0], search, detail):
            if overlap(title, rect):
                raise SystemExit("Заголовок крафта пересекает содержимое")
        craft_content = categories + [search, clear, detail] + recipes + pages + [status] + jobs + [cancel]
        for i, rect in enumerate(craft_content):
            if not contains(card, rect) or any(overlap(rect, tab(safe, j)) for j in range(6)):
                raise SystemExit("Элемент крафта вне безопасной области")
            for other in craft_content[:i]:
                if overlap(rect, other):
                    raise SystemExit("Перекрытие элементов крафта")
            checks += 1

        # Construction panels, headers and cards.
        left = con_r(safe, .515, .203, .182, .414)
        right = con_r(safe, .789, .203, .201, .414)
        left_header = con_r(safe, .522, .206, .168, .041)
        right_header = con_r(safe, .796, .206, .187, .041)
        left_cards = [con_r(safe, .522, .251 + i * .072, .168, .069) for i in range(5)]
        right_cards = [con_r(safe, .796, .251 + i * .072, .187, .069) for i in range(5)]
        target = con_r(safe, .018, .521, .205, .058)
        pickup = con_r(safe, .701, .519, .083, .076)

        panels = [left, right, target, pickup]
        for i, panel in enumerate(panels):
            if not contains(safe, panel):
                raise SystemExit("Панель строительства вне безопасной области")
            for other in panels[:i]:
                if overlap(panel, other):
                    raise SystemExit("Перекрытие панелей строительства")
            for j in range(6):
                if overlap(panel, tab(safe, j)):
                    raise SystemExit("Панель строительства пересекает вкладку")
            if overlap(panel, network(safe)) or overlap(panel, vitals(safe)):
                raise SystemExit("Панель строительства пересекает боковую панель")
            checks += 1

        for panel, header, cards in ((left, left_header, left_cards), (right, right_header, right_cards)):
            if not contains(panel, header):
                raise SystemExit("Заголовок панели строительства вне панели")
            for i, rect in enumerate(cards):
                if not contains(panel, rect):
                    raise SystemExit("Карточка строительства вне панели")
                if overlap(header, rect):
                    raise SystemExit("Заголовок панели строительства пересекает карточку")
                if i > 0 and overlap(cards[i - 1], rect):
                    raise SystemExit("Перекрытие карточек строительства")
                checks += 1

        cases += 1

    # The compact construction choice keeps the 44 px touch floor on the
    # smallest supported landscape (0.069 * 640 = 44.16).
    phone = (0, 0, 1136, 640)
    right_card_h = con_r(phone, .796, .251, .187, .069)[3]
    if right_card_h < 44:
        raise SystemExit("Карточка выбора конструкции меньше порога касания")
    return cases, checks


def check_icons():
    for name in HEADER_ICONS:
        png = ICONS / f"{name}.png"
        if not png.is_file():
            raise SystemExit(f"Heading icon PNG missing: {png.relative_to(ROOT)}")


def check_self_checks():
    hud = read(HUD)
    if "Contained(layout.LeftPanel, layout.LeftHeader)" not in hud or \
            "Contained(layout.RightPanel, layout.RightHeader)" not in hud:
        raise SystemExit("ConstructionHudLayout.CheckLayout не проверяет заголовки панелей")
    research = read(RESEARCH)
    if "RequireInside(layout.Card)" not in research or "RequireInside(layout.Title)" not in research:
        raise SystemExit("CheckResearchUiSafeArea не проверяет карточку и заголовок крафта")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.parse_args()

    check_component(read(HUD))
    check_call_sites()
    cases, checks = check_geometry()
    check_icons()
    check_self_checks()

    print(f"{len(CARD_SITES)} панелей используют GameplayHud.Card; {len(HEADER_ICONS)} иконок; "
          f"{cases} раскладок, {checks} проверок геометрии — карточки крафта и строительства "
          "разделяют единую иерархию «поверхность → заголовок → делитель».")


if __name__ == "__main__":
    sys.exit(main())
