using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of the "save world and player
    // progress" path: save directory and snapshot naming, the profile and
    // container slot schema, legacy save migration, per-mode profile isolation
    // and the host world snapshot (.hash/.bak) recovery that gates building,
    // resource, drop and station admission. Like the scene and menu checks, the
    // live file system and Unity transport cannot run on the VPS, so this
    // command validates the contracts on the Mac and keeps the runtime-only
    // parts explicit: actual writes, suspend/exit flushes and cross-device
    // restore still need Play Mode on the Mac and on devices.
    public static class WorldSaveChecks
    {
        [MenuItem("Island Survival/Проверить сохранение мира и прогресса")]
        public static void ValidateWorldSave()
        {
            // Save directory isolation and snapshot naming for every world and
            // profile file (solo, LAN sandbox and Dedicated data directory).
            PersistencePaths.CheckRootResolution();
            // Serialized profile and container slot schemas: malformed saves
            // must be rejected before they can corrupt a live session.
            PlayerInventory.CheckProfileWorldValidation();
            PlayerInventory.CheckStoredSlotValidation();

            // Legacy scene-less or cross-scene profiles must migrate without
            // loss, and must never be written into the wrong island.
            string migrationDirectory = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
            var migrationRoot = new GameObject("Проверка миграции профиля между сценами");
            migrationRoot.SetActive(false); // Avoid Awake and access to the real save.
            try { migrationRoot.AddComponent<PlayerInventory>().CheckSceneSaveMigration(migrationDirectory); }
            finally { Object.DestroyImmediate(migrationRoot); }

            // Solo, authenticated LAN and shared LAN roles must each resolve to
            // a distinct profile file so progress cannot leak across modes.
            var isolationRoot = new GameObject("Проверка изоляции профиля одиночной игры");
            isolationRoot.SetActive(false);
            try { isolationRoot.AddComponent<PlayerInventory>().CheckSoloProfileIsolation(); }
            finally { Object.DestroyImmediate(isolationRoot); }

            // Host world snapshot integrity: a stale or missing copy is never
            // authorized, and recovery replays exactly one pickup debit.
            DropPersistence.CheckHostWorldRecovery();

            EditorUtility.DisplayDialog("Проверка сохранения мира и прогресса",
                "Проверены каталог и имена снимков мира и профиля, схема профиля и слотов контейнеров, " +
                "перенос legacy-сохранений без потери, изоляция профиля одиночной/LAN-игры и " +
                "восстановление снимка мира хоста (.hash/.bak) с допуском построек, ресурсов, предметов и станций. " +
                "Фактическая запись, сброс при выходе и восстановление на устройствах подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
