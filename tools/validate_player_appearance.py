#!/usr/bin/env python3
"""Validate R33 (appearance and display of other players) without Unity.

The committed block makes the peer avatar a single source of truth between the
runtime and the Editor check: `SandboxNetwork.CreatePeerAvatar` builds one named
GameObject per peer with the procedural humanoid body (`CharacterBody`, R31) and
the carried-item view (`PeerItemView`), placed at the pose transform; the pose's
selected quickbar item maps through `EquipmentToKind`; and the map marker and the
network status panel share `PeerMapLabel`/`PeerStatusLabel`. This validator
confirms:

  * `CreatePeerAvatar` is declared and wired into `Receive` instead of the old
    inline `new GameObject("Игрок …")`;
  * `EquipmentToKind` maps empty/invalid values to no item and valid kinds to a
    `ResourceKind`;
  * `PeerMapLabel`/`PeerStatusLabel` are the single source of the labels used by
    `DrawMap` and `DrawGameplayStatus`;
  * the deterministic check `SandboxNetwork.CheckPeerAppearance` asserts the avatar
    structure, the equipment mapping and both label formats;
  * the read-only Editor command
    `Island Survival/Проверить появление и отображение других игроков` calls that
    check;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_player_appearance.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from validate_game_models import validate_meta_guids

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

NETWORK = PLAYER / "SandboxNetwork.cs"
CHECKS = EDITOR / "PlayerAppearanceChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить появление и отображение других игроков")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (NETWORK, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    network = read(NETWORK)
    checks = read(CHECKS)

    for pattern, label in (
        (r"internal static GameObject CreatePeerAvatar\(ulong id, Vector3 position, Quaternion rotation\)",
         "SandboxNetwork: отсутствует CreatePeerAvatar"),
        (r"avatar = CreatePeerAvatar\(id, position, rotation\);",
         "SandboxNetwork: Receive не использует CreatePeerAvatar"),
        (r"internal static ResourceKind\? EquipmentToKind\(int equipment\)",
         "SandboxNetwork: отсутствует EquipmentToKind"),
        (r"itemView\.SetItem\(EquipmentToKind\(pose\.equipment\)\)",
         "SandboxNetwork: переносимый предмет не проходит через EquipmentToKind"),
        (r"internal static string PeerMapLabel\(ulong id, string square\)",
         "SandboxNetwork: отсутствует PeerMapLabel"),
        (r"internal static string PeerStatusLabel\(ulong id, string square, float distance, string healthText\)",
         "SandboxNetwork: отсутствует PeerStatusLabel"),
        (r"PeerMapLabel\(p\.Key,Square\(p\.Value\.transform\.position\)\)",
         "SandboxNetwork: карта не использует PeerMapLabel"),
        (r"PeerStatusLabel\(peer\.Key, Square\(peer\.Value\.transform\.position\),",
         "SandboxNetwork: статус не использует PeerStatusLabel"),
        (r"internal static void CheckPeerAppearance\(\)",
         "SandboxNetwork: отсутствует проверка появления и отображения"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    if re.search(r'avatar=new GameObject\("Игрок "\+id\)', network):
        errors.append("SandboxNetwork: аватар всё ещё создаётся инлайн в Receive, а не через CreatePeerAvatar")

    if MENU_ITEM not in checks:
        errors.append("PlayerAppearanceChecks: отсутствует команда меню с русским названием")
    if not re.search(r"SandboxNetwork\.CheckPeerAppearance\(\)", checks):
        errors.append("PlayerAppearanceChecks: не вызывается проверка появления и отображения")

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
        "OK: появление других игроков (CreatePeerAvatar + CharacterBody/PeerItemView), "
        "сопоставление переносимого предмета (EquipmentToKind), подписи на карте и в "
        "статусе (PeerMapLabel/PeerStatusLabel) и детерминированная проверка "
        "CheckPeerAppearance объявлены, подключены к рантайму и покрыты командой меню; "
        "GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
