#!/usr/bin/env python3
"""Validate R32 (footstep, environment, interface and action sounds) without Unity.

Footsteps, environment loops and world/action sounds were already shipped in V11
(`Resources/IslandAudio`, `IslandAudio`, `RaidEffects`, audited by
`GameplayFeedbackChecks`). The missing R32 piece is the interface layer:
deterministic tap/confirm/back/error signals plus their wiring into the menus and
the HUD. This validator confirms:

  * `IslandUiAudio` declares the four interface sounds, their resource names, the
    playback helpers and the deterministic contract check;
  * the tap sound is wired into the uGUI menu buttons (`IslandButton`), the IMGUI
    system buttons (`SystemArtwork`) and the HUD buttons (`GameplayHud`);
  * confirmation/error signals are wired into the notice tone handling
    (`MainMenu.SetNotice`) and the pause menu (confirm/back);
  * the read-only Editor command
    `Island Survival/Проверить звуки шагов, окружения, интерфейса и действий`
    calls both the existing audio asset audit and the interface contract check;
  * the four UI clips are present with valid, unique Unity GUIDs.

Run from any directory with: python3 tools/validate_game_audio.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from validate_game_models import validate_meta_guids

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "IslandSurvival/Assets/_Game/Scripts/UI"
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
AUDIO = ROOT / "IslandSurvival/Assets/_Game/Resources/IslandUiAudio"

UI_AUDIO = UI / "IslandUiAudio.cs"
BUTTON = UI / "IslandButton.cs"
SYSTEM = UI / "SystemArtwork.cs"
HUD = UI / "GameplayHud.cs"
ACCESS = UI / "MainMenu.Access.cs"
PAUSE = PLAYER / "GamePause.cs"
CHECKS = EDITOR / "GameAudioChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить звуки шагов, окружения, интерфейса и действий")'
UI_NAMES = ["UiClick", "UiConfirm", "UiBack", "UiError"]


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (UI_AUDIO, BUTTON, SYSTEM, HUD, ACCESS, PAUSE, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    ui = read(UI_AUDIO)
    button = read(BUTTON)
    system = read(SYSTEM)
    hud = read(HUD)
    access = read(ACCESS)
    pause = read(PAUSE)
    checks = read(CHECKS)

    for pattern, label in (
        (r"internal enum Sound \{ Click, Confirm, Back, Error \}",
         "IslandUiAudio: отсутствует перечисление звуков интерфейса"),
        (r'internal static readonly string\[\] Names = \{ "UiClick", "UiConfirm", "UiBack", "UiError" \};',
         "IslandUiAudio: отсутствует каталог имён звуков интерфейса"),
        (r"internal static void Click\(\) => Play\(Sound\.Click\);",
         "IslandUiAudio: отсутствует сигнал касания"),
        (r"internal static void Confirm\(\) => Play\(Sound\.Confirm\);",
         "IslandUiAudio: отсутствует сигнал подтверждения"),
        (r"internal static void Back\(\) => Play\(Sound\.Back\);",
         "IslandUiAudio: отсутствует сигнал возврата"),
        (r"internal static void Error\(\) => Play\(Sound\.Error\);",
         "IslandUiAudio: отсутствует сигнал ошибки"),
        (r"internal static void CheckInterfaceContract\(\)",
         "IslandUiAudio: отсутствует проверка договора интерфейса"),
        (r'Resources\.Load<AudioClip>\("IslandUiAudio/" \+ Names\[index\]\)',
         "IslandUiAudio: не загружает звук интерфейса из ресурсов"),
    ):
        if not re.search(pattern, ui):
            errors.append(label)

    for pattern, label in (
        (r"public override void OnPointerClick\(PointerEventData eventData\)",
         "IslandButton: отсутствует переопределение клика"),
        (r"IslandUiAudio\.Click\(\);", "IslandButton: не воспроизводит звук касания"),
    ):
        if not re.search(pattern, button):
            errors.append(label)

    for pattern, label in (
        (r"IslandUiAudio\.Sound clickSound = IslandUiAudio\.Sound\.Click",
         "SystemArtwork: кнопка не поддерживает звук клика"),
        (r"if \(clicked\) IslandUiAudio\.Play\(clickSound\);",
         "SystemArtwork: не воспроизводит звук по клику"),
    ):
        if not re.search(pattern, system):
            errors.append(label)

    if not re.search(r"if \(clicked\) IslandUiAudio\.Click\(\);", hud):
        errors.append("GameplayHud: кнопка не воспроизводит звук касания")

    for pattern, label in (
        (r"if \(tone == NoticeTone\.Error\) IslandUiAudio\.Error\(\);",
         "MainMenu.SetNotice: не воспроизводит сигнал ошибки"),
        (r"else if \(tone == NoticeTone\.Success\) IslandUiAudio\.Confirm\(\);",
         "MainMenu.SetNotice: не воспроизводит сигнал подтверждения"),
    ):
        if not re.search(pattern, access):
            errors.append(label)

    for pattern, label in (
        (r"IslandUiAudio\.Sound\.Confirm", "GamePause: не воспроизводит сигнал подтверждения"),
        (r"IslandUiAudio\.Sound\.Back", "GamePause: не воспроизводит сигнал возврата"),
    ):
        if not re.search(pattern, pause):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("GameAudioChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (r"GameplayFeedbackChecks\.CheckAudioAssets\(\);",
         "GameAudioChecks: не вызывается проверка шагов, окружения и действий"),
        (r"IslandUiAudio\.CheckInterfaceContract\(\);",
         "GameAudioChecks: не вызывается проверка звуков интерфейса"),
    ):
        if not re.search(pattern, checks):
            errors.append(label)

    # The four interface clips must exist with a sibling .meta and unique GUIDs.
    for name in UI_NAMES:
        wav = AUDIO / (name + ".wav")
        meta = AUDIO / (name + ".wav.meta")
        if not wav.is_file() or not meta.is_file():
            errors.append(f"Отсутствует звук интерфейса или его метаданные: {name}")

    meta_paths = list((ROOT / "IslandSurvival/Assets").rglob("*.meta"))
    try:
        guids = validate_meta_guids(meta_paths)
    except (OSError, UnicodeError, ValueError) as error:
        errors.append(f"Ошибка метаданных Unity: {error}")
    else:
        print(f"Уникальные GUID метаданных: {len(guids)}")

    if errors:
        return fail(errors)

    print(
        "OK: звуки интерфейса (касание/подтверждение/возврат/ошибка) объявлены, "
        "подключены к меню и HUD, покрыты детерминированной проверкой, а шаги, "
        "окружение и действия проверяются существующим аудитом; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
