using IslandSurvival.Player;
using IslandSurvival.Editor;
using UnityEditor;
using UnityEngine;

public static class PickupTransactionChecks
{
    private static void Check(bool condition, string scenario)
    {
        if (!condition) throw new System.InvalidOperationException(scenario);
    }

    [MenuItem("Island Survival/Проверить подбор в LAN")]
    public static void Run()
    {
        ItemCatalog.CheckDefinitions();
        DropPersistence.CheckNetworkRotationValidation();
        DropPersistence.CheckNetworkSnapshotValidation();
        CheckPlayerComponentSetup();
        SandboxNetwork.CheckClockSync();
        IslandAtmosphere.CheckWeatherCalculation();
        SandboxNetwork.CheckMeleeValidation();
        ResourceGatherer.CheckHitOrdering();
        ResourceGatherer.CheckHitBufferGrowth();
        ResourceGatherer.CheckMaximumHitBufferBoundary();
        SandboxNetwork.CheckRaidRequestValidation();
        SandboxNetwork.CheckCombatReceiptValidation();
        SurvivalVitals.CheckShelterExposure();
        SurvivalVitals.CheckThermalComfort();
        SurvivalVitals.CheckShelterRaycast();
        var combatVitalsRoot = new GameObject("Проверка сохранения боевой квитанции");
        try
        {
            var inventory = combatVitalsRoot.AddComponent<PlayerInventory>();
            combatVitalsRoot.AddComponent<SurvivalVitals>();
            inventory.CheckCombatVitalsSave();
            inventory.CheckSurvivalTickSave();
            combatVitalsRoot.GetComponent<SurvivalVitals>().CheckWound(inventory);
            combatVitalsRoot.GetComponent<SurvivalVitals>().CheckMeleeStaminaSave(inventory);
        }
        finally { Object.DestroyImmediate(combatVitalsRoot); }
        IslandSurvival.UI.GameplayHudLayout.CheckLayout();
        MobileControls.CheckMobileInputValidation();
        MobileControls.CheckSafeAreaLayout();
        HouseBuilder.CheckMobileBuildActionLayout();
        SandboxNetwork.CheckConnectionStatusLabels();
        SandboxNetwork.CheckStartupFailureActionsLayout();
        SandboxNetwork.CheckGameplayHudLayout();
        IslandSurvival.UI.MainMenu.CheckResponsiveLayout();
        IslandSurvival.UI.MainMenu.CheckSecureApiUrlParsing();
        IslandSurvival.UI.MainMenu.CheckGameHostConfiguration();
        PersistencePaths.CheckRootResolution();
        GamePause.CheckGraphicsSettings();
        var resourceCommitRoot = new GameObject("Проверка фиксации добычи гостя");
        try
        {
            var resources = resourceCommitRoot.AddComponent<ResourcePersistence>();
            resources.CheckGuestResourceChanges();
            resources.CheckLocalHarvestCommit(resourceCommitRoot.AddComponent<PlayerInventory>());
            string resourceRecoveryDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
            resources.CheckLocalBackupRecovery(resourceRecoveryDirectory);
            resources.CheckRespawnSave();
            resources.CheckRespawnOverlapBuffer();
        }
        finally { Object.DestroyImmediate(resourceCommitRoot); }
        CheckRaidDistanceCalculation();
        WorldSetupEditor.CheckGenerationDeterminism();
        IslandEnvironment.CheckBiomeWeights();
        var researchUiRoot = new GameObject("Проверка safe area исследований и крафта");
        try { researchUiRoot.AddComponent<PlayerInventory>().CheckResearchUiSafeArea(); }
        finally { Object.DestroyImmediate(researchUiRoot); }
        PlayerInventory.CheckCraftSearch();
        IslandEnvironment.CheckAlphaMapMemoryBudget();
        IslandEnvironment.CheckEnvironmentLodSetup();
        BuildingMaterials.CheckTextureCacheKeys();
        WorldSetupEditor.CheckStationLodAssets();
        CheckStationLodVisuals();
        IslandGrass.CheckGrassStreaming();
        IslandObjectVisibility.CheckVisibilityBudget();
        IslandFoodVisuals.CheckInstanceBatches();
        var mapRoot = new GameObject("Проверка карты одиночной игры");
        try { mapRoot.AddComponent<PlayerInventory>().CheckSoloMapSave(); }
        finally { Object.DestroyImmediate(mapRoot); }
        var soloProfileRoot = new GameObject("Проверка локального профиля одиночной игры");
        soloProfileRoot.SetActive(false);
        try { soloProfileRoot.AddComponent<PlayerInventory>().CheckSoloProfileIsolation(); }
        finally { Object.DestroyImmediate(soloProfileRoot); }
        PlayerInventory.CheckProfileWorldValidation();
        string migrationDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
        var migrationRoot = new GameObject("Проверка миграции профиля между сценами");
        try { migrationRoot.AddComponent<PlayerInventory>().CheckSceneSaveMigration(migrationDirectory); }
        finally { Object.DestroyImmediate(migrationRoot); }
        PlayerInventory.CheckStoredSlotValidation();
        var transactionRoot = new GameObject("Проверка крафта и износа");
        try { transactionRoot.AddComponent<PlayerInventory>().CheckCraftAndWearSave(); }
        finally { Object.DestroyImmediate(transactionRoot); }
        var grantRoot = new GameObject("Проверка сохранения выдачи песочницы");
        try { grantRoot.AddComponent<PlayerInventory>().CheckSandboxGrantSave(); }
        finally { Object.DestroyImmediate(grantRoot); }
        var consumableRoot = new GameObject("Проверка употребления предмета");
        try
        {
            var inventory = consumableRoot.AddComponent<PlayerInventory>();
            inventory.CheckConsumableCommit(consumableRoot.AddComponent<SurvivalVitals>());
        }
        finally { Object.DestroyImmediate(consumableRoot); }
        var sleepingBagRoot = new GameObject("Проверка размещения спальника");
        try
        {
            var inventory = sleepingBagRoot.AddComponent<PlayerInventory>();
            var controller = sleepingBagRoot.AddComponent<PlayerController>();
            inventory.CheckSleepingBagCommit(controller);
            controller.CheckRespawnCooldownCommit();
            controller.CheckRespawnClearance();
        }
        finally { Object.DestroyImmediate(sleepingBagRoot); }
        var deathRoot = new GameObject("Проверка потери инвентаря при смерти");
        try { deathRoot.AddComponent<PlayerInventory>().CheckDeathDropSave(); }
        finally { Object.DestroyImmediate(deathRoot); }
        DropPersistence.CheckDeathJournalRecovery();
        var legacySmeltRoot = new GameObject("Проверка старой плавки");
        try { legacySmeltRoot.AddComponent<PlayerInventory>().CheckLegacySmeltSave(); }
        finally { Object.DestroyImmediate(legacySmeltRoot); }
        var researchRoot = new GameObject("Проверка сохранения исследования");
        try { researchRoot.AddComponent<PlayerInventory>().CheckResearchSave(); }
        finally { Object.DestroyImmediate(researchRoot); }
        var dropRoot = new GameObject("Проверка сохранения выброса");
        try { dropRoot.AddComponent<PlayerInventory>().CheckDropInventoryCommit(); }
        finally { Object.DestroyImmediate(dropRoot); }
        var sortRoot = new GameObject("Проверка сортировки инвентаря");
        try { sortRoot.AddComponent<PlayerInventory>().CheckInventorySort(); }
        finally { Object.DestroyImmediate(sortRoot); }
        var storageRoot = new GameObject("Проверка быстрого переноса хранилища");
        try { storageRoot.AddComponent<PlayerInventory>().CheckStorageSave(); }
        finally { Object.DestroyImmediate(storageRoot); }
        var buildingRoot = new GameObject("Проверка расхода строительства");
        try { buildingRoot.AddComponent<PlayerInventory>().CheckBuildingInventorySave(); }
        finally { Object.DestroyImmediate(buildingRoot); }
        var claimRoot = new GameObject("Проверка сохранения сердца дома");
        try { claimRoot.AddComponent<PlayerInventory>().CheckClaimDamageSave(); }
        finally { Object.DestroyImmediate(claimRoot); }
        var unsupportedClaimRoot = new GameObject("Проверка удаления неподдерживаемого сердца");
        try { unsupportedClaimRoot.AddComponent<PlayerInventory>().CheckUnsupportedClaimSave(); }
        finally { Object.DestroyImmediate(unsupportedClaimRoot); }
        PlayerInventory.CheckPickupRecovery();
        PlayerInventory.CheckLocalHostRecovery();
        DropPersistence.CheckLocalHostCounts();
        DropPersistence.CheckHostWorldRecovery();
        DropPersistence.CheckDropReplay();
        DropPersistence.CheckCreationRecovery();
        DropPersistence.CheckHostDrops();
        DropPersistence.CheckHostJournal();
        DropPersistence.CheckGrantRecovery();
        DropPersistence.CheckReturnRecovery();
        DropPersistence.CheckPendingDrops();
        DroppedItem.CheckPoolLifecycle();
        const ResourceKind kind = ResourceKind.Wood;
        var item = DroppedItem.Spawn(Vector3.zero, kind, 10, -1);
        try
        {
            string id = item.WorldId;
            var host = new PickupTransaction();
            var client = new PickupTransaction();
            Check(!host.Begin(0, id, kind, 4) && !host.Begin(1, id, kind, 1001), "Границы запроса");
            Check(host.Begin(1, id, kind, 4) && client.Begin(1, id, kind, 4), "Первый запрос");
            Check(!client.Begin(2, id, kind, 4), "Запрос во время ожидания");
            host.Resolve(item);
            Check(!host.Begin(1, id, kind, 4) && host.Matches(1, id, kind, 4), "Повтор запроса");
            Check(!host.Matches(1, id, kind, 5), "Подмена вместимости");
            host.Resolve(item);
            Check(item.Count == 6 && host.Count == 4, "Однократное списание");
            Check(!client.Complete(1, id, kind, 5, -1), "Превышение вместимости");
            Check(!client.Complete(1, id, ResourceKind.Stone, 4, -1), "Подмена предмета");
            Check(client.Complete(1, id, kind, 4, -1) && !client.Complete(1, id, kind, 4, -1), "Повтор выдачи");
            Check(!host.TryReturn(1, 5) && host.TryReturn(1, 2) && !host.TryReturn(1, 2), "Возврат остатка");
            var reloaded = JsonUtility.FromJson<PickupTransaction>(JsonUtility.ToJson(host));
            Check(reloaded.Settled && reloaded.Overflow == 2 && !reloaded.TryReturn(1, 2) &&
                reloaded.ExpiresAt == item.ExpiresAt, "Повтор возврата после перезапуска хоста");
            Check(host.Begin(2, id, kind, 2) && client.Begin(2, id, kind, 2), "Повторный подбор той же стопки");
            Check(!client.Complete(1, id, kind, 2, -1), "Запоздалая выдача");
            host.Resolve(null);
            Check(host.Count == 0 && client.Complete(2, id, kind, 0, 0) && !client.Pending, "Отказ хоста");
            Check(!host.Begin(1, id, kind, 4) && !host.TryReturn(1, 1), "Устаревший запрос");
            Debug.Log("Проверки подбора в LAN пройдены");
        }
        finally
        {
            Object.DestroyImmediate(item.gameObject);
        }
    }

