#!/usr/bin/env python3
"""Validate R30's screen coverage by the unified UI components.

R30 (the complete mobile redesign) is delivered in five blocks: textured
surfaces + the main menu, the shared `GameplayHud.Heading`, the shared
`GameplayHud.Card`/`Divider`, the shared `SystemArtwork.Window`/notices, and this
final block — a single coverage summary that proves every required screen group
actually uses those components. Without Unity this validator re-reads the sources
and confirms, per group, the representative call-site markers, then prints a
coverage table.

Groups: (1) main menu / login / servers / connection / settings; (2) gameplay HUD
and context actions; (3) inventory / equipment / quick slots; (4) craft / recipes
/ queue; (5) building / construction selection; (6) stations / containers;
(7) map / pause / notices / system windows.

Run from the repository root:  python3 tools/validate_ui_coverage.py
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SCRIPTS = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Scripts"
EDITOR = ROOT / "IslandSurvival" / "Assets" / "_Game" / "Editor"
UI = SCRIPTS / "UI"
PLAYER = SCRIPTS / "Player"

HUD = UI / "GameplayHud.cs"
ART = UI / "IslandArt.cs"
SYSTEM = UI / "SystemArtwork.cs"
STATION = UI / "StationArtwork.cs"
CRAFT = UI / "CraftArtwork.cs"
CONSTRUCTION = UI / "ConstructionArtwork.cs"
INVENTORY = UI / "InventoryArtwork.cs"
HUDART = UI / "HudArtwork.cs"
BUTTON = UI / "IslandButton.cs"
PRESENTATION = UI / "MainMenu.Presentation.cs"
ACCESS = UI / "MainMenu.Access.cs"
PAUSE = PLAYER / "GamePause.cs"
NETWORK = PLAYER / "SandboxNetwork.cs"
PLAYERINV = PLAYER / "PlayerInventory.cs"
PANEL = PLAYER / "PlayerInventory.Panel.cs"
VISUAL = PLAYER / "PlayerInventory.Visual.cs"
RESEARCH = PLAYER / "PlayerInventory.ResearchUI.cs"
STORAGE = PLAYER / "PlayerInventory.Storage.cs"
BUILDER = PLAYER / "HouseBuilder.cs"
GATHER = PLAYER / "ResourceGatherer.cs"
CHECKS = EDITOR / "UiCoverageChecks.cs"

# (group name, [(file, marker), ...]) — every marker must appear in its file.
SCREENS = (
    ("Главное меню, вход, серверы, подключение, настройки", (
        (PRESENTATION, 'primary ? ArtSurface.MenuPrimary : ArtSurface.MenuSecondary'),
        (PRESENTATION, 'HomeButton(3, "Новый матч", "play", OpenMatchBrowser, primary: true)'),
        (PRESENTATION, 'HomeButton(2, "Одиночная игра", "map", () => LaunchIsland(0))'),
        (PRESENTATION, 'HomeButton(1, "Песочница", "lan", () => LaunchIsland(0, offlineSandbox: true))'),
        (ACCESS, 'AccessButton(servers.transform, "Локальная сеть", "lan"'),
        (PRESENTATION, 'IslandArt.StyleImage(loading, ArtSurface.SystemPanel)'),
        (ACCESS, 'IslandTheme.StyleField(field, image, ArtSurface.AccountField)'),
        (ACCESS, 'authNotice = BuildNotice(auth.transform, "Account status",'),
        (ACCESS, 'serverNotice = BuildNotice(servers.transform, "Server status",'),
        (BUTTON, 'public sealed class IslandButton : Button'),
    )),
    ("Игровой HUD и контекстные действия", (
        (PLAYERINV, 'GameplayHud.Tab(ToggleRect, packActive ? "Закрыть" : "Инвентарь",'),
        (PLAYERINV, 'HudArtwork.ContextAction(PickupRect, "pickup",'),
        (PLAYERINV, 'StationArtwork.Command(StorageOpenRect, caption, glyph,'),
        (NETWORK, 'IslandArt.DrawStill(panel, ArtSurface.HudPanel)'),
        (NETWORK, 'GameplayHud.DrawCompass(new GameplayHudLayout(safe).Compass,'),
        (NETWORK, 'GameplayHud.MiniMap(layout.MiniMap, mapTexture, mapVisible,'),
        (GATHER, 'HudArtwork.Reticle(new Rect(center.x - reticle * .5f,'),
        (GATHER, 'HudArtwork.TargetHint(hint, ItemCatalog.Get(target.Kind).Name,'),
    )),
    ("Инвентарь, экипировка и быстрые слоты", (
        (PANEL, 'IslandArt.DrawStill(layout.Backing(layout.Equipment), ArtSurface.InventoryPanel)'),
        (PANEL, 'GameplayHud.Heading(layout.Row(layout.Equipment, .04f, .54f), "Экипировка", "equipment", IslandTheme.Accent)'),
        (PANEL, 'GameplayHud.Heading(layout.Row(layout.Pack, .04f, .54f), "Инвентарь", "bag", IslandTheme.Accent,'),
        (PANEL, 'InventoryArtwork.Equipment(rect, i, worn ?'),
        (PANEL, 'SystemArtwork.Notice(layout.Footer, hint, profileConflict ?'),
        (VISUAL, 'HudArtwork.Slot(rect, IslandArt.State(true, active, mobile && active && HudArtwork.PointerPressed(rect)))'),
    )),
    ("Крафт, рецепты и очереди", (
        (RESEARCH, 'GameplayHud.Card(card, layout.Title, cardTitle, "hammer", cardReadout, ArtSurface.CraftPanel)'),
        (RESEARCH, 'CraftArtwork.Recipe(rect, Art(kind), ItemCatalog.Get(kind).Name,'),
        (RESEARCH, 'CraftArtwork.Empty(layout.Results,'),
        (RESEARCH, 'SystemArtwork.Notice(layout.Status, hint, block.Length > 0'),
        (CRAFT, 'internal static void Recipe(Rect rect, Texture2D texture, string title, string status, string glyph,'),
    )),
    ("Строительство и выбор конструкции", (
        (BUILDER, 'GameplayHud.Card(layout.LeftPanel, layout.LeftHeader, "Обслуживание", "repair", null, ArtSurface.BuildPanel)'),
        (BUILDER, 'GameplayHud.Card(picker, layout.RightHeader, "Постройка", "build", free ? null : $"{wood} дер.", ArtSurface.BuildPanel)'),
        (BUILDER, 'ConstructionArtwork.Choice(rect, Names[i], free ? 0 : Costs[i],'),
        (PLAYERINV, 'GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Замок", "lock", null, ArtSurface.BuildPanel)'),
        (PLAYERINV, 'GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Взлом", "lockpick", null, ArtSurface.BuildPanel)'),
    )),
    ("Станции и контейнеры", (
        (STORAGE, 'StationArtwork.Heading(StationArtwork.Region(title, 0, 0, .73f, 1), activeStorage.name, glyph, IslandTheme.Accent)'),
        (STORAGE, 'StationArtwork.Capacity(StationArtwork.Region(title, .75f, 0, .25f, 1), occupied, storage.counts.Length)'),
        (STORAGE, 'StationArtwork.FurnaceBay(rect, i, bayState)'),
        (RESEARCH, 'StationArtwork.Heading(layout.ResearchTitle, "Исследовательский стол", "research", IslandTheme.Accent)'),
        (STATION, 'internal static void Heading(Rect rect, string title, string glyph, Color color)'),
    )),
    ("Карта, пауза, уведомления и системные окна", (
        (HUD, 'Heading(layout.Title, "Карта острова", "map", IslandTheme.Accent)'),
        (PLAYERINV, 'GameplayHud.DrawMapBase(layout, soloMapTexture, soloMapVisible)'),
        (NETWORK, 'GameplayHud.DrawMapBase(layout, mapTexture, mapVisible)'),
        (PAUSE, 'SystemArtwork.Window(layout.Panel, new Rect(header.x, header.y, header.width * .50f, h), "Пауза", "pause")'),
        (PAUSE, 'SystemArtwork.Window(layout.Panel, layout.Header, "Выход в главное меню", "exit")'),
        (NETWORK, 'SystemArtwork.Window(panel, StartupFailureHeader(panel), title, "error")'),
        (SYSTEM, 'internal static void Window(Rect panel, Rect header, string title, string glyph, string readout = null)'),
    )),
)

# Shared-component composition markers that tie the whole hierarchy together.
COMPONENTS = (
    (ART, 'internal static void DrawStill(Rect rect, ArtSurface surface, ArtState state = ArtState.Normal)'),
    (HUD, 'internal static void Heading(Rect rect, string title, string icon, Color accent, string readout = null)'),
    (HUD, 'internal static void Card(Rect panel, Rect header, string title, string icon, string readout = null,'),
    (HUD, 'internal static void Divider(Rect rect, Color color)'),
    (SYSTEM, 'internal static void Window(Rect panel, Rect header, string title, string glyph, string readout = null)'),
    (SYSTEM, 'internal static void Notice(Rect rect, string message, NoticeTone tone, float fontSize, float pulse = 0f)'),
    (HUD, 'IslandArt.DrawStill(panel, surface);\n            Heading(header, title, icon, IslandTheme.Accent, readout);'),
    (SYSTEM, 'IslandArt.DrawStill(panel, ArtSurface.SystemPanel);\n            Heading(header, title, glyph, readout);'),
)


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def check_components() -> None:
    for path, marker in COMPONENTS:
        if marker not in read(path):
            raise SystemExit(f"Общий компонент потерян в {path.relative_to(ROOT)}: {marker}")


def check_coverage() -> None:
    for group, markers in SCREENS:
        for path, marker in markers:
            if marker not in read(path):
                raise SystemExit(
                    f"Экран «{group}» не использует единый компонент "
                    f"в {path.relative_to(ROOT)}: {marker}")


def check_self_checks() -> None:
    checks = read(CHECKS)
    if 'MenuItem("Island Survival/Проверить охват всех экранов")' not in checks:
        raise SystemExit("UiCoverageChecks menu item missing")
    if "CheckCoverageContract()" not in checks:
        raise SystemExit("UiCoverageChecks.CheckCoverageContract not called")
    meta = CHECKS.with_suffix(".cs.meta")
    if not meta.is_file():
        raise SystemExit("UiCoverageChecks meta missing")
    guid = meta.read_text(encoding="utf-8")
    if not re.search(r"guid: [0-9a-f]{32}", guid):
        raise SystemExit("UiCoverageChecks meta GUID missing or malformed")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.parse_args()

    check_components()
    check_coverage()
    check_self_checks()

    total = sum(len(markers) for _, markers in SCREENS)
    components = len(COMPONENTS)
    print(f"Охват R30: {len(SCREENS)} групп экранов, {total} маркеров использования единых "
          f"компонентов, {components} составных проверок общих компонентов — "
          "меню, HUD, инвентарь, крафт, строительство, станции, карта, пауза и уведомления "
          "разделяют единую иерархию «поверхность → заголовок/карточка → делитель/окно».")


if __name__ == "__main__":
    sys.exit(main())