    private static void CheckStationLodVisuals()
    {
        foreach (var kind in new[] { ResourceKind.ResearchTable, ResourceKind.WeaponForge })
        {
            var root = new GameObject("Проверка LOD станций");
            try
            {
                var inventory = root.AddComponent<PlayerInventory>();
                // The runtime component resolves LOD models from its serialized
                // references (wired by WorldSetupEditor when a scene is generated).
                // In this standalone check the Editor wires them the same way, so
                // no AssetDatabase lookup has to live in runtime code.
                string prefix = kind == ResourceKind.ResearchTable ? "research_table" : "weapon_forge";
                var serialized = new SerializedObject(inventory);
                var lodModels = serialized.FindProperty(
                    kind == ResourceKind.ResearchTable ? "researchTableLodModels" : "weaponForgeLodModels");
                lodModels.arraySize = PlayerInventory.StationLodThresholds.Length;
                for (int i = 0; i < lodModels.arraySize; i++)
                    lodModels.GetArrayElementAtIndex(i).objectReferenceValue =
                        AssetDatabase.LoadAssetAtPath<GameObject>(
                            $"Assets/_Game/Models/Stations/{prefix}_lod{i}.glb");
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var visual = inventory.CreateStationVisual(kind);
                if (!visual) throw new System.InvalidOperationException("Не создан визуал станции с LOD: " + kind);
                try
                {
                    var group = visual.GetComponent<LODGroup>();
                    var lods = group ? group.GetLODs() : null;
                    if (lods == null || lods.Length != PlayerInventory.StationLodThresholds.Length)
                        throw new System.InvalidOperationException("Станция не использует все уровни LOD: " + kind);
                    for (int i = 0; i < lods.Length; i++)
                        if (lods[i].renderers == null || lods[i].renderers.Length == 0 ||
                            Mathf.Abs(lods[i].screenRelativeTransitionHeight - PlayerInventory.StationLodThresholds[i]) > .0001f)
                            throw new System.InvalidOperationException("Некорректный переход LOD станции: " + kind);
                }
                finally { Object.DestroyImmediate(visual); }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }

    private static void CheckRaidDistanceCalculation()
    {
        var root = new GameObject("Проверка дистанции взрывного урона");
        var first = root.AddComponent<BoxCollider>();
        first.center = Vector3.zero;
        first.size = Vector3.one;
        var child = new GameObject("Отключённый коллайдер");
        child.transform.SetParent(root.transform, false);
        var disabled = child.AddComponent<BoxCollider>();
        disabled.enabled = false;
        try
        {
            var colliders = root.GetComponentsInChildren<Collider>();
            var cachedColliders = HouseBuilder.PieceCollidersForCheck(root.transform);
            Check(cachedColliders.Length == colliders.Length && cachedColliders[0] == first && cachedColliders[1] == disabled,
                "Кэш коллайдеров постройки должен содержать и активные, и выключенные дочерние коллайдеры");
            float distance = HouseBuilder.ClosestColliderDistanceForCheck(colliders, new Vector3(2f, 0f, 0f));
            Check(Mathf.Abs(distance - 1.5f) < .001f,
                "Взрывная дистанция должна учитывать ближайшую точку включенного коллайдера");
            Check(float.IsPositiveInfinity(HouseBuilder.ClosestColliderDistanceForCheck(new Collider[0], Vector3.zero)),
                "При отсутствии включенных коллайдеров дистанция должна остаться бесконечной");
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void CheckPlayerComponentSetup()
    {
        var root = new GameObject("Проверка компонентов игрока");
        try
        {
            root.AddComponent<PlayerInventory>();
            root.AddComponent<HouseBuilder>();
            root.AddComponent<ResourceGatherer>();
            Check(root.GetComponents<HouseBuilder>().Length == 1,
                "ResourceGatherer не должен дублировать существующий HouseBuilder");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
