using IslandSurvival.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory : MonoBehaviour
    {
        [System.Serializable]
        internal sealed class DeathDropRecord
        {
            public string id;
            public Vector3 position;
            public ResourceKind kind;
            public int count;
            public int durability;
            public long expiresAt;
        }

        private readonly List<DeathDropRecord> deathJournal = new List<DeathDropRecord>();
        internal DeathDropRecord[] CopyPendingDeathDrops() => deathJournal.ToArray();

        internal bool CompleteDeathDrops(ICollection<string> ids)
        {
            if (ids == null || ids.Count == 0) return true;
            var removed = deathJournal.FindAll(entry => entry != null && ids.Contains(entry.id));
            if (removed.Count == 0) return true;
            deathJournal.RemoveAll(entry => entry != null && ids.Contains(entry.id));
            if (SaveNow()) return true;
            deathJournal.AddRange(removed);
            return false;
        }

        internal DroppedItem SpawnDeathDrop(DeathDropRecord record)
        {
            if (record == null) return null;
            var item = DroppedItem.Spawn(record.position, record.kind, record.count,
                record.durability, record.expiresAt, record.id);
            if (SandboxNetwork.RequestedMode == 2)
            {
                var persistence = GetComponent<DropPersistence>();
                if (persistence) persistence.TrackCreation(item);
            }
            return item;
        }

        private void SpawnInventoryDrop(Vector3 position, ResourceKind kind, int count, int durability)
        {
#if UNITY_EDITOR
            if(deathDropOverride!=null){deathDropOverride(position,kind,count,durability);return;}
#endif
            var item = DroppedItem.Spawn(position, kind, count, durability);
            if (SandboxNetwork.RequestedMode == 2)
                GetComponent<DropPersistence>().TrackCreation(item);
        }

        private const int Capacity = 30, HotbarSize = 6;
        // R77: items dropped on death stay recoverable for a bounded window.
        internal const long DeathDropExpirySeconds = 1800;
        private readonly ResourceKind[] kinds = new ResourceKind[Capacity];
        private readonly int[] counts = new int[Capacity];
        private readonly int[] durability = new int[Capacity];
        private int selected;
#if UNITY_EDITOR
        internal System.Func<bool> consumableSaveOverride;
        internal System.Func<bool> dropSaveOverride;
        internal System.Func<bool> craftSaveOverride;
        internal System.Func<bool> equipSaveOverride;
        internal System.Func<bool> buildingSaveOverride;
        internal System.Func<bool> researchSaveOverride;
        internal System.Func<bool> mapSaveOverride;
        private System.Func<StationRecord[], bool> claimSaveOverride;
        internal System.Func<bool> upkeepSaveOverride;
        private bool SaveUpkeepState() => upkeepSaveOverride != null ? upkeepSaveOverride() : SaveNow();
        internal void CheckClaimUpkeepSave()
        {
            var oldStocks = new Dictionary<GameObject, ClaimStock>(claimStocks);
            var oldContainers = new Dictionary<GameObject, StorageData>(claimContainers);
            var oldCounts = new Dictionary<GameObject, int[]>();
            foreach (var pair in claimContainers) oldCounts[pair.Key] = (int[])pair.Value.counts.Clone();
            bool ready = saveReady; int mode = SandboxNetwork.RequestedMode;
            var core = new GameObject("Проверка содержания сердца");
            try
            {
                SandboxNetwork.RequestedMode = 0; saveReady = true;
                RegisterClaim(core, "test-owner");
                var stock = claimContainers[core]; stock.kinds[0] = ResourceKind.Wood; stock.counts[0] = 100;
                var fraction = claimStocks[core]; fraction.wood = .5f;
                int writes = 0;
                upkeepSaveOverride = () => ++writes > 1;
                var clone = (ResourceKind[])stock.kinds.Clone();
                var counts = (int[])stock.counts.Clone();
                ConsumeUpkeep(stock, ResourceKind.Wood, 86400f, ref fraction.wood);
                if (SaveUpkeepState() || stock.counts[0] != 100 || fraction.wood != .5f)
                    throw new System.InvalidOperationException("Отказ записи содержания изменил запас/долю");
                stock.kinds = clone; stock.counts = counts; fraction.wood = .5f;
                if (!SaveUpkeepState() || stock.counts[0] != 99 || fraction.wood != .5f)
                    throw new System.InvalidOperationException("Повтор содержания не записал расход");
            }
            finally
            {
                upkeepSaveOverride = null;
                foreach (var root in claimCores) if (root && root != core && !oldStocks.ContainsKey(root)) DestroyImmediate(root);
                claimCores.Remove(core); claimHealth.Remove(core); claimAccess.Remove(core); locks.Remove(core);
                claimStocks.Clear(); foreach (var pair in oldStocks) claimStocks.Add(pair.Key, pair.Value);
                claimContainers.Clear(); foreach (var pair in oldContainers) claimContainers.Add(pair.Key, pair.Value);
                foreach (var pair in oldCounts) if (pair.Key && claimContainers.TryGetValue(pair.Key, out var storage))
                    System.Array.Copy(pair.Value, storage.counts, pair.Value.Length);
                saveReady = ready; SandboxNetwork.RequestedMode = mode; DestroyImmediate(core);
            }
        }
        // R36: deterministic contract of base and team owner rights. The runtime
        // and the check share ClaimRightFor/IsClaimOwner/LockOpensFor, so this
        // verifies the exact tiering without a scene, transport or saves: the owner
        // builds, opens and manages the lock; a team member uses the base but never
        // counts as its owner; a stranger neither opens a locked lock nor accesses
        // the claim. Actual multi-device enforcement still needs Play Mode.
        internal void CheckOwnerRights()
        {
            const string owner = "owner-1";
            const string member = "member-2";
            const string stranger = "stranger-3";

            // Pure rights matrix: owner > team member > stranger. Empty or missing
            // identities grant nothing, and duplicate/empty authorized entries never
            // promote a player.
            if (ClaimRightFor(null, null, owner) != ClaimRight.None ||
                ClaimRightFor(owner, null, null) != ClaimRight.None ||
                ClaimRightFor("", new[] { member }, member) != ClaimRight.None ||
                ClaimRightFor(owner, null, member) != ClaimRight.None ||
                ClaimRightFor(owner, new[] { member }, stranger) != ClaimRight.None)
                throw new System.InvalidOperationException("Чужой игрок получил право на базу");
            if (ClaimRightFor(owner, null, owner) != ClaimRight.Owner ||
                ClaimRightFor(owner, new[] { owner }, owner) != ClaimRight.Owner ||
                ClaimRightFor(owner, new[] { member, member }, member) != ClaimRight.Member ||
                ClaimRightFor(owner, new[] { "" }, "") != ClaimRight.None)
                throw new System.InvalidOperationException("Неверное различие владельца и участника команды");
            if (!IsClaimOwner(owner, owner) || IsClaimOwner(owner, member) || IsClaimOwner(owner, stranger) ||
                IsClaimOwner(owner, "") || IsClaimOwner(null, owner))
                throw new System.InvalidOperationException("Владелец базы определён неверно");

            // Lock management belongs to the lock's owner: a locked lock opens only
            // for its owner, while an unlocked or missing lock opens for everyone.
            var mine = new LockData { owner = owner, tier = 1, locked = true };
            if (!LockOpensFor(mine, owner) || LockOpensFor(mine, member) || LockOpensFor(mine, stranger) ||
                LockOpensFor(mine, null) || LockOpensFor(mine, ""))
                throw new System.InvalidOperationException("Запертый замок открывается не владельцем");
            var open = new LockData { owner = owner, tier = 1, locked = false };
            if (!LockOpensFor(open, owner) || !LockOpensFor(open, member) || !LockOpensFor(open, stranger) ||
                !LockOpensFor(null, stranger))
                throw new System.InvalidOperationException("Открытый или отсутствующий замок ограничивает доступ");

            // The live access check and the "my home" map markers use the same
            // source: a team member may use a claim but never counts as its owner.
            var created = new List<GameObject>();
            int mode = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                var owned = new GameObject("Сердце проверки владельца"); created.Add(owned);
                var team = new GameObject("Сердце проверки команды"); created.Add(team);
                var foreign = new GameObject("Сердце проверки чужого дома"); created.Add(foreign);
                RegisterClaim(owned, owner);
                RegisterClaim(team, "other-owner");
                claimAccess[team] = new ClaimAccess { owner = "other-owner", authorized = new[] { member } };
                RegisterClaim(foreign, "other-owner");
                if (!CanAccessClaim(owned, owner) || CanAccessClaim(owned, member) || CanAccessClaim(owned, stranger) ||
                    !CanAccessClaim(team, member) || !CanAccessClaim(team, "other-owner") ||
                    CanAccessClaim(team, stranger) || CanAccessClaim(team, owner))
                    throw new System.InvalidOperationException("Проверка доступа к сердцу не совпала с правами");

                var home = new GameObject("Дом владельца проверки"); created.Add(home);
                RegisterClaim(home, databasePlayer);
                var homes = new Vector3[4];
                int ownedHomes = CopyOwnedHomePositions(homes);
                if (ownedHomes != 1 || (homes[0] - home.transform.position).sqrMagnitude > .0001f)
                    throw new System.InvalidOperationException("Карта не отличает дом владельца от чужих и командных баз");
            }
            finally
            {
                foreach (var root in created)
                {
                    claimCores.Remove(root);
                    claimHealth.Remove(root);
                    claimAccess.Remove(root);
                    claimStocks.Remove(root);
                    claimContainers.Remove(root);
                    ForgetLock(root);
                    if (root) DestroyImmediate(root);
                }
                SandboxNetwork.RequestedMode = mode;
            }
        }
        private bool SaveClaimState(GameObject removed = null)
        {
            var snapshot = removed ? CaptureStationsWithout(removed) : CaptureStations();
            if (claimSaveOverride != null) return claimSaveOverride(snapshot);
            return removed ? SaveNow(null, snapshot) : SaveNow();
        }
        internal void CheckClaimDamageSave()
        {
            var oldCores = new List<GameObject>(claimCores);
            var oldHealth = new Dictionary<GameObject, int>(claimHealth);
            var oldAccess = new Dictionary<GameObject, ClaimAccess>(claimAccess);
            var oldStocks = new Dictionary<GameObject, ClaimStock>(claimStocks);
            var oldContainers = new Dictionary<GameObject, StorageData>(claimContainers);
            var oldLocks = new Dictionary<GameObject, LockData>(locks);
            bool ready = saveReady;
            int mode = SandboxNetwork.RequestedMode;
            var core = new GameObject("Проверка сердца дома");
            var box = core.AddComponent<BoxCollider>();
            box.center = Vector3.up * .15f; box.size = ClaimSize;
            GameObject cameraObject = null;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                cameraObject = new GameObject("Камера проверки");
                cameraObject.transform.SetParent(transform, false);
                cameraObject.transform.position = core.transform.position + Vector3.up * .15f + Vector3.back;
                cameraObject.transform.rotation = Quaternion.identity;
                cameraObject.AddComponent<Camera>();
                RegisterClaim(core, "test-owner"); claimHealth[core] = 12;
                if (!HasClaimNear(core.transform.position + Vector3.right * 29.99f, 30))
                    throw new System.InvalidOperationException("Сердце дома не защищает радиус возрождения ресурсов");
                var storage = claimContainers[core];
                storage.kinds[0] = ResourceKind.Wood; storage.counts[0] = 3;
                claimSaveOverride = snapshot => false;
                if (TryDamageClaim(ResourceKind.StoneAxe) || claimHealth[core] != 12 || storage.counts[0] != 3 || !claimCores.Contains(core))
                    throw new System.InvalidOperationException("Отказ записи разрушения сердца изменил мир или содержимое");
                claimSaveOverride = snapshot => CheckStationRemovalSnapshot(snapshot, core);
                if (!TryDamageClaim(ResourceKind.StoneAxe) || claimCores.Contains(core) || core.activeSelf || storage.counts[0] != 0)
                    throw new System.InvalidOperationException("Повтор разрушения сердца не зафиксировал демонтаж");
                if (CaptureStationsWithout(core).Length != 0)
                    throw new System.InvalidOperationException("Снимок после демонтажа содержит сердце");

                var damaged = new GameObject("Проверка износа сердца");
                var damagedCollider = damaged.AddComponent<BoxCollider>();
                damagedCollider.center = Vector3.up * .15f; damagedCollider.size = ClaimSize;
                damaged.transform.position = Vector3.right * 2;
                cameraObject.transform.position = damaged.transform.position + Vector3.up * .15f + Vector3.back;
                RegisterClaim(damaged, "test-owner"); claimHealth[damaged] = 250;
                claimSaveOverride = snapshot => false;
                if (TryDamageClaim(ResourceKind.StoneAxe) || claimHealth[damaged] != 250)
                    throw new System.InvalidOperationException("Отказ записи износа сердца изменил здоровье");
                claimSaveOverride = snapshot => snapshot.Length == 1 && snapshot[0].claimHp == 238;
                if (!TryDamageClaim(ResourceKind.StoneAxe) || claimHealth[damaged] != 238)
                    throw new System.InvalidOperationException("Повтор износа сердца не сохранился");
            }
            finally
            {
                claimSaveOverride = null;
                foreach (var root in claimCores) if (root && !oldCores.Contains(root)) DestroyImmediate(root);
                if (core && !oldCores.Contains(core)) DestroyImmediate(core);
                if (cameraObject) DestroyImmediate(cameraObject);
                claimCores.Clear(); claimCores.AddRange(oldCores);
                claimHealth.Clear(); foreach (var pair in oldHealth) claimHealth.Add(pair.Key, pair.Value);
                claimAccess.Clear(); foreach (var pair in oldAccess) claimAccess.Add(pair.Key, pair.Value);
                claimStocks.Clear(); foreach (var pair in oldStocks) claimStocks.Add(pair.Key, pair.Value);
                claimContainers.Clear(); foreach (var pair in oldContainers) claimContainers.Add(pair.Key, pair.Value);
                locks.Clear(); foreach (var pair in oldLocks) locks.Add(pair.Key, pair.Value);
                saveReady = ready; SandboxNetwork.RequestedMode = mode;
            }
        }
        internal void CheckUnsupportedClaimSave()
        {
            var oldCores = new List<GameObject>(claimCores);
            var oldHealth = new Dictionary<GameObject, int>(claimHealth);
            var oldAccess = new Dictionary<GameObject, ClaimAccess>(claimAccess);
            var oldStocks = new Dictionary<GameObject, ClaimStock>(claimStocks);
            var oldContainers = new Dictionary<GameObject, StorageData>(claimContainers);
            var oldLocks = new Dictionary<GameObject, LockData>(locks);
            bool ready = saveReady; int mode = SandboxNetwork.RequestedMode;
            var core = new GameObject("Проверка неподдерживаемого сердца");
            var builder = gameObject.AddComponent<HouseBuilder>();
            try
            {
                SandboxNetwork.RequestedMode = 0; saveReady = true;
                RegisterClaim(core, "test-owner");
                var storage = claimContainers[core]; storage.kinds[0] = ResourceKind.Wood; storage.counts[0] = 3;
                int writes = 0;
                claimSaveOverride = snapshot =>
                {
                    writes++;
                    return snapshot.Length == 0 && CheckStationRemovalSnapshot(snapshot, core) && writes > 1;
                };
                RemoveUnsupportedClaims();
                if (writes != 1 || !claimCores.Contains(core) || !core.activeSelf || storage.counts[0] != 3 ||
                    Object.FindObjectsByType<DroppedItem>(FindObjectsSortMode.None).Length != 0)
                    throw new System.InvalidOperationException("Отказ записи удалил неподдерживаемое сердце или его содержимое");
                RemoveUnsupportedClaims();
                if (writes != 2 || claimCores.Contains(core) || core.activeSelf || storage.counts[0] != 0)
                    throw new System.InvalidOperationException("Повтор записи не удалил неподдерживаемое сердце после фиксации снимка");
            }
            finally
            {
                claimSaveOverride = null;
                foreach (var root in claimCores) if (root && !oldCores.Contains(root)) DestroyImmediate(root);
                if (core) DestroyImmediate(core);
                claimCores.Clear(); claimCores.AddRange(oldCores);
                claimHealth.Clear(); foreach (var pair in oldHealth) claimHealth.Add(pair.Key, pair.Value);
                claimAccess.Clear(); foreach (var pair in oldAccess) claimAccess.Add(pair.Key, pair.Value);
                claimStocks.Clear(); foreach (var pair in oldStocks) claimStocks.Add(pair.Key, pair.Value);
                claimContainers.Clear(); foreach (var pair in oldContainers) claimContainers.Add(pair.Key, pair.Value);
                locks.Clear(); foreach (var pair in oldLocks) locks.Add(pair.Key, pair.Value);
                if (builder) DestroyImmediate(builder);
                saveReady = ready; SandboxNetwork.RequestedMode = mode;
            }
        }
        private bool PersistBuildingInventory()
        {
            if (buildingSaveOverride != null) return buildingSaveOverride();
            return SaveNow();
        }
        internal void CheckBuildingInventorySave()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            bool oldReady = saveReady;
            int previousMode = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                System.Array.Clear(kinds, 0, kinds.Length);
                System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length);
                kinds[0] = ResourceKind.Wood; counts[0] = 20;
                buildingSaveOverride = () => false;
                if (SpendWood(2) || counts[0] != 20)
                    throw new System.InvalidOperationException("Отказ записи расхода дерева изменил инвентарь");
                buildingSaveOverride = () => true;
                if (!SpendWood(2) || counts[0] != 18)
                    throw new System.InvalidOperationException("Повтор расхода дерева не сохранился");

                kinds[1] = ResourceKind.Stone; counts[1] = 8;
                kinds[2] = ResourceKind.Metal; counts[2] = 8;
                buildingSaveOverride = () => false;
                if (SpendConcreteMaterials(2, 2) || counts[1] != 8 || counts[2] != 8)
                    throw new System.InvalidOperationException("Отказ записи бетонных материалов не откатил оба ресурса");
                buildingSaveOverride = () => true;
                if (!SpendConcreteMaterials(2, 2) || counts[1] != 6 || counts[2] != 6)
                    throw new System.InvalidOperationException("Повтор расхода бетонных материалов не сохранился");
                buildingSaveOverride = () => false;
                if (SpendBuildingMaterial(ResourceKind.Stone, 1) || counts[1] != 6)
                    throw new System.InvalidOperationException("Отказ записи строительного материала не откатился");
                buildingSaveOverride = () => true;
                if (!SpendBuildingMaterial(ResourceKind.Stone, 1) || counts[1] != 5)
                    throw new System.InvalidOperationException("Повтор строительного расхода не сохранился");
            }
            finally
            {
                buildingSaveOverride = null;
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                saveReady = oldReady;
                SandboxNetwork.RequestedMode = previousMode;
            }
        }
        internal void CheckCraftAndWearSave()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldJobs = jobs.ToArray();
            var oldLearned = new List<ResourceKind>(learnedRecipes);
            var oldResearchStations = new List<GameObject>(researchStations);
            var oldForgeStations = new List<GameObject>(forgeStations);
            int oldSelected = selected;
            float oldRemaining = craftRemaining;
            bool oldBlocked = outputBlocked;
            bool oldReady = saveReady;
            int previousMode = SandboxNetwork.RequestedMode;
            var researchStation = new GameObject("Проверка исследовательского стола");
            var forgeStation = new GameObject("Проверка кузницы");
            var spear = RecipeCatalog.Get(ResourceKind.WoodenSpear);
            try
            {
                System.Array.Clear(kinds, 0, kinds.Length); System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length); jobs.Clear(); selected = 0;
                saveReady = true;
                researchStations.Clear(); forgeStations.Clear();
                researchStation.transform.position = transform.position + Vector3.right * 4f;
                forgeStation.transform.position = transform.position + Vector3.right * 4f;
                researchStations.Add(researchStation);
                forgeStations.Add(forgeStation);
                researchStation.transform.position = transform.position;
                learnedRecipes.Add(ResourceKind.WoodenSpear);
                kinds[0] = ResourceKind.Wood; counts[0] = spear.Wood;
                kinds[1] = ResourceKind.Stone; counts[1] = spear.Stone;
                forgeSaveChecks();
                System.Array.Clear(kinds, 0, kinds.Length); System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length); jobs.Clear(); learnedRecipes.Clear();
                learnedRecipes.Add(ResourceKind.StoneAxe);
                kinds[0] = ResourceKind.Wood; counts[0] = 20;
                var axe = RecipeCatalog.Get(ResourceKind.StoneAxe);
                craftSaveOverride = () => false;
                if (Craft(ResourceKind.StoneAxe) || counts[0] != 20 || jobs.Count != 0)
                    throw new System.InvalidOperationException("Отказ записи постановки крафта не откатил материалы");
                int writes = 0; craftSaveOverride = () => { writes++; return true; };
                if (!Craft(ResourceKind.StoneAxe) || writes != 1 || jobs.Count != 1 || counts[0] != 20 - axe.Wood)
                    throw new System.InvalidOperationException("Постановка крафта не сохраняет списание");
                // Periodic checkpoint keeps elapsed work when the app is suspended
                // before the recipe completes, and retries after a storage failure.
                float checkpointRemaining = craftRemaining;
                writes = 0; craftSaveOverride = () => { writes++; return false; };
                TickCraftProgressSave();
                if (writes != 1 || craftRemaining != checkpointRemaining || jobs.Count != 1)
                    throw new System.InvalidOperationException("Отказ контрольной записи прогресса изменил задание");
                craftSaveOverride = () => { writes++; return true; };
                TickCraftProgressSave();
                if (writes != 2 || craftRemaining != checkpointRemaining || jobs.Count != 1)
                    throw new System.InvalidOperationException("Повтор контрольной записи изменил очередь или таймер");
                craftSaveOverride = () => false;
                float remaining = craftRemaining;
                TickCraftWithElapsed(axe.Seconds);
                if (jobs.Count != 1 || counts[0] != 20 - axe.Wood || craftRemaining != remaining)
                    throw new System.InvalidOperationException("Отказ выдачи результата потерял очередь или материалы");
                craftSaveOverride = () => true;
                TickCraftWithElapsed(axe.Seconds);
                if (jobs.Count != 0 || !System.Array.Exists(counts, n => n > 0))
                    throw new System.InvalidOperationException("Повтор крафта не выдал результат");

                jobs.Enqueue(axe); craftRemaining = axe.Seconds;
                int woodBeforeCancel = counts[0]; craftSaveOverride = () => false;
                if (CancelCraft() || jobs.Count != 1 || counts[0] != woodBeforeCancel)
                    throw new System.InvalidOperationException("Отказ отмены изменил очередь или материалы");
                craftSaveOverride = () => true;
                if (!CancelCraft() || jobs.Count != 0 || counts[0] != woodBeforeCancel + axe.Wood)
                    throw new System.InvalidOperationException("Повтор отмены не вернул материалы");

                jobs.Enqueue(axe); jobs.Enqueue(axe); craftRemaining = axe.Seconds * .5f;
                float activeRemaining = craftRemaining;
                int queuedWood = counts[0];
                craftSaveOverride = () => false;
                if (CancelCraftAt(2) || jobs.Count != 3 || counts[0] != queuedWood || craftRemaining != activeRemaining)
                    throw new System.InvalidOperationException("Отказ отмены выбранного задания изменил очередь");
                craftSaveOverride = () => true;
                if (!CancelCraftAt(2) || jobs.Count != 2 || counts[0] != queuedWood + axe.Wood || craftRemaining != activeRemaining)
                    throw new System.InvalidOperationException("Отмена последнего задания повлияла на активный крафт");
                jobs.Enqueue(axe); queuedWood = counts[0];
                if (!CancelCraftAt(1) || jobs.Count != 2 || counts[0] != queuedWood + axe.Wood || craftRemaining != activeRemaining)
                    throw new System.InvalidOperationException("Отмена среднего задания нарушила порядок очереди");

                counts[1] = 1; kinds[1] = ResourceKind.StoneAxe; durability[1] = 1; selected = 1;
                craftSaveOverride = () => false;
                WearTool();
                if (counts[1] != 0 || durability[1] != 0)
                    throw new System.InvalidOperationException("Отказ записи вернул изношенный инструмент");
                craftSaveOverride = () => true; counts[1] = 1; kinds[1] = ResourceKind.StoneAxe; durability[1] = 2; WearTool();
                if (counts[1] != 0 || durability[1] != 0)
                    throw new System.InvalidOperationException("Износ не сломал и не сохранил инструмент");

                SandboxNetwork.RequestedMode = 2;
                System.Array.Clear(kinds, 0, kinds.Length); System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length);
                craftSaveOverride = () => false;
                if (Craft(ResourceKind.StoneAxe) || System.Array.Exists(counts, n => n > 0) ||
                    System.Array.Exists(kinds, k => k != ResourceKind.Wood))
                    throw new System.InvalidOperationException("Отказ сохранения LAN-крафта оставил предмет в инвентаре");
                writes = 0; craftSaveOverride = () => { writes++; return true; };
                if (!Craft(ResourceKind.StoneAxe) || writes != 1 || Count(ResourceKind.StoneAxe) != 1)
                    throw new System.InvalidOperationException("Повтор LAN-крафта не сохранил один предмет");
            }
            finally
            {
                craftSaveOverride = null;
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                jobs.Clear(); foreach (var job in oldJobs) jobs.Enqueue(job);
                learnedRecipes.Clear(); foreach (var kind in oldLearned) learnedRecipes.Add(kind);
                researchStations.Clear(); researchStations.AddRange(oldResearchStations);
                forgeStations.Clear(); forgeStations.AddRange(oldForgeStations);
                DestroyImmediate(researchStation); DestroyImmediate(forgeStation);
                selected = oldSelected; craftRemaining = oldRemaining; outputBlocked = oldBlocked; saveReady = oldReady;
                SandboxNetwork.RequestedMode = previousMode;
            }

            void forgeSaveChecks()
            {
                // The forge and the research table are independent gates: being near the
                // research table must not grant forge recipes, and a distant forge must
                // not allow a queued weapon craft.
                forgeStation.transform.position = transform.position + Vector3.right * 4f;
                if (CanUseForge || Craft(ResourceKind.WoodenSpear) || counts[0] != spear.Wood ||
                    counts[1] != spear.Stone || jobs.Count != 0)
                    throw new System.InvalidOperationException("Крафт оружия разрешён вне радиуса кузницы");
                forgeStation.transform.position = transform.position;
                craftSaveOverride = () => false;
                if (Craft(ResourceKind.WoodenSpear) || counts[0] != spear.Wood ||
                    counts[1] != spear.Stone || jobs.Count != 0)
                    throw new System.InvalidOperationException("Отказ записи кузницы изменил ресурсы или очередь");
                craftSaveOverride = () => true;
                if (!Craft(ResourceKind.WoodenSpear) || jobs.Count != 1 ||
                    counts[0] != 0 || counts[1] != 0)
                    throw new System.InvalidOperationException("Кузница не разрешила сохранённую постановку оружия");
                jobs.Clear();
            }
        }
        // R29 (crafting, queues, material consumption and storage). The wood and
        // stone craft path, queue ordering, cancel, wear and forge gate are
        // covered by CheckCraftAndWearSave; storage transfers by CheckStorageSave.
        // This fills the uncovered edges of the same contract: the metal-spending
        // path, the fixed 5-job queue limit and the output-blocked guard that
        // keeps a full inventory from losing the finished item.
        internal void CheckCraftQueueStorage()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldJobs = jobs.ToArray();
            int oldSelected = selected;
            float oldRemaining = craftRemaining;
            bool oldBlocked = outputBlocked;
            bool oldReady = saveReady;
            int previousMode = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                System.Array.Clear(kinds, 0, kinds.Length);
                System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length);
                jobs.Clear(); selected = 0; craftRemaining = 0f; outputBlocked = false;

                // Metal-consuming recipes pay metal and roll back on a failed save.
                var lockpick = RecipeCatalog.Get(ResourceKind.Lockpick);
                if (lockpick == null || lockpick.Metal <= 0)
                    throw new System.InvalidOperationException("Отмычка должна требовать металл");
                kinds[0] = ResourceKind.Metal; counts[0] = lockpick.Metal;
                craftSaveOverride = () => false;
                if (Craft(ResourceKind.Lockpick) || counts[0] != lockpick.Metal || jobs.Count != 0)
                    throw new System.InvalidOperationException("Отказ записи металлического крафта не откатил металл");
                craftSaveOverride = () => true;
                if (!Craft(ResourceKind.Lockpick) || jobs.Count != 1 || Count(ResourceKind.Metal) != 0)
                    throw new System.InvalidOperationException("Металлический крафт не списал металл");
                jobs.Clear(); craftRemaining = 0f; outputBlocked = false;

                // The queue caps at QueueLimit; a sixth job is rejected without
                // consuming materials.
                System.Array.Clear(kinds, 0, kinds.Length);
                System.Array.Clear(counts, 0, counts.Length);
                var axe = RecipeCatalog.Get(ResourceKind.StoneAxe);
                kinds[0] = ResourceKind.Wood; counts[0] = axe.Wood * (QueueLimit + 1);
                for (int i = 0; i < QueueLimit; i++)
                    if (!Craft(ResourceKind.StoneAxe) || jobs.Count != i + 1)
                        throw new System.InvalidOperationException("Не удалось поставить задание в очередь");
                int woodBeforeSixth = counts[0];
                if (Craft(ResourceKind.StoneAxe) || jobs.Count != QueueLimit || counts[0] != woodBeforeSixth)
                    throw new System.InvalidOperationException("Шестое задание превысило лимит очереди или списало материалы");
                jobs.Clear(); craftRemaining = 0f; outputBlocked = false;

                // A full inventory blocks the finished output instead of losing it.
                System.Array.Clear(kinds, 0, kinds.Length);
                System.Array.Clear(counts, 0, counts.Length);
                for (int i = 0; i < Capacity; i++) { kinds[i] = ResourceKind.Wood; counts[i] = Limit(ResourceKind.Wood); }
                jobs.Enqueue(axe); craftRemaining = 0f;
                craftSaveOverride = () => true;
                TickCraftWithElapsed(axe.Seconds);
                if (jobs.Count != 1 || !outputBlocked || Count(ResourceKind.StoneAxe) != 0)
                    throw new System.InvalidOperationException("Переполненный инвентарь не заблокировал выдачу результата");
            }
            finally
            {
                craftSaveOverride = null;
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                jobs.Clear(); foreach (var job in oldJobs) jobs.Enqueue(job);
                selected = oldSelected; craftRemaining = oldRemaining; outputBlocked = oldBlocked; saveReady = oldReady;
                SandboxNetwork.RequestedMode = previousMode;
            }
        }
#else
        internal System.Func<bool> mapSaveOverride;
        private System.Func<StationRecord[], bool> claimSaveOverride;
        internal System.Func<bool> upkeepSaveOverride;
        internal System.Func<bool> buildingSaveOverride;
        private bool SaveUpkeepState() => upkeepSaveOverride != null ? upkeepSaveOverride() : SaveNow();
        private bool SaveClaimState(GameObject removed = null)
        {
            var snapshot = removed ? CaptureStationsWithout(removed) : CaptureStations();
            if (claimSaveOverride != null) return claimSaveOverride(snapshot);
            return removed ? SaveNow(null, snapshot) : SaveNow();
        }
        private bool PersistBuildingInventory() => buildingSaveOverride != null ? buildingSaveOverride() : SaveNow();
#endif
        private bool PersistInventory()
        {
#if UNITY_EDITOR
            if (craftSaveOverride != null) return craftSaveOverride();
            if (dropSaveOverride != null) return dropSaveOverride();
#endif
            return SaveNow();
        }
        private int moveFrom = -1;
        private string inventoryMessage = "";
        private static readonly string[] EquipmentNames = { "Шапка", "Куртка", "Штаны", "Ботинки", "Рюкзак" };
        // Worn gear lives only in the equipment slots, never in the backpack grid.
        private readonly GearKind?[] equippedGear = new GearKind?[GearCatalog.SlotCount];
        internal GearKind?[] CopyEquippedGear() => (GearKind?[])equippedGear.Clone();
        internal void RestoreEquippedGear(int[] values)
        {
            System.Array.Clear(equippedGear, 0, equippedGear.Length);
            if (values == null) return;
            for (int i = 0; i < equippedGear.Length && i < values.Length; i++)
                if (values[i] >= 0 && System.Enum.IsDefined(typeof(GearKind), values[i]) &&
                    GearCatalog.FitsSlot((GearKind)values[i], (EquipSlot)i))
                    equippedGear[i] = (GearKind)values[i];
        }
        private readonly Queue<CraftRecipe> jobs = new Queue<CraftRecipe>();
        private float craftRemaining;
        private bool outputBlocked;
        private int selectedCraftJob = -1;
        private const int QueueLimit = 5;
        public static bool IsTool(ResourceKind kind) => ItemCatalog.Get(kind).Durability > 0;
        public void WearTool()
        {
            if (!(Equipped is ResourceKind kind) || !IsTool(kind)) return;
            if (--durability[selected] <= 0) { counts[selected] = 0; durability[selected] = 0; }
            if (!PersistInventory())
            {
                // World actions have already succeeded at the call sites. Keep wear in memory
                // to prevent a free repeated action; TickSave and exit save will retry persistence.
                inventoryMessage = "Износ не сохранён; повтор будет выполнен автоматически";
            }
        }
        private bool expanded;
        [SerializeField] private GameObject researchTableModel, weaponForgeModel;
        [SerializeField] private GameObject[] researchTableLodModels, weaponForgeLodModels;
        internal static readonly float[] StationLodThresholds = { .12f, .035f, .008f };
        private bool StationSelected => Equipped == ResourceKind.ResearchTable || Equipped == ResourceKind.WeaponForge || Equipped == ResourceKind.WoodenStorage || Equipped == ResourceKind.ClaimCore || Equipped == ResourceKind.Furnace;
        private Rect ScreenRect(Rect rect) => MobileControls.FitRectToArea(rect, IslandSafeArea.GuiArea);
        internal bool StationPlacementActive => !expanded && UsesTouchHud && (StationSelected || stationTouchFrame == Time.frameCount);
        private int stationTouchFrame = -1;
        private Rect StationRect => UsesTouchHud
            ? MobileControls.ToGuiSafeArea(MobileControls.Layout.Attack, Screen.height)
            : GameplayHudLayout.Current.StationAction(0, false, MirroredHud);
        private bool stationMagnet=true;
        private Rect MagnetRect => GameplayHudLayout.Current.StationAction(1, UsesTouchHud, MirroredHud);
        private Rect StationRotateRect => UsesTouchHud
            ? MobileControls.ToGuiSafeArea(MobileControls.Layout.Rotate, Screen.height)
            : GameplayHudLayout.Current.StationAction(2, false, MirroredHud);
        private GameObject stationGhost;
        private Material stationGhostMaterial;
        private ResourceKind ghostKind;
        private Bounds ghostLocalBounds;
        private bool stationValid;
        private string stationStatus = "";
        private float stationYaw;
        private GameObject StationModel(ResourceKind kind)
        {
            var model = kind == ResourceKind.ResearchTable ? researchTableModel : weaponForgeModel;
            // Authored Resources assets are included in player builds; the Editor
            // wires the serialized references through WorldSetupEditor when the scene
            // is generated, so no AssetDatabase lookup belongs in runtime code.
            if (!model) model = ItemVisuals.Model(kind);
            return model;
        }
        private GameObject[] StationModels(ResourceKind kind) =>
            kind == ResourceKind.ResearchTable ? researchTableLodModels : weaponForgeLodModels;
        [System.Serializable]
        private sealed class ClaimAccess
        {
            public string owner;
            public string[] authorized = new string[0];
        }
        private readonly Dictionary<GameObject, ClaimAccess> claimAccess = new Dictionary<GameObject, ClaimAccess>();
        // R36 ownership contract: a base has exactly one owner, an optional list of
        // authorized team members, and everyone else is a stranger. The runtime and
        // the deterministic check share this single source for who may build, open
        // and manage a claim.
        internal enum ClaimRight { None = 0, Member = 1, Owner = 2 }
        internal static ClaimRight ClaimRightFor(string owner, string[] authorized, string player)
        {
            if (string.IsNullOrEmpty(owner) || string.IsNullOrEmpty(player)) return ClaimRight.None;
            if (owner == player) return ClaimRight.Owner;
            if (authorized != null && System.Array.IndexOf(authorized, player) >= 0) return ClaimRight.Member;
            return ClaimRight.None;
        }
        internal static bool IsClaimOwner(string owner, string player) =>
            ClaimRightFor(owner, null, player) == ClaimRight.Owner;
        internal static bool LockOpensFor(LockData data, string player) =>
            data == null || !data.locked || (!string.IsNullOrEmpty(player) && data.owner == player);
        private bool hasDeathPosition;
        private Vector3 deathPosition;
        private bool[] exploredMap;
        internal bool ProfileReadyForMap => saveReady;
        internal bool[] CopyExploredMap() => exploredMap == null ? null : (bool[])exploredMap.Clone();
        internal void SetExploredMap(bool[] value) => exploredMap = value == null ? new bool[100] : (bool[])value.Clone();
        private bool soloMapOpen;
        private Texture2D soloMapTexture;
        private Terrain soloMapTerrain;
        private readonly bool[] soloMapVisible = new bool[100];
        private readonly List<int> soloMapPendingReveal = new List<int>(12);
        private float soloMapNextReveal;
        private const int SoloMapRevealRadius = 2;
        private bool[] soloMapProfileSnapshot;
        private bool soloMapInitialized;
        private readonly Vector3[] soloMapHomes = new Vector3[32];
        private int SoloMapCell(Vector3 position)
        {
            if (!soloMapTerrain) return -1;
            var local = position - soloMapTerrain.transform.position;
            var size = soloMapTerrain.terrainData.size;
            if (size.x <= 0f || size.z <= 0f || local.x < 0f || local.z < 0f || local.x >= size.x || local.z >= size.z) return -1;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / size.x * 10), 0, 9);
            int y = Mathf.Clamp(Mathf.FloorToInt((1f - local.z / size.z) * 10), 0, 9);
            return y * 10 + x;
        }
        private string SoloMapSquare(Vector3 position)
        {
            int cell = SoloMapCell(position);
            return cell < 0 ? "—" : GameplayMapLayout.Square(cell % 10, cell / 10);
        }
        private bool IsSoloMapCellVisible(int cell) => cell >= 0 && cell < soloMapVisible.Length && soloMapVisible[cell];
        private Vector2 SoloMapPoint(Rect rect, Vector3 position)
        {
            if (!soloMapTerrain) return new Vector2(float.NaN, float.NaN);
            var local = position - soloMapTerrain.transform.position;
            var terrainSize = soloMapTerrain.terrainData.size;
            return new Vector2(rect.x + Mathf.Clamp01(local.x / terrainSize.x) * rect.width,
                rect.y + (1f - Mathf.Clamp01(local.z / terrainSize.z)) * rect.height);
        }
        private void DrawSoloMapMarker(Rect rect, Vector3 position, string label, Color color)
        {
            int cell = SoloMapCell(position);
            if (!IsSoloMapCellVisible(cell)) return;
            Vector2 point = SoloMapPoint(rect, position);
            if (float.IsNaN(point.x) || float.IsNaN(point.y)) return;
            GameplayHud.MapMarker(rect, point, label + " • " + SoloMapSquare(position), color);
        }
        private void RevealSoloMap()
        {
            if (SandboxNetwork.RequestedMode != 0 || Time.unscaledTime < soloMapNextReveal) return;
            soloMapNextReveal = Time.unscaledTime + 2f;
            if (!soloMapTerrain) soloMapTerrain = Terrain.activeTerrain;
            if (!soloMapTerrain || !saveReady) return;
            if (!soloMapInitialized || soloMapProfileSnapshot != exploredMap)
            {
                soloMapInitialized = true;
                soloMapProfileSnapshot = exploredMap;
                for (int i = 0; i < soloMapVisible.Length; i++) soloMapVisible[i] = exploredMap != null && exploredMap.Length == soloMapVisible.Length && exploredMap[i];
            }
            int center = SoloMapCell(transform.position);
            if (center < 0) return;
            int cx = center % 10, cy = center / 10;
            var localPosition = transform.position - soloMapTerrain.transform.position;
            var terrainSize = soloMapTerrain.terrainData.size;
            float cellWidth = terrainSize.x / 10f;
            float cellHeight = terrainSize.z / 10f;
            for (int y = Mathf.Max(0, cy - SoloMapRevealRadius); y <= Mathf.Min(9, cy + SoloMapRevealRadius); y++)
            for (int x = Mathf.Max(0, cx - SoloMapRevealRadius); x <= Mathf.Min(9, cx + SoloMapRevealRadius); x++)
            {
                float nearestX = Mathf.Clamp(localPosition.x, x * cellWidth, (x + 1) * cellWidth);
                float cellMinZ = terrainSize.z - (y + 1) * cellHeight;
                float cellMaxZ = terrainSize.z - y * cellHeight;
                float nearestZ = Mathf.Clamp(localPosition.z, cellMinZ, cellMaxZ);
                float dx = (localPosition.x - nearestX) / cellWidth;
                float dy = (localPosition.z - nearestZ) / cellHeight;
                if (!IsWithinSoloMapRevealRadius(dx, dy)) continue;
                int index = y * 10 + x;
                if (!soloMapVisible[index]) soloMapPendingReveal.Add(index);
            }
            if (soloMapPendingReveal.Count > 0 && ExploreMapCells(soloMapPendingReveal))
                foreach (int index in soloMapPendingReveal) soloMapVisible[index] = true;
            soloMapPendingReveal.Clear();
        }
        private void BuildSoloMap()
        {
            soloMapTerrain = Terrain.activeTerrain;
            if (!soloMapTerrain || soloMapTexture) return;
            soloMapTexture = ReliefMap.Bake(soloMapTerrain);
        }
        private void DrawSoloMap()
        {
            RevealSoloMap();
            if (!soloMapTexture) BuildSoloMap();
            if (!soloMapTexture) return;
            HandleMapMouse();
            if (Event.current.type != EventType.Repaint) return;
            var layout = new GameplayMapLayout(IslandSafeArea.GuiArea);
            Rect rect = layout.Map;
            GameplayHud.DrawMapBase(layout, soloMapTexture, soloMapVisible);
            DrawSoloMapMarker(rect, transform.position, "Вы", Color.yellow);
            if (TryGetDeathPosition(out var death))
                DrawSoloMapMarker(rect, death, "Последняя смерть", new Color(.9f, .2f, .18f));
            int homeCount = CopyOwnedHomePositions(soloMapHomes);
            for (int i = 0; i < homeCount; i++)
                DrawSoloMapMarker(rect, soloMapHomes[i], "Мой дом", new Color(.3f, .85f, .9f));
            DrawPersonalMapPin(rect, soloMapTerrain);
            var controller = GetComponent<PlayerController>();
            if (controller && controller.HasBag)
                DrawSoloMapMarker(rect, controller.BagPosition, "Спальник", new Color(.95f, .65f, .25f));
            IslandLocations.DrawDiscoveredMarkers(rect, soloMapTerrain);
                        GameplayHud.Label(layout.Legend, "Вы • " + SoloMapSquare(transform.position) + "   Касание ставит или снимает метку • до 5",
                layout.Legend.height * .65f, IslandTheme.TextColor);
        }
        private bool personalPinActive;
        private Vector2 personalPin;
        private string personalPinKey;
        private void LoadPersonalPin()
        {
            if (!saveReady) return;
            string key = SandboxNetwork.OfflineSandbox ? "map.workshop.v1."+gameObject.scene.name : "map.pin.v1." + gameObject.scene.name + "." + SandboxNetwork.RequestedMode + "." +
                (SandboxNetwork.RequestedMode == 2 ? SandboxNetwork.RequestedAddress + ":" + SandboxNetwork.RequestedGamePort : "local") + "." + databasePlayer;
            if (personalPinKey == key) return;
            personalPinKey = key;
            pins.Clear();
            personalPinActive = PlayerPrefs.GetInt(key + ".active", 0) == 1;
            personalPin = new Vector2(Mathf.Clamp01(PlayerPrefs.GetFloat(key + ".x", 0)), Mathf.Clamp01(PlayerPrefs.GetFloat(key + ".y", 0)));
            if (personalPinActive) pins.Add(personalPin);
            int count=Mathf.Clamp(PlayerPrefs.GetInt(key+".count",0),0,PinLimit);
            for (int i=1;i<count;i++)
                pins.Add(new Vector2(Mathf.Clamp01(PlayerPrefs.GetFloat(key+".x"+i)),Mathf.Clamp01(PlayerPrefs.GetFloat(key+".y"+i))));
        }
        private void SavePersonalPin()
        {
            if (string.IsNullOrEmpty(personalPinKey)) return;
            personalPinActive=pins.Count>0;
            personalPin=personalPinActive ? pins[0] : default;
            PlayerPrefs.SetInt(personalPinKey+".count",pins.Count);
            for (int i=1;i<pins.Count;i++)
            {
                PlayerPrefs.SetFloat(personalPinKey+".x"+i,pins[i].x);
                PlayerPrefs.SetFloat(personalPinKey+".y"+i,pins[i].y);
            }
            PlayerPrefs.SetInt(personalPinKey + ".active", personalPinActive ? 1 : 0);
            PlayerPrefs.SetFloat(personalPinKey + ".x", personalPin.x);
            PlayerPrefs.SetFloat(personalPinKey + ".y", personalPin.y);
            PlayerPrefs.Save();
        }
        internal void DrawMiniMapPins(Rect rect, Terrain mapTerrain)
        {
            if (!mapTerrain || !saveReady || Event.current.type != EventType.Repaint) return;
            LoadPersonalPin();
            var size = mapTerrain.terrainData.size;
            if (size.x <= 0 || size.z <= 0) return;
            var inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
            void Dot(Vector2 uv, Color color)
            {
                if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return;
                var p = inner.position + Vector2.Scale(uv, inner.size);
                GameplayHud.Fill(new Rect(p.x - 3, p.y - 3, 6, 6), color);
            }
            Vector2 UV(Vector3 world)
            {
                var p = world - mapTerrain.transform.position;
                return new Vector2(p.x / size.x, 1f - p.z / size.z);
            }
            int count = CopyOwnedHomePositions(soloMapHomes);
            for (int i = 0; i < count; i++) Dot(UV(soloMapHomes[i]), Color.cyan);
            var controller = GetComponent<PlayerController>();
            if (controller && controller.HasBag) Dot(UV(controller.BagPosition), new Color(.95f,.65f,.25f));
            for (int i=0;i<pins.Count;i++) Dot(pins[i],IslandTheme.MapPinColors[i]);
        }

        private const int PinLimit = 5;
        private readonly List<Vector2> pins = new List<Vector2>(PinLimit);
        internal bool TapMap(Vector2 screen)
        {
            var rect=new GameplayMapLayout(IslandSafeArea.GuiArea).Map;
            var point=new Vector2(screen.x,Screen.height-screen.y);
            if (!saveReady || !rect.Contains(point) || rect.width<=0 || rect.height<=0) return false;
            LoadPersonalPin();
            var pos=Rect.PointToNormalized(rect,point);
            float radius=Mathf.Max(12f,.033f*rect.width);
            for (int i=0;i<pins.Count;i++)
                if (Vector2.Scale(pins[i]-pos,rect.size).sqrMagnitude<radius*radius)
                {
                    pins.RemoveAt(i);
                    SavePersonalPin();
                    return true;
                }
            if (pins.Count==PinLimit) pins.RemoveAt(0);
            pins.Add(pos);
            SavePersonalPin();
            return true;
        }

        internal void HandleMapMouse()
        {
            var e=Event.current;
            if (!UsesTouchHud && e.type==EventType.MouseUp && e.button==0 &&
                TapMap(new Vector2(e.mousePosition.x,Screen.height-e.mousePosition.y))) e.Use();
        }

        internal void DrawPersonalMapPin(Rect rect, Terrain mapTerrain)
        {
            if (!mapTerrain || !saveReady || rect.width <= 0 || rect.height <= 0) return;
            LoadPersonalPin();
            var size=mapTerrain.terrainData.size;
            var me=transform.position-mapTerrain.transform.position;
            for (int i=0;i<pins.Count;i++)
            {
                var point=rect.position+Vector2.Scale(pins[i],rect.size);
                float meters=Vector2.Distance(new Vector2(me.x,me.z),
                    new Vector2(pins[i].x*size.x,(1f-pins[i].y)*size.z));
                GameplayHud.MapMarker(rect,point,$"{i+1} • {meters:0} м",IslandTheme.MapPinColors[i]);
            }
        }

        internal bool ExploreMapCells(List<int> cells)
        {
            if (cells == null || cells.Count == 0) return true;
            if (exploredMap == null) exploredMap = new bool[100];
            var changed = new List<int>(cells.Count);
            foreach (int index in cells)
            {
                if (index < 0 || index >= 100) return false;
                if (exploredMap[index]) continue;
                exploredMap[index] = true;
                changed.Add(index);
            }
            if (changed.Count == 0 || (mapSaveOverride != null ? mapSaveOverride() : SaveNow())) return true;
            foreach (int index in changed) exploredMap[index] = false;
            return false;
        }
#if UNITY_EDITOR
        internal void CheckSoloMapSave()
        {
            bool oldReady = saveReady;
            int previousMode = SandboxNetwork.RequestedMode;
            var previous = exploredMap;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                exploredMap = new bool[100];
                mapSaveOverride = () => false;
                if (ExploreMapCells(new List<int> { 11, 12 }) || exploredMap[11] || exploredMap[12])
                    throw new System.InvalidOperationException("Отказ записи открыл клетки карты");
                mapSaveOverride = () => true;
                if (!ExploreMapCells(new List<int> { 11, 12 }) || !exploredMap[11] || !exploredMap[12])
                    throw new System.InvalidOperationException("Клетки карты не сохранились при успешной записи");
                if (!ExploreMapCells(new List<int> { 11, 12 }) || !exploredMap[11] || !exploredMap[12])
                    throw new System.InvalidOperationException("Повтор исследования изменил сохранённые клетки");
                if (!IsWithinSoloMapRevealRadius(2, 0) || !IsWithinSoloMapRevealRadius(1, 1) ||
                    IsWithinSoloMapRevealRadius(2, 1) || IsWithinSoloMapRevealRadius(0, 3))
                    throw new System.InvalidOperationException("Радиус открытия карты не совпадает с евклидовой зоной обзора");
                if (!IsWithinSoloMapRevealRadius(1.99f, 0f) ||
                    IsWithinSoloMapRevealRadius(2.01f, 0f) ||
                    !IsWithinSoloMapRevealRadius(0f, 0f))
                    throw new System.InvalidOperationException("Открытие карты не учитывает ближайшую точку клетки на границе радиуса");
                var previousTerrain = soloMapTerrain;
                var previousVisible = (bool[])soloMapVisible.Clone();
                var terrainRoot = new GameObject("Проверка координат карты");
                var terrain = terrainRoot.AddComponent<Terrain>();
                var terrainData = new TerrainData { size = new Vector3(100f, 20f, 100f) };
                terrain.terrainData = terrainData;
                try
                {
                    soloMapTerrain = terrain;
                    var point = SoloMapPoint(new Rect(10f, 20f, 100f, 100f), new Vector3(50f, 0f, 50f));
                    if (Mathf.Abs(point.x - 60f) > .01f || Mathf.Abs(point.y - 70f) > .01f ||
                        SoloMapCell(new Vector3(50f, 0f, 50f)) != 55)
                        throw new System.InvalidOperationException("Маркер карты неверно проецируется на клетку острова");
                    var player = new GameObject("Проверка края карты");
                    try
                    {
                        player.transform.position = new Vector3(1f, 0f, 50f);
                        int edgeCell = SoloMapCell(player.transform.position);
                        float edgeLocalX = player.transform.position.x - terrain.transform.position.x;
                        float edgeDx = (edgeLocalX - Mathf.Clamp(edgeLocalX, 0f, terrainData.size.x / 10f)) / (terrainData.size.x / 10f);
                        if (edgeCell != 50 || !IsWithinSoloMapRevealRadius(edgeDx, 0f))
                            throw new System.InvalidOperationException("Игрок у края острова не попадает в открытый круг карты");
                    }
                    finally { DestroyImmediate(player); }
                    System.Array.Clear(soloMapVisible, 0, soloMapVisible.Length);
                    if (IsSoloMapCellVisible(55) || IsSoloMapCellVisible(-1))
                        throw new System.InvalidOperationException("Туман войны открыл маркер неизведанной клетки");
                    soloMapVisible[55] = true;
                    if (!IsSoloMapCellVisible(SoloMapCell(new Vector3(50f, 0f, 50f))))
                        throw new System.InvalidOperationException("Открытая клетка скрывает маркер карты");
                }
                finally
                {
                    soloMapTerrain = previousTerrain;
                    System.Array.Copy(previousVisible, soloMapVisible, previousVisible.Length);
                    DestroyImmediate(terrainRoot);
                    DestroyImmediate(terrainData);
                }
            }
            finally
            {
                mapSaveOverride = null;
                exploredMap = previous;
                saveReady = oldReady;
                SandboxNetwork.RequestedMode = previousMode;
            }
        }
#endif
        private static bool IsWithinSoloMapRevealRadius(float dx, float dy) =>
            dx * dx + dy * dy <= SoloMapRevealRadius * SoloMapRevealRadius;
        internal bool TryGetDeathPosition(out Vector3 position)
        {
            position = deathPosition;
            return hasDeathPosition && Finite(position.x) && Finite(position.y) && Finite(position.z);
        }
        internal int CopyOwnedHomePositions(Vector3[] destination)
        {
            if (destination == null) return 0;
            int count = 0;
            string owner = ClaimPlayer;
            if (string.IsNullOrEmpty(owner)) return 0;
            foreach (var core in claimCores)
                if (core && claimAccess.TryGetValue(core, out var access) && IsClaimOwner(access.owner, owner) && count < destination.Length)
                    destination[count++] = core.transform.position;
            return count;
        }
        private string ClaimPlayer => SandboxNetwork.RequestedMode == 2
            ? GetComponent<SandboxNetwork>()?.VerifiedBoxOwner : databasePlayer;
        public bool CanAccessClaim(GameObject core) => CanAccessClaim(core, ClaimPlayer);
        private bool CanAccessClaim(GameObject core, string player)
        {
            if (string.IsNullOrEmpty(player) || !claimAccess.TryGetValue(core, out var access)) return false;
            return ClaimRightFor(access.owner, access.authorized, player) != ClaimRight.None;
        }
        public bool CanBuildAt(Vector3 point) => CanBuildAt(point, ClaimPlayer);
        internal bool CanBuildAt(Vector3 point, string player)
        {
            var builder = GetComponent<HouseBuilder>();
            if (!builder) return false;
            foreach (var core in claimCores)
                if (core && builder.IsInClaimTerritory(core.transform.position, point) && !CanAccessClaim(core, player)) return false;
            return true;
        }
        [System.Serializable]
        public sealed class LockData
        {
            public string owner;
            public int tier = 1;
            public bool locked = true;
        }
        private readonly Dictionary<GameObject, LockData> locks = new Dictionary<GameObject, LockData>();
        public LockData GetLock(GameObject root) => root && locks.TryGetValue(root, out var data) ? data : null;
        public void ForgetLock(GameObject root) => locks.Remove(root);
        private static bool ValidLock(LockData data) =>
            data != null && !string.IsNullOrWhiteSpace(data.owner) && data.tier >= 1 && data.tier <= 3;

        public void RestoreLock(GameObject root, LockData data)
        {
            if (ValidLock(data)) locks[root] = data;
        }
        public bool CanOpenLock(GameObject root)
        {
            var data = GetLock(root);
            if (SandboxNetwork.RequestedMode == 2 && (storages.ContainsKey(root) || claimContainers.ContainsKey(root)))
            {
                if (data == null || !data.locked) return true;
                var network = GetComponent<SandboxNetwork>();
                return network && network.VerifiedBoxOwner != null && data.owner == network.VerifiedBoxOwner;
            }
            return LockOpensFor(data, databasePlayer);
        }
        private GameObject FindLockTarget()
        {
            var camera = GetComponentInChildren<Camera>();
            if (!camera || expanded) return null;
            var hits = Physics.RaycastAll(camera.transform.position, camera.transform.forward, 3f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                var door = hit.collider.GetComponentInParent<WoodDoor>();
                if (door) return SandboxNetwork.RequestedMode == 2 ? null : door.gameObject;
                var root = hit.collider.gameObject;
                if (claimContainers.ContainsKey(root) && GetLock(root) == null)
                    return OwnsClaim(root, ClaimPlayer) && (SandboxNetwork.RequestedMode != 2 || HostSupportsClaimLock)
                        ? root : null;
                if (SandboxNetwork.RequestedMode == 2 && claimContainers.ContainsKey(root))
                {
                    var identity = ClaimPlayer;
                    return HostSupportsClaimToggle && OwnsClaim(root, identity) && GetLock(root).owner == identity
                        ? root : null;
                }
                if (SandboxNetwork.RequestedMode == 2 && storages.ContainsKey(root) && GetLock(root) != null)
                {
                    var network = GetComponent<SandboxNetwork>();
                    if (!HostSupportsBoxToggle || !network || network.VerifiedBoxOwner == null ||
                        GetLock(root).owner != network.VerifiedBoxOwner) return null;
                }
                return storages.ContainsKey(root) || claimContainers.ContainsKey(root) ? root : null;
            }
            return null;
        }
        private ConstructionHudLayout AccessHud => new ConstructionHudLayout(GameplayHudLayout.Current);
        private Rect LockRect => AccessHud.Right(1);
        private int lastAccessTouchFrame = -1;
        private GameObject pickingTarget;
        private Vector3 pickingOrigin;
        private int pickingHits, pickingErrors;
        private float pickingStart, pickingZone;
        private string pickingMessage = "";
        private GameObject lockMessageRoot;
        private Rect PickRect => AccessHud.Right(2);
        private float PickPhase => Mathf.Repeat((Time.unscaledTime - pickingStart)*.7f, 1f);
        private enum BoxLockAction { Install, Toggle, Upgrade, BeginPicking, FinishPicking }

        private bool SaveLocalLock(GameObject root, BoxLockAction action)
        {
            bool Persist()
            {
                if (!root.GetComponent<WoodDoor>()) return SaveNow();
                var builder = GetComponent<HouseBuilder>();
                if (!builder || !builder.TryCaptureDoor(root, out var file, out var world)) return false;
                return SaveWorldChange(file, world);
            }
            if (ChangeLocalLock(root, action, Persist)) { pickingMessage = ""; return true; }
            pickingMessage = "Не удалось изменить замок";
            return false;
        }

        private bool ChangeLocalLock(GameObject root, BoxLockAction action, System.Func<bool> persist)
        {
            if (!root || SandboxNetwork.RequestedMode == 2 || !LocalWorldReady ||
                !HostProfileReady || string.IsNullOrWhiteSpace(databasePlayer)) return false;
            bool picking = action == BoxLockAction.BeginPicking || action == BoxLockAction.FinishPicking;
            if (!root.GetComponent<WoodDoor>() && !storages.ContainsKey(root) &&
                (!claimContainers.ContainsKey(root) || (!picking && !OwnsClaim(root, databasePlayer)))) return false;
            var previous = GetLock(root);
            bool mine = previous != null && previous.owner == databasePlayer;
            var next = previous == null ? new LockData { owner = databasePlayer } :
                new LockData { owner = previous.owner, tier = previous.tier, locked = previous.locked };
            var resource = ResourceKind.Metal;
            int cost = 0;
            switch (action)
            {
                case BoxLockAction.Install:
                    if (previous != null || !CanBuildAt(root.transform.position)) return false;
                    cost = BoxLockCost;
                    break;
                case BoxLockAction.Toggle:
                    if (!mine) return false;
                    next.locked = !next.locked;
                    break;
                case BoxLockAction.Upgrade:
                    if (!mine || next.tier >= 3 || !CanBuildAt(root.transform.position)) return false;
                    cost = UpgradeCost(next.tier);
                    next.tier++;
                    break;
                case BoxLockAction.BeginPicking:
                case BoxLockAction.FinishPicking:
                    if (previous == null || mine || !previous.locked) return false;
                    if (action == BoxLockAction.BeginPicking) { resource = ResourceKind.Lockpick; cost = 1; }
                    else next.locked = false;
                    break;
                default: return false;
            }
            if (Count(resource) < cost) return false;
            // Remove changes only counts. The persistence callback captures the lock and slots together.
            var before = cost > 0 ? (int[])counts.Clone() : null;
            bool saved = false;
            try
            {
                Remove(resource, cost);
                locks[root] = next;
                saved = persist();
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    before?.CopyTo(counts, 0);
                    if (previous == null) ForgetLock(root);
                    else locks[root] = previous;
                }
            }
        }

        private void StartPicking(GameObject root)
        {
            if (Count(ResourceKind.Lockpick) < 1) { pickingMessage = "Нужна отмычка"; return; }
            if (!SaveLocalLock(root, BoxLockAction.BeginPicking)) return;
            pickingTarget = root;
            pickingOrigin = transform.position;
            pickingHits = pickingErrors = 0;
            pickingStart = Time.unscaledTime;
            pickingZone = UnityEngine.Random.Range(.15f,.75f);
            pickingMessage = "";
        }
        private void StopPicking(string message)
        {
            pickingTarget = null;
            pickingMessage = message;
        }
        private void TickPicking()
        {
            if (!pickingTarget) return;
            if (!LocalWorldReady || expanded || FindLockTarget() != pickingTarget || Vector3.Distance(transform.position,pickingOrigin) > .5f ||
                GetLock(pickingTarget) == null || !GetLock(pickingTarget).locked || Time.unscaledTime-pickingStart > 60f)
                StopPicking("Попытка прервана");
        }
        private void PickAction()
        {
            TickPicking();
            if (!pickingTarget) return;
            var data = GetLock(pickingTarget);
            float width = data.tier == 1 ? .20f : data.tier == 2 ? .14f : .10f;
            if (Mathf.Abs(PickPhase-pickingZone) <= width*.5f) pickingHits++;
            else pickingErrors++;
            if (pickingErrors >= 2) { StopPicking("Отмычка сломана"); return; }
            if (pickingHits >= data.tier*2+1)
            {
                if (SaveLocalLock(pickingTarget, BoxLockAction.FinishPicking)) StopPicking("Замок взломан");
                return;
            }
            pickingZone = UnityEngine.Random.Range(.15f,.75f);
        }
        private void DrawPicking(ConstructionHudLayout layout, LockData data)
        {
            int requiredHits = data.tier * 2 + 1;
            ConstructionArtwork.Card(layout.Right(0), "Взлом замка • уровень " + data.tier,
                $"Успехи {pickingHits}/{requiredHits} • Ошибки {pickingErrors}/2", "tool_pick",
                detailColor: pickingErrors > 0 ? ConstructionArtwork.Missing : ConstructionArtwork.Ready,
                meter: pickingHits / (float)requiredHits);
            float width = data.tier == 1 ? .20f : data.tier == 2 ? .14f : .10f;
            ConstructionArtwork.Picking(layout.Right(1), pickingZone, width, PickPhase);
            ConstructionArtwork.Command(PickRect, UsesTouchHud ? "Нажать" : "Нажать [L]", "Когда метка в зелёной зоне",
                "tool_pick", ConstructionArtwork.State(PickRect, active: true));
            ConstructionArtwork.Card(layout.Right(3), "Не двигайтесь", "Удерживайте замок в прицеле", "tool_access");
            float remaining = Mathf.Max(0f, 60f - (Time.unscaledTime - pickingStart));
            ConstructionArtwork.Card(layout.Right(4), "Время попытки", Mathf.CeilToInt(remaining) + " с", "tool_clock",
                detailColor: remaining <= 10f ? ConstructionArtwork.Missing : IslandTheme.MutedText, meter: remaining / 60f, meterWarning: remaining <= 10f);
        }
        private void LockAction()
        {
            if (pickingTarget) { PickAction(); return; }
            var root = FindLockTarget();
            if (!root) return;
            var builder = GetComponent<HouseBuilder>();
            if (!builder || builder.Active) return;
            lockMessageRoot = root;
            var data = GetLock(root);
            bool claim = claimContainers.ContainsKey(root);
            if (SandboxNetwork.RequestedMode == 2)
            {
                if (!claim && !storages.ContainsKey(root)) return;
                var network = GetComponent<SandboxNetwork>();
                pickingMessage = !(claim ? HostSupportsClaimLock : HostSupportsBoxLock) ? "Хост не поддерживает установку" :
                    !network || network.VerifiedBoxOwner == null ? "Ожидание проверки ключа" :
                    data != null ? (network.RequestBoxLock(root, claim: claim) ? "Запрос отправлен" : "Не удалось отправить запрос") :
                    Count(ResourceKind.Metal) < BoxLockCost ? "Нужно 30 металла" :
                    network.RequestBoxLock(root, claim: claim) ? "Металл зарезервирован" : "Не удалось создать резерв";
                return;
            }
            if (data == null) SaveLocalLock(root, BoxLockAction.Install);
            else if (data.owner == databasePlayer) SaveLocalLock(root, BoxLockAction.Toggle);
            else if (data.locked) StartPicking(root);
        }
        private Rect LockUpgradeRect => AccessHud.Right(2);
        // FindLockTarget already filters remote boxes by verified owner.
        private bool CanOfferUpgrade(GameObject root)
        {
            var data = GetLock(root);
            if (data == null || pickingTarget || UpgradeCost(data.tier) == 0) return false;
            if (claimContainers.ContainsKey(root))
            {
                var identity = ClaimPlayer;
                return OwnsClaim(root, identity) && data.owner == identity &&
                    (SandboxNetwork.RequestedMode != 2 || HostSupportsClaimUpgrade);
            }
            return SandboxNetwork.RequestedMode == 2 && storages.ContainsKey(root)
                ? HostSupportsBoxUpgrade : data.owner == databasePlayer;
        }

        private void UpgradeLock()
        {
            if (pickingTarget || expanded) return;
            var root=FindLockTarget();
            var data=GetLock(root);
            if (!CanOfferUpgrade(root)) return;
            lockMessageRoot = root;
            int cost = UpgradeCost(data.tier);
            bool claim = claimContainers.ContainsKey(root);
            if (SandboxNetwork.RequestedMode == 2 && (claim || storages.ContainsKey(root)))
            {
                var network = GetComponent<SandboxNetwork>();
                pickingMessage = Count(ResourceKind.Metal) < cost ? $"Нужно {cost} металла" :
                    network && network.RequestBoxLock(root, upgrade: true, claim: claim) ? "Металл зарезервирован" :
                    "Не удалось создать резерв";
                return;
            }
            SaveLocalLock(root, BoxLockAction.Upgrade);
        }
        private float lockNoticeUntil;
        private GameObject AccessTarget(HouseBuilder builder, out WoodDoor door, out bool manageable)
        {
            door = builder.DoorTarget();
            var root = FindLockTarget();
            manageable = root;
            if (root)
            {
                if (door && door.gameObject != root) door = null;
                return root;
            }
            if (door) return door.gameObject;
            var storage = FindStorage();
            return GetLock(storage) != null ? storage : null;
        }

        private string MetalStock(int cost) => "Металл " + Count(ResourceKind.Metal) + "/" + cost;

        private bool LockPrimary(GameObject root, bool manageable, out string title, out string detail)
        {
            var data = GetLock(root);
            bool remote = SandboxNetwork.RequestedMode == 2;
            bool claim = claimContainers.ContainsKey(root);
            bool mine = data != null && (remote ? manageable : data.owner == databasePlayer);
            title = data == null ? "Установить замок" : mine ? (data.locked ? "Отпереть замок" : "Запереть замок") :
                data.locked ? "Взломать замок" : "Замок открыт";
            detail = data == null ? MetalStock(BoxLockCost) : mine ? "Вы управляете замком" :
                data.locked ? "Отмычка " + Count(ResourceKind.Lockpick) + "/1" : "Замок отперт";
            if (!manageable)
            {
                title = "Управление замком недоступно";
                detail = root.GetComponent<WoodDoor>() ? (remote ? "Замком двери управляет хост" : "Подойдите ближе к замку") : "Нет доступа к управлению";
                return false;
            }
            if (!LocalWorldReady || !HostProfileReady || !remote && string.IsNullOrWhiteSpace(databasePlayer))
            { detail = "Ожидание готовности профиля"; return false; }
            if (claim && mine && !remote && !OwnsClaim(root, databasePlayer))
            { detail = "Нет прав владельца сердца"; return false; }
            if (remote)
            {
                var network = GetComponent<SandboxNetwork>();
                if (!(claim ? HostSupportsClaimLock : HostSupportsBoxLock))
                { detail = "Хост не поддерживает операцию"; return false; }
                if (!network || network.VerifiedBoxOwner == null)
                { detail = "Ожидание проверки ключа"; return false; }
            }
            if (data == null)
            {
                if (!remote && !CanBuildAt(root.transform.position)) { detail = "Нет права строительства"; return false; }
                return Count(ResourceKind.Metal) >= BoxLockCost;
            }
            if (mine) return true;
            return data.locked && Count(ResourceKind.Lockpick) > 0;
        }

        private bool LockUpgradeAvailable(GameObject root, bool manageable, out string detail)
        {
            var data = GetLock(root);
            detail = data != null && data.tier >= 3 ? "Максимальный уровень" : "Нет доступа к улучшению";
            if (!manageable || !CanOfferUpgrade(root)) return false;
            detail = MetalStock(UpgradeCost(data.tier));
            if (!LocalWorldReady || !HostProfileReady) { detail = "Ожидание готовности профиля"; return false; }
            if (SandboxNetwork.RequestedMode != 2 && !CanBuildAt(root.transform.position))
            { detail = "Нет права строительства"; return false; }
            return Count(ResourceKind.Metal) >= UpgradeCost(data.tier);
        }

#if UNITY_EDITOR
        internal void CheckLockPresentation()
        {
            var root = new GameObject("Проверка замка двери");
            int oldMode = SandboxNetwork.RequestedMode;
            try
            {
                root.SetActive(false);
                root.AddComponent<WoodDoor>();
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                kinds[0] = ResourceKind.Metal;
                counts[0] = BoxLockCost - 1;
                if (LockPrimary(root, true, out _, out _)) throw new System.InvalidOperationException("Доступна установка без металла");
                counts[0] = BoxLockCost;
                if (!LockPrimary(root, true, out _, out _)) throw new System.InvalidOperationException("Недоступна установка замка");
                RestoreLock(root, new LockData { owner = databasePlayer, tier = 1 });
                if (!LockPrimary(root, true, out _, out _) || LockUpgradeAvailable(root, true, out _))
                    throw new System.InvalidOperationException("Неверное состояние замка владельца");
                counts[0] = UpgradeCost(1);
                if (!LockUpgradeAvailable(root, true, out _)) throw new System.InvalidOperationException("Недоступно улучшение замка");
                RestoreLock(root, new LockData { owner = databasePlayer, tier = 3 });
                if (LockUpgradeAvailable(root, true, out _)) throw new System.InvalidOperationException("Доступно улучшение замка третьего уровня");
                RestoreLock(root, new LockData { owner = "other", locked = true });
                if (LockPrimary(root, true, out _, out _) || CanOpenLock(root))
                    throw new System.InvalidOperationException("Чужой замок доступен без отмычки");
                kinds[1] = ResourceKind.Lockpick;
                counts[1] = 1;
                if (!LockPrimary(root, true, out _, out _) || LockUpgradeAvailable(root, true, out _))
                    throw new System.InvalidOperationException("Неверное состояние доступности взлома");
                RestoreLock(root, new LockData { owner = "other", locked = false });
                if (LockPrimary(root, true, out _, out _) || !CanOpenLock(root))
                    throw new System.InvalidOperationException("Неверное состояние отпертой двери");
                SandboxNetwork.RequestedMode = 2;
                if (LockPrimary(root, false, out _, out _) || LockUpgradeAvailable(root, false, out _))
                    throw new System.InvalidOperationException("Гостю доступно изменение замка двери");
            }
            finally
            {
                SandboxNetwork.RequestedMode = oldMode;
                ForgetLock(root);
                DestroyImmediate(root);
                counts[0] = counts[1] = 0;
                saveReady = false;
            }
        }
#endif

        private bool HandleAccessTouch(Vector2 point, HouseBuilder builder)
        {
            if (!builder || builder.Active || !AccessHud.RightPanel.Contains(point)) return false;
            var root = AccessTarget(builder, out var door, out bool manageable);
            if (!root && !pickingTarget) return Time.unscaledTime < lockNoticeUntil && AccessHud.Right(4).Contains(point);
            if (lastAccessTouchFrame == Time.frameCount) return true;
            lastAccessTouchFrame = Time.frameCount;
            if (pickingTarget)
            {
                if (PickRect.Contains(point)) PickAction();
                return true;
            }
            if (LockRect.Contains(point) && LockPrimary(root, manageable, out _, out _)) LockAction();
            if (LockUpgradeRect.Contains(point) && LockUpgradeAvailable(root, manageable, out _)) UpgradeLock();
            if (door && AccessHud.Right(3).Contains(point) && CanOpenLock(door.gameObject)) builder.Interact();
            return true;
        }

        private readonly GuiWindowMotion accessWindow = new GuiWindowMotion();

        private void DrawLock(HouseBuilder builder)
        {
            if (!builder || builder.Active || Event.current.type != EventType.Repaint) return;
            var layout = AccessHud;
            if (pickingTarget && GetLock(pickingTarget) is LockData pickingData)
            {
                using var fade = new IslandMotion.AlphaScope(accessWindow.Sample(2, layout.RightPanel, Time.unscaledTime));
                GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Взлом", "lockpick", null, ArtSurface.BuildPanel);
                DrawPicking(layout, pickingData);
                return;
            }
            var root = AccessTarget(builder, out var door, out bool manageable);
            if (!root)
            {
                accessWindow.DrawExit(accessWindow.Sample(0, layout.RightPanel, Time.unscaledTime), false, ArtSurface.BuildPanel);
                if (Time.unscaledTime < lockNoticeUntil) DrawAccessNotice(layout.Right(4), inventoryMessage);
                return;
            }
            var data = GetLock(root);
            using var accessFade = new IslandMotion.AlphaScope(accessWindow.Sample(1, layout.RightPanel, Time.unscaledTime));
            GameplayHud.Card(layout.RightPanel, layout.RightHeader, "Замок", "lock", null, ArtSurface.BuildPanel);
            var targetDoor = root.GetComponent<WoodDoor>();
            string targetName = targetDoor ? "Дверь" : claimContainers.ContainsKey(root) ? "Сердце дома" : "Ящик";
            string state = data == null ? "Без замка" : $"Замок {data.tier}/3 • " + (data.locked ? "Заперт" : "Отперт");
            if (targetDoor) targetName += targetDoor.IsOpen ? " открыта" : " закрыта";
            ConstructionArtwork.Card(layout.Right(0), targetName, state,
                data == null ? "tool_key" : data.locked ? "tool_locked" : "tool_unlocked",
                detailColor: data == null ? IslandTheme.MutedText : data.locked ? IslandTheme.Accent : ConstructionArtwork.Ready);
            bool primary = LockPrimary(root, manageable, out string title, out string detail);
            bool mine = data != null && (SandboxNetwork.RequestedMode == 2 ? manageable : data.owner == databasePlayer);
            string primaryIcon = data == null ? "tool_key" : mine ? (data.locked ? "tool_unlocked" : "tool_locked") :
                data.locked ? "tool_pick" : "tool_unlocked";
            ConstructionArtwork.Command(LockRect, title + (UsesTouchHud ? "" : " [L]"), detail, primaryIcon,
                ConstructionArtwork.State(LockRect, primary), primary ? ConstructionArtwork.Ready : ConstructionArtwork.Missing);
            if (data != null)
            {
                bool upgrade = LockUpgradeAvailable(root, manageable, out detail);
                ConstructionArtwork.Command(LockUpgradeRect, (data.tier < 3 ? "Улучшить до " + (data.tier + 1) : "Улучшение") +
                    (UsesTouchHud ? "" : " [I]"), detail, "tool_upgrade", ConstructionArtwork.State(LockUpgradeRect, upgrade),
                    upgrade ? ConstructionArtwork.Ready : ConstructionArtwork.Missing);
            }
            if (targetDoor)
            {
                bool allowed = door && CanOpenLock(root);
                ConstructionArtwork.Command(layout.Right(3), (targetDoor.IsOpen ? "Закрыть дверь" : "Открыть дверь") + (UsesTouchHud ? "" : " [F]"),
                    !door ? "Наведитесь на дверь" : allowed ? "Доступ разрешён" : "Дверь заперта",
                    targetDoor.IsOpen ? "tool_door_closed" : "tool_door_open", ConstructionArtwork.State(layout.Right(3), allowed, allowed),
                    allowed ? ConstructionArtwork.Ready : ConstructionArtwork.Missing);
            }
            if (Time.unscaledTime < lockNoticeUntil) DrawAccessNotice(layout.Right(4), inventoryMessage);
            else if (lockMessageRoot == root && !string.IsNullOrEmpty(pickingMessage)) DrawAccessNotice(layout.Right(4), pickingMessage);
        }

        private void DrawAccessNotice(Rect rect, string message)
        {
            SystemArtwork.Notice(rect, message, NoticeTone.Info, rect.height * .38f, lockFeedback.Sample(message));
        }
        private readonly List<GameObject> claimCores = new List<GameObject>();
        private readonly Dictionary<GameObject, int> claimHealth = new Dictionary<GameObject, int>();
        [System.Serializable]
        private sealed class ClaimStock
        {
            public float wood, stone, metal;
        }
        private readonly Dictionary<GameObject, ClaimStock> claimStocks = new Dictionary<GameObject, ClaimStock>();
        private float nextUpkeep;
        private readonly Dictionary<GameObject, StorageData> claimContainers = new Dictionary<GameObject, StorageData>();
        private static int ContainerCount(StorageData data, ResourceKind kind)
        {
            int total = 0;
            for (int i = 0; i < data.counts.Length; i++) if (data.kinds[i] == kind) total += data.counts[i];
            return total;
        }
        private static void ConsumeUpkeep(StorageData data, ResourceKind kind, float rate, ref float fraction)
        {
            int available = ContainerCount(data, kind);
            if (available == 0) { fraction = 0; return; }
            fraction += rate / 86400f;
            int amount = Mathf.Min(available, Mathf.FloorToInt(fraction));
            fraction -= amount;
            for (int i = 0; i < data.counts.Length && amount > 0; i++)
            {
                if (data.kinds[i] != kind) continue;
                int n = Mathf.Min(amount, data.counts[i]);
                data.counts[i] -= n; amount -= n;
            }
            if (ContainerCount(data, kind) == 0) fraction = 0;
        }
        private void TickUpkeep()
        {
            // Free LAN buildings never consume core supplies or decay.
            if (SandboxNetwork.RequestedMode != 0 || !saveReady || Time.unscaledTime < nextUpkeep) return;
            nextUpkeep = Time.unscaledTime + 1f;
            var builder = GetComponent<HouseBuilder>();
            if (!builder || !builder.Ready) return;
            foreach (var pair in new List<KeyValuePair<GameObject, StorageData>>(claimContainers))
            {
                if (!pair.Key || !claimContainers.ContainsKey(pair.Key) || !builder.TryCalculateUpkeep(pair.Key.transform.position, out _, out var wood, out var stone, out var metal)) continue;
                var fraction = claimStocks[pair.Key];
                var oldWoodFraction = fraction.wood; var oldStoneFraction = fraction.stone; var oldMetalFraction = fraction.metal;
                var oldKinds = (ResourceKind[])pair.Value.kinds.Clone();
                var oldCounts = (int[])pair.Value.counts.Clone();
                var oldDurability = (int[])pair.Value.durability.Clone();
                bool woodMissing = wood > 0 && ContainerCount(pair.Value, ResourceKind.Wood) == 0;
                bool stoneMissing = stone > 0 && ContainerCount(pair.Value, ResourceKind.Stone) == 0;
                ConsumeUpkeep(pair.Value, ResourceKind.Wood, wood, ref fraction.wood);
                ConsumeUpkeep(pair.Value, ResourceKind.Stone, stone, ref fraction.stone);
                bool metalMissing = metal > 0 && ContainerCount(pair.Value, ResourceKind.Metal) == 0;
                ConsumeUpkeep(pair.Value, ResourceKind.Metal, metal, ref fraction.metal);
                string beforeWorld = null;
                if (woodMissing || stoneMissing || metalMissing)
                    beforeWorld = builder.NetworkBuildings();
                string stagedWorld = null;
                if (beforeWorld != null)
                    stagedWorld = builder.StageClaimDecay(pair.Key.transform.position, woodMissing, stoneMissing, metalMissing, 1f);
                bool changed = oldWoodFraction != fraction.wood || oldStoneFraction != fraction.stone || oldMetalFraction != fraction.metal ||
                    !System.Linq.Enumerable.SequenceEqual(oldCounts, pair.Value.counts) || stagedWorld != null;
                if (!changed) continue;
                if (!SaveUpkeepState())
                {
                    System.Array.Copy(oldKinds, pair.Value.kinds, oldKinds.Length);
                    System.Array.Copy(oldCounts, pair.Value.counts, oldCounts.Length);
                    System.Array.Copy(oldDurability, pair.Value.durability, oldDurability.Length);
                    fraction.wood = oldWoodFraction; fraction.stone = oldStoneFraction; fraction.metal = oldMetalFraction;
                    if (stagedWorld != null) builder.RestoreClaimDecaySnapshot(beforeWorld);
                    continue;
                }
                if (stagedWorld != null && !builder.ApplyClaimDecaySnapshot(stagedWorld))
                {
                    if (!builder.RollbackClaimDecaySnapshot(beforeWorld))
                        Debug.LogError("Не удалось откатить износ построек после отказа записи");
                    System.Array.Copy(oldKinds, pair.Value.kinds, oldKinds.Length);
                    System.Array.Copy(oldCounts, pair.Value.counts, oldCounts.Length);
                    System.Array.Copy(oldDurability, pair.Value.durability, oldDurability.Length);
                    fraction.wood = oldWoodFraction; fraction.stone = oldStoneFraction; fraction.metal = oldMetalFraction;
                    if (!SaveUpkeepState()) Debug.LogError("Не удалось откатить запасы сердца после отказа записи построек");
                }
            }
        }
        private GameObject FindClaimTarget()
        {
            var camera = GetComponentInChildren<Camera>();
            if (!camera || expanded) return null;
            var hits = Physics.RaycastAll(camera.transform.position, camera.transform.forward, 4f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                return claimHealth.ContainsKey(hit.collider.gameObject) ? hit.collider.gameObject : null;
            }
            return null;
        }
        public bool TryDamageClaim(ResourceKind? tool)
        {
            if (SandboxNetwork.RequestedMode == 2) return false;
            if (SandboxNetwork.RequestedMode == 1)
            {
                var network = GetComponent<SandboxNetwork>();
                if (!network || !network.IsAdmittedHost) return false;
            }
            var core = FindClaimTarget();
            if (!core || !tool.HasValue) return false;
            int damage;
            switch (tool.Value)
            {
                case ResourceKind.StoneAxe: damage = 12; break;
                case ResourceKind.StonePickaxe: damage = 5; break;
                case ResourceKind.WoodenSpear: damage = 4; break;
                default: return false;
            }
            int previousHealth = claimHealth[core];
            var oldAccess = claimAccess[core];
            var oldStock = claimStocks[core];
            var oldLock = GetLock(core);
            claimContainers.TryGetValue(core, out var contents);
            var drops = new List<(Vector3 position, ResourceKind kind, int count, int durability)>();
            if (previousHealth <= damage && contents != null)
            {
                for (int i = 0; i < contents.counts.Length; i++)
                    if (contents.counts[i] > 0)
                        drops.Add((core.transform.position + Vector3.up * .5f +
                            new Vector3(Mathf.Cos(i * 2.399963f), 0, Mathf.Sin(i * 2.399963f)) * (.35f + .035f * i),
                            contents.kinds[i], contents.counts[i], contents.durability[i]));
            }
            bool destroyed = previousHealth <= damage;
            if (destroyed)
            {
                if (contents != null) System.Array.Clear(contents.counts, 0, contents.counts.Length);
                claimCores.Remove(core); claimHealth.Remove(core); ForgetLock(core); claimAccess.Remove(core);
                claimStocks.Remove(core); claimContainers.Remove(core);
            }
            else claimHealth[core] = previousHealth - damage;
            bool saved = SaveClaimState(destroyed ? core : null);
            if (!saved)
            {
                if (destroyed)
                {
                    claimCores.Add(core); claimHealth[core] = previousHealth;
                    claimAccess[core] = oldAccess; claimStocks[core] = oldStock;
                    if (contents != null) claimContainers[core] = contents;
                    if (oldLock != null) locks[core] = oldLock;
                    if (contents != null)
                        for (int i = 0; i < drops.Count; i++)
                        {
                            var slot = System.Array.FindIndex(contents.counts, count => count == 0);
                            if (slot < 0) break;
                            contents.kinds[slot] = drops[i].kind; contents.counts[slot] = drops[i].count;
                            contents.durability[slot] = drops[i].durability;
                        }
                }
                else claimHealth[core] = previousHealth;
            }
            if (!saved) return false;
            if (destroyed)
            {
                if (activeStorage == core) { activeStorage = null; if (expanded) Toggle(); }
                core.SetActive(false);
                if (Application.isPlaying) Destroy(core); else DestroyImmediate(core);
                foreach (var drop in drops) SpawnInventoryDrop(drop.position, drop.kind, drop.count, drop.durability);
            }
            return true;
        }
        private void RemoveClaim(GameObject core)
        {
            claimCores.Remove(core);
            claimHealth.Remove(core);
            ForgetLock(core);
            claimAccess.Remove(core);
            claimStocks.Remove(core);
            if (claimContainers.TryGetValue(core, out var contents))
            {
                for (int i = 0; i < contents.counts.Length; i++)
                {
                    if (contents.counts[i] <= 0) continue;
                    float angle = i * 2.399963f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (.35f + .035f * i);
                    SpawnInventoryDrop(core.transform.position + Vector3.up * .5f + offset,
                        contents.kinds[i], contents.counts[i], contents.durability[i]);
                    contents.counts[i] = 0;
                }
            }
            claimContainers.Remove(core);
            if (activeStorage == core) { activeStorage = null; if (expanded) Toggle(); }
            core.SetActive(false);
            if (Application.isPlaying) Destroy(core);
            else DestroyImmediate(core);
        }
        public void RemoveUnsupportedClaims()
        {
            var builder = GetComponent<HouseBuilder>();
            if (!builder || !saveReady || (SandboxNetwork.RequestedMode == 1 &&
                (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().IsAdmittedHost))) return;
            var unsupported = new HashSet<GameObject>();
            foreach (var core in claimCores)
                if (core && !builder.TryGetClaimFoundation(core.transform.position, out _)) unsupported.Add(core);
            if (unsupported.Count == 0) return;
            if (SandboxNetwork.RequestedMode == 2) return;
            var snapshot = CaptureStationsWithoutClaims(unsupported);
            bool saved = claimSaveOverride != null ? claimSaveOverride(snapshot) : SaveNow(null, snapshot);
            if (!saved) return;
            foreach (var core in unsupported) RemoveClaim(core);
        }
        // A visible claim card refreshes the expensive construction scan twice a second.
        private GameObject claimReadoutCore;
        private float claimReadoutAt;
        private bool claimReadoutAvailable;
        private int claimReadoutPieces;
        private float claimReadoutWood, claimReadoutStone, claimReadoutMetal;

        private bool TryClaimReadout(GameObject core, StorageData stock, out float days)
        {
            float now = Time.unscaledTime;
            if (claimReadoutCore != core || now >= claimReadoutAt || now < claimReadoutAt - .5f)
            {
                claimReadoutCore = core;
                claimReadoutAt = now + .5f;
                var builder = GetComponent<HouseBuilder>();
                claimReadoutAvailable = builder && builder.TryCalculateUpkeep(core.transform.position,
                    out claimReadoutPieces, out claimReadoutWood, out claimReadoutStone, out claimReadoutMetal);
            }
            days = float.PositiveInfinity;
            if (!claimReadoutAvailable) return false;
            if (claimReadoutWood > 0) days = Mathf.Min(days, ContainerCount(stock, ResourceKind.Wood) / claimReadoutWood);
            if (claimReadoutStone > 0) days = Mathf.Min(days, ContainerCount(stock, ResourceKind.Stone) / claimReadoutStone);
            if (claimReadoutMetal > 0) days = Mathf.Min(days, ContainerCount(stock, ResourceKind.Metal) / claimReadoutMetal);
            return true;
        }

        private void DrawClaimStatus()
        {
            if (Event.current.type != EventType.Repaint) return;
            var core = FindClaimTarget();
            if (!core || !claimContainers.TryGetValue(core, out var stock) ||
                !TryClaimReadout(core, stock, out float days)) return;
            Rect rect = GameplayHudLayout.Current.ClaimStatus;
            IslandArt.DrawStill(rect, ArtSurface.StationPanel);
            StationArtwork.Heading(StationArtwork.Region(rect, .025f, .035f, .95f, .31f),
                $"Сердце: {claimHealth[core]}/250  •  Элементов: {claimReadoutPieces}", "claim", IslandTheme.Accent);
            StationArtwork.Progress(StationArtwork.Region(rect, .06f, .40f, .88f, .09f),
                claimHealth[core] / 250f, claimHealth[core] <= 63, false, Time.unscaledTime);
            GameplayHud.Label(StationArtwork.Region(rect, .025f, .52f, .95f, .20f),
                $"В сутки: {claimReadoutWood:F1} Д / {claimReadoutStone:F1} К / {claimReadoutMetal:F1} М",
                rect.height * .19f, IslandTheme.MutedText);
            GameplayHud.Label(StationArtwork.Region(rect, .025f, .75f, .95f, .21f),
                float.IsPositiveInfinity(days) ? "Содержание обеспечено" : $"Запас: {days * 24f:F1} ч",
                rect.height * .20f, days <= 1f ? CraftArtwork.Missing : CraftArtwork.Ready, emphasis: true);
        }
        private static readonly Vector3 ClaimSize = new Vector3(.45f, .30f, .35f);
        private GameObject CreateClaimVisual()
        {
            var root = new GameObject("Сердце убежища");
            if (ItemVisuals.Attach(root.transform, ResourceKind.ClaimCore,
                new Bounds(Vector3.up * .15f, ClaimSize), false)) return root;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up * .15f;
            body.transform.localScale = ClaimSize;
            body.GetComponent<Collider>().enabled = false;
            body.GetComponent<Renderer>().material.color = new Color(.36f,.22f,.12f);
            return root;
        }
        internal GameObject CreateStationVisual(ResourceKind kind)
        {
            if (kind == ResourceKind.Furnace) return CreateFurnaceVisual();
            if (kind == ResourceKind.ClaimCore) return CreateClaimVisual();
            if (kind == ResourceKind.WoodenStorage) return CreateStorageVisual();
            // An artist override must also replace serialized LODs in an existing generated scene.
            var replacement = Resources.Load<GameObject>("Island39/Overrides/" + ItemCatalog.Get(kind).Id);
            var models = replacement ? null : StationModels(kind);
            bool useLod = models != null && models.Length == StationLodThresholds.Length &&
                !System.Array.Exists(models, item => !item);
            if (!useLod)
            {
                var legacyModel = replacement ? replacement : StationModel(kind);
                if (!legacyModel) return null;
                models = new[] { legacyModel };
            }
            var root = new GameObject(ItemCatalog.Get(kind).Name);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var lods = new LOD[models.Length];
            var allRenderers = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < models.Length; i++)
            {
                var model = Instantiate(models[i], visual, false);
                model.name = $"LOD{i}";
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) { Destroy(root); return null; }
                allRenderers.AddRange(renderers);
                lods[i] = new LOD(useLod ? StationLodThresholds[i] : .01f, renderers);
            }
            var bounds = allRenderers[0].bounds;
            foreach (var renderer in allRenderers) bounds.Encapsulate(renderer.bounds);
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (size < .001f) { Destroy(root); return null; }
            float scale = 1.3f / size;
            visual.localScale = Vector3.one * scale;
            visual.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
            if (useLod)
            {
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
            }
            return root;
        }
        private void ClearStationGhost()
        {
            if (stationGhost) { stationGhost.SetActive(false); Destroy(stationGhost); }
            stationGhost = null;
            stationValid = false;
        }
        private void RefreshStationGhost()
        {
            var builder = GetComponent<HouseBuilder>();
            if (expanded || !StationSelected || (builder && builder.Active))
            { ClearStationGhost(); return; }
            var kind = Equipped.Value;
            if (!stationGhost || ghostKind != kind)
            {
                ClearStationGhost();
                stationGhost = CreateStationVisual(kind);
                ghostKind = kind;
                if (!stationGhost) { stationStatus = "Модель не найдена"; return; }
                var renderers = stationGhost.GetComponentsInChildren<Renderer>();
                ghostLocalBounds = renderers[0].bounds;
                foreach (var renderer in renderers) ghostLocalBounds.Encapsulate(renderer.bounds);
                if (!stationGhostMaterial)
                {
                    stationGhostMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    stationGhostMaterial.SetFloat("_Surface", 1);
                    stationGhostMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    stationGhostMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    stationGhostMaterial.SetFloat("_ZWrite", 0);
                    stationGhostMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    stationGhostMaterial.renderQueue = 3000;
                }
                foreach (var renderer in renderers)
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = stationGhostMaterial;
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            var camera = GetComponentInChildren<Camera>();
            stationValid = false;
            if (!camera) { stationGhost.SetActive(false); return; }
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            var hits = Physics.RaycastAll(ray, 5f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (x,y) => x.distance.CompareTo(y.distance));
            RaycastHit hit = default;
            bool found = false;
            foreach (var candidate in hits)
            {
                if (candidate.collider.transform.IsChildOf(transform)) continue;
                hit = candidate; found = true; break;
            }
            stationGhost.SetActive(true);
            var position = found ? hit.point : ray.GetPoint(3f);
            var rotation = Quaternion.Euler(0, stationYaw, 0);
            bool snapped=stationMagnet&&found&&hit.normal.y>=.8f&&builder&&builder.SnapStationToWall(ref position,ref rotation,ghostLocalBounds);
            stationGhost.transform.SetPositionAndRotation(position, rotation);
            var delta = position - transform.position; delta.y = 0;
            stationStatus = !found ? "Наведитесь на землю" : hit.normal.y < .8f ? "Неровная поверхность" :
                delta.sqrMagnitude < 2.25f ? "Слишком близко" : "";
            if (stationStatus == "" && !CanBuildAt(position)) stationStatus = "Нет права строительства";
            if (stationStatus == "" && kind == ResourceKind.ClaimCore)
            {
                if (SandboxNetwork.RequestedMode == 2 && (!HostSupportsClaimPlacement || ClaimPlayer == null))
                    stationStatus = HostSupportsClaimPlacement ? "Ожидание проверки ключа" : "Хост не поддерживает сердце дома";
                else stationStatus = ClaimSiteError(builder, position);
            }
            if (stationStatus == "")
            {
                var half = ghostLocalBounds.extents;
                half.x += snapped?.005f:.08f; half.z += snapped?.005f:.08f;
                half.y = Mathf.Max(.01f, half.y - .06f);
                var center = position + rotation * ghostLocalBounds.center + Vector3.up * .06f;
                Physics.SyncTransforms();
                if (Physics.CheckBox(center, half, rotation, ~0, QueryTriggerInteraction.Ignore))
                    stationStatus = "Место занято";
            }
            stationValid = stationStatus == "";
            if (stationValid) stationStatus = snapped?"Привязано к стене":"Можно установить";
            stationGhostMaterial.SetColor("_BaseColor", stationValid ? new Color(.15f,1f,.2f,.45f) : new Color(1f,.15f,.1f,.45f));
        }
        private string ClaimSiteError(HouseBuilder builder, Vector3 position)
        {
            if (!builder || !builder.TryGetClaimFoundation(position, out var foundation)) return "Нужен фундамент";
            foreach (var core in claimCores)
                if (core && builder.TryGetClaimFoundation(core.transform.position, out var existing) &&
                    builder.ConnectedFoundations(foundation, existing)) return "В доме уже есть сердце";
            return "";
        }

        private void RegisterClaim(GameObject root, string owner)
        {
            claimCores.Add(root);
            claimHealth.Add(root, 250);
            claimAccess.Add(root, new ClaimAccess { owner = owner });
            claimStocks.Add(root, new ClaimStock());
            claimContainers.Add(root, new StorageData(20));
        }

        internal bool HasClaimNear(Vector3 position, float radius)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0 ||
                float.IsNaN(position.x) || float.IsInfinity(position.x) ||
                float.IsNaN(position.y) || float.IsInfinity(position.y) ||
                float.IsNaN(position.z) || float.IsInfinity(position.z)) return true;
            float radiusSquared = radius * radius;
            foreach (var core in claimCores)
            {
                if (!core) continue;
                var delta = core.transform.position - position;
                if (float.IsNaN(delta.sqrMagnitude) || float.IsInfinity(delta.sqrMagnitude) ||
                    delta.sqrMagnitude < radiusSquared) return true;
            }
            return false;
        }

        private void PlaceStation()
        {
            RefreshStationGhost();
            if (!stationValid || !stationGhost) return;
            if (Equipped.Value == ResourceKind.ClaimCore && SandboxNetwork.RequestedMode == 2)
            {
                var network = GetComponent<SandboxNetwork>();
                bool sent = network && network.RequestClaimPlacement(stationGhost.transform.position,
                    stationGhost.transform.eulerAngles.y, selected);
                inventoryMessage = sent ? "Сердце зарезервировано" : "Не удалось создать резерв сердца";
                lockNoticeUntil = Time.unscaledTime + 3f;
                if (sent) ClearStationGhost();
                return;
            }
            var root = CreateStationVisual(Equipped.Value);
            if (!root) return;
            root.transform.SetPositionAndRotation(stationGhost.transform.position, stationGhost.transform.rotation);
            var box = root.AddComponent<BoxCollider>();
            box.center = ghostLocalBounds.center;
            box.size = ghostLocalBounds.size;
            var kind = Equipped.Value;
            if (kind == ResourceKind.ClaimCore) RegisterClaim(root, ClaimPlayer);
            else if (kind == ResourceKind.WoodenStorage) storages.Add(root, new StorageData());
            else if (kind == ResourceKind.Furnace) { furnaces.Add(root); furnaceStates.Add(root, new FurnaceState()); }
            else (kind == ResourceKind.ResearchTable ? researchStations : forgeStations).Add(root);
            int oldCount = counts[selected];
            counts[selected]--;
            if (!PersistBuildingInventory())
            {
                counts[selected] = oldCount;
                ForgetStation(root, kind);
                Destroy(root);
                inventoryMessage = "Не удалось сохранить установку станции";
                return;
            }
            ClearStationGhost();
        }
        private void ForgetStation(GameObject root, ResourceKind kind)
        {
            if (kind == ResourceKind.ClaimCore)
            {
                claimCores.Remove(root);
                claimHealth.Remove(root);
                claimAccess.Remove(root);
                claimStocks.Remove(root);
                claimContainers.Remove(root);
                locks.Remove(root);
            }
            else if (kind == ResourceKind.WoodenStorage) storages.Remove(root);
            else if (kind == ResourceKind.Furnace)
            {
                furnaces.Remove(root);
                furnaceStates.Remove(root);
            }
            else
            {
                researchStations.Remove(root);
                forgeStations.Remove(root);
            }
        }
        private void OnDestroy()
        {
            ClearStationGhost();
            if (stationGhostMaterial) Destroy(stationGhostMaterial);
            if (soloMapTexture) Destroy(soloMapTexture);
        }
        private readonly HashSet<ResourceKind> learnedRecipes = new HashSet<ResourceKind>();
        private readonly List<GameObject> furnaces = new List<GameObject>();
        [System.Serializable]
        private sealed class FurnaceState
        {
            public StorageData storage = new StorageData(4);
            public float remaining;
            public bool running;
            public bool enabled = true;
        }
        private readonly Dictionary<GameObject, FurnaceState> furnaceStates = new Dictionary<GameObject, FurnaceState>();
        private static readonly ResourceKind[] FurnaceKinds = { ResourceKind.IronOre, ResourceKind.Wood, ResourceKind.Metal, ResourceKind.Charcoal };
        private static int FurnaceSlot(ResourceKind kind) => kind == ResourceKind.IronOre || kind == ResourceKind.Berries ? 0 :
            kind == ResourceKind.Wood ? 1 : kind == ResourceKind.Metal || kind == ResourceKind.CookedBerries ? 2 :
            kind == ResourceKind.Charcoal ? 3 : -1;
        private static bool FurnaceKindFits(int slot, ResourceKind kind) =>
            slot == 0 ? kind == ResourceKind.IronOre || kind == ResourceKind.Berries :
            slot == 1 ? kind == ResourceKind.Wood :
            slot == 2 ? kind == ResourceKind.Metal || kind == ResourceKind.CookedBerries :
            slot == 3 && kind == ResourceKind.Charcoal;
        private float smeltRemaining;
        private bool smelting;
        private Rect SmeltRect => new Rect(Screen.width*.68f, Screen.height*.70f, Cell*2.6f, Cell*.9f);
        private GameObject CreateFurnaceVisual()
        {
            var root = new GameObject("Печь");
            if (ItemVisuals.Attach(root.transform, ResourceKind.Furnace,
                new Bounds(Vector3.up * .5f, new Vector3(.9f, 1f, .9f)), false)) return root;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up*.5f;
            body.transform.localScale = new Vector3(.9f,.5f,.9f);
            body.GetComponent<Collider>().enabled = false;
            body.GetComponent<Renderer>().material.color = new Color(.32f,.30f,.28f);
            return root;
        }
        private void StartSmelt()
        {
            var root = FindStorage();
            if (root && furnaceStates.ContainsKey(root)) OpenStorage(root);
        }
        private void TickSmelt(float elapsed, float now, System.Func<bool> persist = null)
        {
            // Guests receive furnace snapshots. A host must have a live, admitted world.
            if (SandboxNetwork.RequestedMode == 2 || !LocalWorldReady) return;
            // Finish any batch paid for by a previous version.
            if (smelting)
            {
                smeltRemaining = Mathf.Max(0, smeltRemaining - elapsed);
                if (smeltRemaining <= 0)
                {
                    int empty = 0;
                    for (int i=0;i<Capacity;i++) if (counts[i]==0) empty++;
                    int metalSpace = FreeFor(ResourceKind.Metal)-empty*Limit(ResourceKind.Metal);
                    int coalSpace = FreeFor(ResourceKind.Charcoal)-empty*Limit(ResourceKind.Charcoal);
                    if (FreeFor(ResourceKind.Metal)>=5 && FreeFor(ResourceKind.Charcoal)>=2 &&
                        (metalSpace<5?1:0)+(coalSpace<2?1:0)<=empty)
                        CompleteLegacySmelt();
                }
            }
            TickFurnaces(elapsed, now, persist);
        }

        private bool CompleteLegacySmelt()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            bool oldSmelting = smelting;
            float oldRemaining = smeltRemaining;
            Add(ResourceKind.Metal, 5);
            Add(ResourceKind.Charcoal, 2);
            smelting = false;
            smeltRemaining = 0;
            bool saved;
#if UNITY_EDITOR
            saved = consumableSaveOverride != null ? consumableSaveOverride() : SaveNow();
#else
            saved = SaveNow();
#endif
            if (saved) return true;
            oldKinds.CopyTo(kinds, 0);
            oldCounts.CopyTo(counts, 0);
            oldWear.CopyTo(durability, 0);
            smelting = oldSmelting;
            smeltRemaining = oldRemaining;
            inventoryMessage = "Не удалось сохранить результат плавки";
            return false;
        }

#if UNITY_EDITOR
        internal void CheckLegacySmeltSave()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            bool oldSmelting = smelting;
            float oldRemaining = smeltRemaining;
            int oldSelected = selected;
            try
            {
                System.Array.Clear(kinds, 0, kinds.Length);
                System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length);
                kinds[0] = ResourceKind.Wood;
                counts[0] = 3;
                selected = 0;
                smelting = true;
                smeltRemaining = 0;
                consumableSaveOverride = () => false;
                if (CompleteLegacySmelt() || Count(ResourceKind.Wood) != 3 || Count(ResourceKind.Metal) != 0 ||
                    Count(ResourceKind.Charcoal) != 0 || !smelting || smeltRemaining != 0)
                    throw new System.InvalidOperationException("Отказ записи потерял оплаченный результат плавки");
                consumableSaveOverride = () => true;
                if (!CompleteLegacySmelt() || Count(ResourceKind.Wood) != 3 || Count(ResourceKind.Metal) != 5 ||
                    Count(ResourceKind.Charcoal) != 2 || smelting || smeltRemaining != 0)
                    throw new System.InvalidOperationException("Повтор плавки не зафиксировал один результат");
            }
            finally
            {
                consumableSaveOverride = null;
                oldKinds.CopyTo(kinds, 0);
                oldCounts.CopyTo(counts, 0);
                oldWear.CopyTo(durability, 0);
                smelting = oldSmelting;
                smeltRemaining = oldRemaining;
                selected = oldSelected;
            }
        }
#endif

        private readonly List<(GameObject root, FurnaceState before, FurnaceState after)> furnaceChanges = new();
        private float retryFurnacesAt;

        private void TickFurnaces(float elapsed, float now, System.Func<bool> persist = null)
        {
            // Countdown is continuous. Only a paid start or a completed batch needs a commit.
            foreach (var pair in furnaceStates)
            {
                if (!pair.Key) continue;
                var state = pair.Value;
                if (state.running)
                {
                    state.remaining = Mathf.Max(0, state.remaining - elapsed);
                    if (state.remaining > 0) continue;
                }
                if (now < retryFurnacesAt) continue;
                var slots = state.storage;
                bool fueled = state.enabled && slots.counts[0] >= 10 && slots.counts[1] >= 5;
                if (!state.running && !fueled) continue;
                bool cooking = slots.kinds[0] == ResourceKind.Berries;
                ResourceKind outputKind = cooking ? ResourceKind.CookedBerries : ResourceKind.Metal;
                int outputRoom = slots.counts[2] == 0 || slots.kinds[2] == outputKind
                    ? Limit(outputKind) - slots.counts[2] : 0;
                int coalRoom = Limit(ResourceKind.Charcoal) - slots.counts[3];
                if (outputRoom < 5 || coalRoom < 2) continue;
                bool finish = state.running;
                bool start = fueled &&
                    (!finish || (outputRoom >= 10 && coalRoom >= 4));
                if (!finish && !start) continue;

                var next = new FurnaceState { enabled = state.enabled, running = start, remaining = start ? 30f : 0f };
                var data = next.storage;
                slots.kinds.CopyTo(data.kinds, 0);
                slots.counts.CopyTo(data.counts, 0);
                slots.durability.CopyTo(data.durability, 0);
                if (finish)
                {
                    data.kinds[2] = outputKind;
                    data.counts[2] += 5;
                    data.kinds[3] = ResourceKind.Charcoal;
                    data.counts[3] += 2;
                }
                if (start)
                {
                    data.counts[0] -= 10;
                    data.counts[1] -= 5;
                }
                furnaceChanges.Add((pair.Key, state, next));
            }
            if (furnaceChanges.Count == 0) return;

            bool saved = false;
            try
            {
                foreach (var change in furnaceChanges) furnaceStates[change.root] = change.after;
                saved = persist == null ? SaveNow() : persist();
            }
            finally
            {
                if (!saved)
                {
                    foreach (var change in furnaceChanges) furnaceStates[change.root] = change.before;
                    retryFurnacesAt = now + 1f;
                }
                furnaceChanges.Clear();
            }
        }

#if UNITY_EDITOR
        internal void CheckFurnaceSave()
        {
            var first = new GameObject("Проверка загрузки");
            var second = new GameObject("Проверка выпуска");
            second.transform.position = Vector3.right;
            float previousRetry = retryFurnacesAt;
            try
            {
                retryFurnacesAt = 0;
                var idle = new FurnaceState();
                idle.storage.kinds[0] = ResourceKind.IronOre;
                idle.storage.kinds[1] = ResourceKind.Wood;
                idle.storage.counts[0] = 20;
                idle.storage.counts[1] = 10;
                var paid = new FurnaceState { running = true, enabled = false };
                furnaceStates.Add(first, idle);
                furnaceStates.Add(second, paid);
                string before = NetworkStations();
                int writes = 0;
                bool Persist()
                {
                    writes++;
                    var load = furnaceStates[first];
                    var output = furnaceStates[second];
                    if (!load.running || load.remaining != 30 || load.storage.counts[0] != 10 ||
                        load.storage.counts[1] != 5 || output.running || output.storage.counts[2] != 5 ||
                        output.storage.counts[3] != 2 || NetworkStations() == before)
                        throw new System.InvalidOperationException("Неверный снимок плавки");
                    return writes == 2;
                }
                TickFurnaces(0, 0, Persist);
                TickFurnaces(.5f, .5f, Persist);
                if (writes != 1 || NetworkStations() != before || furnaceStates[first] != idle ||
                    furnaceStates[second] != paid)
                    throw new System.InvalidOperationException("Не выполнен откат плавки");
                TickFurnaces(.5f, 1, Persist);
                TickFurnaces(1, 2, Persist);
                if (writes != 2 || furnaceStates[first].remaining != 29 || furnaceStates[second].running ||
                    furnaceStates[second].storage.counts[2] != 5)
                    throw new System.InvalidOperationException("Ошибка повтора плавки");

                TickFurnaces(29, 31, () => false);
                var waiting = furnaceStates[first];
                if (!waiting.running || waiting.remaining != 0 || waiting.storage.counts[2] != 0 ||
                    waiting.storage.counts[0] != 10)
                    throw new System.InvalidOperationException("Потеря оплаченной плавки");
                TickFurnaces(1, 32, () => true);
                var restarted = furnaceStates[first];
                if (!restarted.running || restarted.remaining != 30 || restarted.storage.counts[0] != 0 ||
                    restarted.storage.counts[1] != 0 || restarted.storage.counts[2] != 5 || restarted.storage.counts[3] != 2)
                    throw new System.InvalidOperationException("Ошибка непрерывной плавки");

                var cookRoot = new GameObject("Проверка запекания ягод");
                try
                {
                    var cooking = new FurnaceState();
                    cooking.storage.kinds[0] = ResourceKind.Berries;
                    cooking.storage.kinds[1] = ResourceKind.Wood;
                    cooking.storage.kinds[2] = ResourceKind.Metal;
                    cooking.storage.kinds[3] = ResourceKind.Charcoal;
                    cooking.storage.counts[0] = 10;
                    cooking.storage.counts[1] = 5;
                    furnaceStates.Add(cookRoot, cooking);
                    retryFurnacesAt = 0;
                    TickFurnaces(0, 40, () => false);
                    if (furnaceStates[cookRoot] != cooking || !cooking.enabled || cooking.running ||
                        cooking.storage.counts[0] != 10 || cooking.storage.counts[1] != 5)
                        throw new System.InvalidOperationException("Отказ записи запекания потерял сырьё");
                    TickFurnaces(0, 42, () => true);
                    if (!furnaceStates[cookRoot].running || furnaceStates[cookRoot].storage.counts[0] != 0 ||
                        furnaceStates[cookRoot].storage.counts[1] != 0)
                        throw new System.InvalidOperationException("Запуск печи не списал сырьё для еды");
                    var paidSnapshot = JsonUtility.FromJson<FurnaceState>(JsonUtility.ToJson(furnaceStates[cookRoot]));
                    ValidateStoredSlots(paidSnapshot.storage, 4, FurnaceKinds, "проверка оплаченного запекания", paidSnapshot.running);
                    if (paidSnapshot.storage.kinds[0] != ResourceKind.Berries || !paidSnapshot.running)
                        throw new System.InvalidOperationException("Сохранение потеряло вид оплаченной партии еды");
                    TickFurnaces(30, 73, () => true);
                    var cooked = furnaceStates[cookRoot];
                    if (cooked.running || cooked.storage.kinds[2] != ResourceKind.CookedBerries ||
                        cooked.storage.counts[2] != 5 || cooked.storage.counts[3] != 2)
                        throw new System.InvalidOperationException("Печь не сохранила приготовленную еду");
                }
                finally
                {
                    furnaceStates.Remove(cookRoot);
                    DestroyImmediate(cookRoot);
                }
            }
            finally
            {
                retryFurnacesAt = previousRetry;
                furnaceStates.Remove(first);
                furnaceStates.Remove(second);
                DestroyImmediate(first);
                DestroyImmediate(second);
            }
        }
#endif
        private readonly List<GameObject> researchStations = new List<GameObject>();
        private readonly List<GameObject> forgeStations = new List<GameObject>();
        private bool NearStation(List<GameObject> stations)
        {
            foreach (var station in stations)
                if (station && (station.transform.position - transform.position).sqrMagnitude <= 9f) return true;
            return false;
        }
        private bool IsLearned(CraftRecipe recipe) => SandboxNetwork.CreativeMode || !recipe.RequiresResearch || learnedRecipes.Contains(recipe.Output);
        private bool CanUseForge => SandboxNetwork.CreativeMode || NearStation(forgeStations);
        private bool Research(CraftRecipe recipe)
        {
            if (!researchOpen || !NearStation(researchStations)) { inventoryMessage = "Подойдите к исследовательскому столу"; return false; }
            if (IsLearned(recipe)) return true;
            const int wood = 50, stone = 25;
            if (Count(ResourceKind.Wood) < wood || Count(ResourceKind.Stone) < stone)
            { inventoryMessage = "Для исследования нужно 50 дерева и 25 камня"; return false; }
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            Remove(ResourceKind.Wood, wood);
            Remove(ResourceKind.Stone, stone);
            learnedRecipes.Add(recipe.Output);
            bool saved;
#if UNITY_EDITOR
            saved = researchSaveOverride != null ? researchSaveOverride() : SaveNow();
#else
            saved = SaveNow();
#endif
            if (!saved)
            {
                oldKinds.CopyTo(kinds, 0);
                oldCounts.CopyTo(counts, 0);
                oldWear.CopyTo(durability, 0);
                learnedRecipes.Remove(recipe.Output);
                inventoryMessage = "Не удалось сохранить исследование";
                return false;
            }
            inventoryMessage = "Рецепт изучен";
            return true;
        }
#if UNITY_EDITOR
        internal void CheckResearchSave()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldLearned = new List<ResourceKind>(learnedRecipes);
            var oldStations = new List<GameObject>(researchStations);
            bool oldOpen = researchOpen;
            bool oldReady = saveReady;
            var station = new GameObject("Проверка исследовательского стола");
            try
            {
                System.Array.Clear(kinds, 0, Capacity);
                System.Array.Clear(counts, 0, Capacity);
                System.Array.Clear(durability, 0, Capacity);
                learnedRecipes.Clear(); researchStations.Clear(); researchStations.Add(station);
                station.transform.position = transform.position;
                kinds[0] = ResourceKind.Wood; counts[0] = 50;
                kinds[1] = ResourceKind.Stone; counts[1] = 25;
                researchOpen = true; saveReady = true;
                var recipe = RecipeCatalog.Get(ResourceKind.StonePickaxe);
                station.transform.position = transform.position + Vector3.right * 4f;
                if (Research(recipe) || counts[0] != 50 || counts[1] != 25 || learnedRecipes.Contains(recipe.Output))
                    throw new System.InvalidOperationException("Исследование разрешено вне радиуса стола");
                station.transform.position = transform.position;
                researchSaveOverride = () => false;
                if (Research(recipe) || counts[0] != 50 || counts[1] != 25 || learnedRecipes.Contains(recipe.Output))
                    throw new System.InvalidOperationException("Отказ записи исследования не откатил материалы и рецепт");
                researchSaveOverride = () => true;
                if (!Research(recipe) || counts[0] != 0 || counts[1] != 0 || !learnedRecipes.Contains(recipe.Output))
                    throw new System.InvalidOperationException("Повтор исследования не сохранил расход и рецепт");
            }
            finally
            {
                researchSaveOverride = null;
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                learnedRecipes.Clear(); foreach (var kind in oldLearned) learnedRecipes.Add(kind);
                researchStations.Clear(); researchStations.AddRange(oldStations);
                researchOpen = oldOpen; saveReady = oldReady;
                DestroyImmediate(station);
            }
        }
#endif
        private int craftPage;
        private bool craftOpen;
        private Rect CraftToggleRect => GameplayHudLayout.Current.Tab(HudTab.Craft);
        private void ToggleCraft()
        {
            CancelInventoryPointer();
            CloseInventoryKeyboard();
            ClearCraftJobSelection();
            grantOpen = false;
            researchOpen = false;
            if (expanded && craftOpen) { Toggle(); return; }
            if (!expanded) Toggle();
            activeStorage = null;
            moveFrom = -1;
            inventoryMessage = "";
            craftOpen = true;
        }
        private static readonly ResourceKind[] AllCraftItems = {
            ResourceKind.StoneAxe, ResourceKind.StonePickaxe,
            ResourceKind.ResearchTable, ResourceKind.WeaponForge,
            ResourceKind.BuildingHammer, ResourceKind.WoodenStorage,
            ResourceKind.Cleaver, ResourceKind.Cudgel, ResourceKind.Harpoon,
            ResourceKind.WoodenSpear, ResourceKind.ClaimCore, ResourceKind.Lockpick, ResourceKind.Furnace, ResourceKind.Bandage, ResourceKind.SleepingBag, ResourceKind.RaidGrenade, ResourceKind.RaidCharge
        };
        private static readonly string[] CraftCategories = { "Все", "Инструменты", "Оружие", "Станции", "Хранение", "Защита", "Снаряжение" };
        private static readonly ResourceKind[][] CategoryItems = {
            AllCraftItems,
            new[] { ResourceKind.StoneAxe, ResourceKind.StonePickaxe, ResourceKind.BuildingHammer },
            new[] { ResourceKind.WoodenSpear, ResourceKind.Cleaver, ResourceKind.Cudgel, ResourceKind.Harpoon, ResourceKind.RaidGrenade, ResourceKind.RaidCharge },
            new[] { ResourceKind.ResearchTable, ResourceKind.WeaponForge, ResourceKind.Furnace },
            new[] { ResourceKind.WoodenStorage },
            new[] { ResourceKind.ClaimCore, ResourceKind.Lockpick, ResourceKind.Bandage, ResourceKind.SleepingBag }
        };
        private int craftCategory;
        private string craftSearch = "";
        private string cachedCraftSearch;
        private int cachedCraftCategory = -1;
        private ResourceKind[] cachedCraftItems = AllCraftItems;
        private ResourceKind[] CraftItems => GetCraftItems(craftCategory, craftSearch);
        private int CraftPages => Mathf.Max(1, (CraftItems.Length + RecipesPerPage - 1) / RecipesPerPage);
        private void SelectCraftCategory(int i)
        {
            craftCategory = i;
            craftPage = 0;
            craftSelection = 0;
            craftQuantity = 1;
            gearPage = 0;
            gearSelection = 0;
        }
        private static ResourceKind[] FilterCraftItems(int category, string query)
        {
            var source = CategoryItems[Mathf.Clamp(category, 0, CategoryItems.Length - 1)];
            string normalized = (query ?? "").Trim();
            if (normalized.Length == 0) return source;
            var matches = new List<ResourceKind>(source.Length);
            foreach (var kind in source)
                if (ItemCatalog.Get(kind).Name.IndexOf(normalized, System.StringComparison.CurrentCultureIgnoreCase) >= 0)
                    matches.Add(kind);
            return matches.ToArray();
        }
        private ResourceKind[] GetCraftItems(int category, string query)
        {
            string normalized = (query ?? "").Trim();
            if (cachedCraftCategory != category || cachedCraftSearch != normalized)
            {
                cachedCraftCategory = category;
                cachedCraftSearch = normalized;
                cachedCraftItems = FilterCraftItems(category, normalized);
                craftSelection = 0;
                craftPage = 0;
                craftQuantity = 1;
            }
            return cachedCraftItems;
        }
#if UNITY_EDITOR
        internal static void CheckCraftSearch()
        {
            var all = FilterCraftItems(0, "");
            var weapon = FilterCraftItems(1, "Топор");
            var insensitive = FilterCraftItems(0, "бИНТ");
            var absent = FilterCraftItems(0, "нет такого рецепта");
            if (all.Length != AllCraftItems.Length || weapon.Length != 1 || weapon[0] != ResourceKind.StoneAxe ||
                insensitive.Length != 1 || insensitive[0] != ResourceKind.Bandage || absent.Length != 0 ||
                FilterCraftItems(2, "граната").Length != 1 ||
                FilterCraftItems(2, "заряд").Length != 1 || FilterCraftItems(99, "").Length != AllCraftItems.Length)
                throw new System.InvalidOperationException("Проверка поиска рецептов крафта");
        }
#endif
        private void Awake()
        {
            if (SandboxNetwork.Dedicated)
            {
                if (!SandboxNetwork.ServerPrepared)
                {
                    Debug.LogError("Не настроено отдельное хранилище сервера или обязательный допуск.");
                    enabled = false;
                    Application.Quit(78);
                    return;
                }
                // A headless game has no controller or gatherer to create these services.
                if (!GetComponent<SandboxNetwork>()) gameObject.AddComponent<SandboxNetwork>();
                if (!GetComponent<HouseBuilder>()) gameObject.AddComponent<HouseBuilder>();
                if (!GetComponent<DropPersistence>()) gameObject.AddComponent<DropPersistence>();
                if (!GetComponent<ResourcePersistence>()) gameObject.AddComponent<ResourcePersistence>();
                if (!GetComponent<IslandAtmosphere>()) gameObject.AddComponent<IslandAtmosphere>();
                if (!GetComponent<SurvivalVitals>()) gameObject.AddComponent<SurvivalVitals>();
            }
            InitializeSave();
        }
        public void GrantStarterTool() { if (Count(ResourceKind.StoneAxe) == 0) Add(ResourceKind.StoneAxe, 1); }
        public bool IsOpen => expanded;
        public ResourceKind? Equipped => counts[selected] > 0 ? kinds[selected] : (ResourceKind?)null;
        public GearKind? GetEquipped(EquipSlot slot) =>
            System.Enum.IsDefined(typeof(EquipSlot), slot) ? equippedGear[(int)slot] : null;
        public int ArmorRating => GearCatalog.ArmorRatingOf(equippedGear);
        public int BackpackBonus
        {
            get
            {
                var pack = equippedGear[(int)EquipSlot.Backpack];
                return pack.HasValue ? GearCatalog.Get(pack.Value).BackpackBonus : 0;
            }
        }
        public float ReduceIncomingDamage(float damage) => Mathf.Max(0f, damage - ArmorRating);
        public bool EquipGear(GearKind kind)
        {
            if (!saveReady || !System.Enum.IsDefined(typeof(GearKind), kind)) return false;
            var definition = GearCatalog.Get(kind);
            int slot = (int)definition.Slot;
            var previous = equippedGear[slot];
            equippedGear[slot] = kind;
            if (PersistEquipment())
            {
                inventoryMessage = definition.Name + " надета";
                return true;
            }
            equippedGear[slot] = previous;
            inventoryMessage = "Не удалось сохранить экипировку";
            return false;
        }
        public bool UnequipGear(EquipSlot slot)
        {
            if (!saveReady || !System.Enum.IsDefined(typeof(EquipSlot), slot)) return false;
            int index = (int)slot;
            if (!equippedGear[index].HasValue) return false;
            var previous = equippedGear[index];
            equippedGear[index] = null;
            if (PersistEquipment())
            {
                inventoryMessage = GearCatalog.Get(previous.Value).Name + " снята";
                return true;
            }
            equippedGear[index] = previous;
            inventoryMessage = "Не удалось сохранить экипировку";
            return false;
        }
        private bool PersistEquipment()
        {
#if UNITY_EDITOR
            if (equipSaveOverride != null) return equipSaveOverride();
#endif
            return SaveNow();
        }
#if UNITY_EDITOR
        internal void CheckEquipmentConservation()
        {
            var previous = (GearKind?[])equippedGear.Clone();
            bool ready = saveReady;
            int mode = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                System.Array.Clear(equippedGear, 0, equippedGear.Length);

                equipSaveOverride = () => false;
                if (EquipGear(GearKind.ClothJacket) || equippedGear[(int)EquipSlot.Body].HasValue)
                    throw new System.InvalidOperationException("Отказ записи экипировки изменил слот");
                equipSaveOverride = () => true;
                if (!EquipGear(GearKind.ClothJacket) || equippedGear[(int)EquipSlot.Body] != GearKind.ClothJacket)
                    throw new System.InvalidOperationException("Экипировка не сохранилась");
                if (!EquipGear(GearKind.ClothCap) || !EquipGear(GearKind.ClothPants) || !EquipGear(GearKind.ClothBoots))
                    throw new System.InvalidOperationException("Не удалось надеть комплект брони");
                if (ArmorRating != 11 || BackpackBonus != 0)
                    throw new System.InvalidOperationException("Неверный суммарный показатель брони");
                if (!EquipGear(GearKind.HikingPack) || BackpackBonus != 24 || ArmorRating != 11)
                    throw new System.InvalidOperationException("Рюкзак не дал бонус вместимости");
                if (!EquipGear(GearKind.SmallPack) || BackpackBonus != 6 || equippedGear[(int)EquipSlot.Backpack] != GearKind.SmallPack)
                    throw new System.InvalidOperationException("Замена рюкзака не обновила бонус");

                equipSaveOverride = () => false;
                if (UnequipGear(EquipSlot.Head) || !equippedGear[(int)EquipSlot.Head].HasValue)
                    throw new System.InvalidOperationException("Отказ записи снятия изменил слот");
                equipSaveOverride = () => true;
                if (!UnequipGear(EquipSlot.Head) || equippedGear[(int)EquipSlot.Head].HasValue || ArmorRating != 9)
                    throw new System.InvalidOperationException("Снятие брони не сохранилось");

                if (!EquipGear(GearKind.ClothCap) || ArmorRating != 11)
                    throw new System.InvalidOperationException("Возврат брони не восстановил показатель");
                if (Mathf.Abs(ReduceIncomingDamage(15f) - 4f) > .001f ||
                    Mathf.Abs(ReduceIncomingDamage(3f)) > .001f ||
                    Mathf.Abs(ReduceIncomingDamage(0f)) > .001f)
                    throw new System.InvalidOperationException("Неверное снижение входящего урона");

                var data = new SaveData { equippedGear = new int[GearCatalog.SlotCount] };
                for (int i = 0; i < GearCatalog.SlotCount; i++)
                    data.equippedGear[i] = equippedGear[i].HasValue ? (int)equippedGear[i].Value : -1;
                var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
                if (restored.equippedGear == null || restored.equippedGear.Length != GearCatalog.SlotCount ||
                    restored.equippedGear[(int)EquipSlot.Body] != (int)GearKind.ClothJacket ||
                    restored.equippedGear[(int)EquipSlot.Backpack] != (int)GearKind.SmallPack)
                    throw new System.InvalidOperationException("Экипировка не сохраняется в формате профиля");
            }
            finally
            {
                equipSaveOverride = null;
                System.Array.Copy(previous, equippedGear, previous.Length);
                saveReady = ready;
                SandboxNetwork.RequestedMode = mode;
            }
        }
        internal void CheckGearCrafting()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldGear = (GearKind?[])equippedGear.Clone();
            var oldForgeStations = new List<GameObject>(forgeStations);
            bool ready = saveReady;
            int mode = SandboxNetwork.RequestedMode;
            var forge = new GameObject("Проверка кузницы снаряжения");
            try
            {
                System.Array.Clear(kinds, 0, kinds.Length);
                System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length);
                System.Array.Clear(equippedGear, 0, equippedGear.Length);
                forgeStations.Clear();
                saveReady = true;
                SandboxNetwork.RequestedMode = 0;

                var pack = GearRecipeCatalog.Get(GearKind.HikingPack);
                forgeStations.Add(forge);
                forge.transform.position = transform.position + Vector3.right * 4f;
                kinds[0] = ResourceKind.Wood; counts[0] = 500;
                kinds[1] = ResourceKind.Stone; counts[1] = 500;
                kinds[2] = ResourceKind.Metal; counts[2] = 500;
                if (CraftGear(GearKind.HikingPack) || counts[0] != 500 || counts[1] != 500 || counts[2] != 500 ||
                    equippedGear[(int)EquipSlot.Backpack].HasValue)
                    throw new System.InvalidOperationException("Кузница вдали не отклонила крафт рюкзака");
                forge.transform.position = transform.position;
                counts[0] = 1; counts[1] = 0; counts[2] = 0;
                if (CraftGear(GearKind.HikingPack) || equippedGear[(int)EquipSlot.Backpack].HasValue)
                    throw new System.InvalidOperationException("Недостаток материалов не отклонил крафт рюкзака");

                counts[0] = pack.Wood; counts[1] = pack.Stone; counts[2] = pack.Metal;
                craftSaveOverride = () => false;
                if (CraftGear(GearKind.HikingPack) || counts[0] != pack.Wood || counts[1] != pack.Stone ||
                    counts[2] != pack.Metal || equippedGear[(int)EquipSlot.Backpack].HasValue)
                    throw new System.InvalidOperationException("Отказ записи не откатил материалы и слот рюкзака");
                craftSaveOverride = () => true;
                if (!CraftGear(GearKind.HikingPack) || equippedGear[(int)EquipSlot.Backpack] != GearKind.HikingPack ||
                    BackpackBonus != 24 || counts[0] != 0 || counts[1] != 0 || counts[2] != 0)
                    throw new System.InvalidOperationException("Крафт рюкзака не сохранил расход и экипировку");

                var jacket = GearRecipeCatalog.Get(GearKind.ClothJacket);
                System.Array.Clear(counts, 0, counts.Length);
                kinds[0] = ResourceKind.Wood; counts[0] = jacket.Wood;
                if (!CraftGear(GearKind.ClothJacket) || equippedGear[(int)EquipSlot.Body] != GearKind.ClothJacket ||
                    counts[0] != 0 || ArmorRating != 4)
                    throw new System.InvalidOperationException("Крафт брони не сохранил расход и защиту");

                SandboxNetwork.RequestedMode = 1;
                System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(equippedGear, 0, equippedGear.Length);
                if (!CraftGear(GearKind.ClothCap) || equippedGear[(int)EquipSlot.Head] != GearKind.ClothCap)
                    throw new System.InvalidOperationException("Свободный LAN-крафт снаряжения не сработал");
            }
            finally
            {
                craftSaveOverride = null;
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                System.Array.Copy(oldGear, equippedGear, oldGear.Length);
                forgeStations.Clear(); forgeStations.AddRange(oldForgeStations);
                DestroyImmediate(forge);
                saveReady = ready;
                SandboxNetwork.RequestedMode = mode;
            }
        }
#endif
        private static int Limit(ResourceKind kind) => ItemCatalog.Get(kind).StackLimit;
        public int Count(ResourceKind kind) { int total = 0; for (int i = 0; i < Capacity; i++) if (kinds[i] == kind) total += counts[i]; return total; }
        private SandboxNetwork localNetwork;
        private bool localHarvestRecoveryBlocked;
        internal bool LocalWorldReady
        {
            get
            {
                if (!SaveReady) return false;
                if (SandboxNetwork.RequestedMode == 0) return !localHarvestRecoveryBlocked;
                if (SandboxNetwork.RequestedMode == 1 && !HostProfileReady) return false;
                if (!localNetwork) localNetwork = GetComponent<SandboxNetwork>();
                return localNetwork && localNetwork.isActiveAndEnabled && localNetwork.InitialSyncReady;
            }
        }

        public bool SpendWood(int amount)
        {
            if (!LocalWorldReady || amount <= 0) return false;
            if (SandboxNetwork.CreativeMode) return true;
            if (Count(ResourceKind.Wood) < amount) return false;
            return SpendBuildingCost(ResourceKind.Wood, amount);
        }
        public bool SpendConcreteMaterials(int stone, int metal)
        {
            if (!LocalWorldReady) return false;
            if(SandboxNetwork.CreativeMode)return stone>0&&metal>0;
            if (stone <= 0 || metal <= 0 || Count(ResourceKind.Stone) < stone || Count(ResourceKind.Metal) < metal) return false;
            return SpendBuildingCosts(ResourceKind.Stone, stone, ResourceKind.Metal, metal);
        }
        public bool SpendBuildingMaterial(ResourceKind kind, int amount)
        {
            if (!LocalWorldReady) return false;
            if(SandboxNetwork.CreativeMode)return amount>0;
            if ((kind != ResourceKind.Wood && kind != ResourceKind.Stone && kind != ResourceKind.Metal) || amount <= 0 || Count(kind) < amount) return false;
            return SpendBuildingCost(kind, amount);
        }
        private bool SpendBuildingCost(ResourceKind kind, int amount)
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            Remove(kind, amount);
            if (PersistBuildingInventory()) return true;
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
            inventoryMessage = "Не удалось сохранить расход материалов";
            return false;
        }
        private bool SpendBuildingCosts(ResourceKind first, int firstAmount, ResourceKind second, int secondAmount)
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            Remove(first, firstAmount);
            Remove(second, secondAmount);
            if (PersistBuildingInventory()) return true;
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
            inventoryMessage = "Не удалось сохранить расход материалов";
            return false;
        }
        private void Remove(ResourceKind kind, int amount) { for (int i = Capacity - 1; i >= 0 && amount > 0; i--) { if (kinds[i] != kind) continue; int n = Mathf.Min(counts[i], amount); counts[i] -= n; amount -= n; } }
        public bool Craft(ResourceKind kind)
        {
            var recipe = RecipeCatalog.Get(kind);
            if(SandboxNetwork.CreativeMode)
            {
                if (!saveReady || recipe == null || FreeFor(kind) < 1) return false;
                var previousKinds = (ResourceKind[])kinds.Clone();
                var previousCounts = (int[])counts.Clone();
                var previousWear = (int[])durability.Clone();
                if (Add(kind, 1) != 1 || !PersistInventory())
                {
                    previousKinds.CopyTo(kinds, 0); previousCounts.CopyTo(counts, 0); previousWear.CopyTo(durability, 0);
                    return false;
                }
                return true;
            }
            if (recipe == null || !IsLearned(recipe) || (recipe.Station == CraftStation.Forge && !CanUseForge)) return false;
            if (recipe.Units > 0 && Count(recipe.Component) < recipe.Units) return false;
            int wood = recipe.Wood, stone = recipe.Stone;
            if (jobs.Count >= QueueLimit || Count(ResourceKind.Wood) < wood || Count(ResourceKind.Stone) < stone || Count(ResourceKind.Metal) < recipe.Metal) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            float oldRemaining = craftRemaining;
            bool oldBlocked = outputBlocked;
            var priorJobs = jobs.ToArray();
            if (recipe.Units > 0) Remove(recipe.Component, recipe.Units);
            Remove(ResourceKind.Wood, wood); Remove(ResourceKind.Stone, stone); Remove(ResourceKind.Metal, recipe.Metal);
            if (jobs.Count == 0) { craftRemaining = recipe.Seconds; outputBlocked = false; }
            jobs.Enqueue(recipe);
            if (PersistInventory()) return true;
            jobs.Clear();
            foreach (var job in priorJobs) jobs.Enqueue(job);
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
            craftRemaining = oldRemaining; outputBlocked = oldBlocked;
            return false;
        }
        // Crafting gear equips the result directly. In the free LAN sandbox the
        // item is granted at no cost; in solo play it pays wood/stone/metal and
        // may require a nearby forge (metal-framed backpacks).
        public bool CraftGear(GearKind kind)
        {
            var recipe = GearRecipeCatalog.Get(kind);
            if (recipe == null || !saveReady) return false;
            bool free = SandboxNetwork.CreativeMode;
            if (!free && recipe.Station == CraftStation.Forge && !CanUseForge)
            { inventoryMessage = "Подойдите к кузнице"; return false; }
            if (!free && (Count(ResourceKind.Wood) < recipe.Wood ||
                Count(ResourceKind.Stone) < recipe.Stone || Count(ResourceKind.Metal) < recipe.Metal))
            { inventoryMessage = "Не хватает материалов"; return false; }

            var definition = GearCatalog.Get(kind);
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldGear = (GearKind?[])equippedGear.Clone();
            if (!free)
            {
                Remove(ResourceKind.Wood, recipe.Wood);
                Remove(ResourceKind.Stone, recipe.Stone);
                Remove(ResourceKind.Metal, recipe.Metal);
            }
            equippedGear[(int)definition.Slot] = kind;
            if (PersistInventory())
            {
                inventoryMessage = free ? definition.Name + " надета" : definition.Name + " изготовлена и надета";
                return true;
            }
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
            System.Array.Copy(oldGear, equippedGear, oldGear.Length);
            inventoryMessage = "Не удалось сохранить экипировку";
            return false;
        }
        private void TickCraft()
            => TickCraftWithElapsed(Time.deltaTime);

        private void TickCraftProgressSave()
        {
            if (SandboxNetwork.RequestedMode != 0 || jobs.Count == 0) return;
            SaveNow();
        }

        private void TickCraftWithElapsed(float elapsed)
        {
            if (jobs.Count == 0) return;
            float oldRemaining = craftRemaining;
            bool oldBlocked = outputBlocked;
            craftRemaining = Mathf.Max(0, craftRemaining - Mathf.Max(0, elapsed));
            if (craftRemaining > 0) return;
            var recipe = jobs.Peek();
            outputBlocked = FreeFor(recipe.Output) < 1;
            if (outputBlocked) { if (!PersistInventory()) outputBlocked = oldBlocked; return; }
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldJobs = jobs.ToArray();
            int oldSelected = selected;
            Add(recipe.Output, 1);
            jobs.Dequeue();
            craftRemaining = jobs.Count > 0 ? jobs.Peek().Seconds : 0;
            if (PersistInventory()) return;
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
            jobs.Clear(); foreach (var job in oldJobs) jobs.Enqueue(job);
            selected = oldSelected; craftRemaining = oldRemaining; outputBlocked = oldBlocked;
        }
        public bool CancelCraft() => CancelCraftAt(0);

        private bool CancelCraftAt(int index)
        {
            if (index < 0 || index >= jobs.Count) return false;
            var oldJobs = jobs.ToArray();
            var recipe = oldJobs[index];
            int slots = 0, woodSpace = 0, stoneSpace = 0, metalSpace = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (counts[i] == 0) slots++;
                else if (kinds[i] == ResourceKind.Wood) woodSpace += Limit(ResourceKind.Wood) - counts[i];
                else if (kinds[i] == ResourceKind.Stone) stoneSpace += Limit(ResourceKind.Stone) - counts[i];
                else if (kinds[i] == ResourceKind.Metal) metalSpace += Limit(ResourceKind.Metal) - counts[i];
            }
            int needed = Mathf.CeilToInt(Mathf.Max(0, recipe.Wood - woodSpace) / (float)Limit(ResourceKind.Wood))
                       + Mathf.CeilToInt(Mathf.Max(0, recipe.Stone - stoneSpace) / (float)Limit(ResourceKind.Stone)) + Mathf.CeilToInt(Mathf.Max(0, recipe.Metal-metalSpace)/(float)Limit(ResourceKind.Metal));
            if (recipe.Units > 0)
            {
                int limit = Limit(recipe.Component);
                int spare = FreeFor(recipe.Component) - slots * limit;
                needed += Mathf.CeilToInt(Mathf.Max(0, recipe.Units - spare) / (float)limit);
            }
            if (needed > slots) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            float oldRemaining = craftRemaining;
            bool oldBlocked = outputBlocked;
            int oldSelected = selected;
            if (recipe.Units > 0) Add(recipe.Component, recipe.Units);
            Add(ResourceKind.Wood, recipe.Wood); Add(ResourceKind.Stone, recipe.Stone); Add(ResourceKind.Metal, recipe.Metal);
            jobs.Clear();
            for (int i = 0; i < oldJobs.Length; i++) if (i != index) jobs.Enqueue(oldJobs[i]);
            outputBlocked = false;
            if (index == 0) craftRemaining = jobs.Count > 0 ? jobs.Peek().Seconds : 0;
            if (PersistInventory()) return true;
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
            jobs.Clear(); foreach (var job in oldJobs) jobs.Enqueue(job);
            selected = oldSelected; craftRemaining = oldRemaining; outputBlocked = oldBlocked;
            return false;
        }
        private void SelectSlot(int i)
        {
            if (!expanded) { if (i < HotbarSize) selected = i; return; }
            if (moveFrom < 0) { if (counts[i] > 0) moveFrom = i; if (i < HotbarSize) selected = i; return; }
            int from = moveFrom; moveFrom = -1;
            if (from == i) return;
            if (!CanEditLocalStorage()) return;
            if (!MoveInventorySlots(from, i, SaveNow)) inventoryMessage = "Не удалось сохранить перенос предметов";
        }
        private bool SortInventory(System.Func<bool> persist)
        {
            if (persist == null) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var occupied = new List<int>(Capacity - HotbarSize);
            for (int i = HotbarSize; i < Capacity; i++)
                if (oldCounts[i] > 0) occupied.Add(i);
            occupied.Sort((a, b) =>
            {
                int byKind = ((int)oldKinds[a]).CompareTo((int)oldKinds[b]);
                return byKind != 0 ? byKind : a.CompareTo(b);
            });
            for (int i = HotbarSize; i < Capacity; i++)
            {
                kinds[i] = default; counts[i] = 0; durability[i] = 0;
            }
            for (int i = 0; i < occupied.Count; i++)
            {
                int source = occupied[i], destination = HotbarSize + i;
                kinds[destination] = oldKinds[source];
                counts[destination] = oldCounts[source];
                durability[destination] = oldWear[source];
            }
            bool saved = false;
            try { saved = persist(); return saved; }
            finally
            {
                if (!saved)
                {
                    oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                }
            }
        }
#if UNITY_EDITOR
        internal void CheckInventorySort()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            try
            {
                System.Array.Clear(kinds, 0, Capacity); System.Array.Clear(counts, 0, Capacity); System.Array.Clear(durability, 0, Capacity);
                kinds[0] = ResourceKind.Wood; counts[0] = 2;
                kinds[6] = ResourceKind.StoneAxe; counts[6] = 1; durability[6] = 17;
                kinds[8] = ResourceKind.Stone; counts[8] = 7;
                kinds[12] = ResourceKind.Wood; counts[12] = 11;
                kinds[29] = ResourceKind.Berries; counts[29] = 3;
                var beforeKinds = (ResourceKind[])kinds.Clone(); var beforeCounts = (int[])counts.Clone(); var beforeWear = (int[])durability.Clone();
                if (SortInventory(() => false) || !SameSlots(beforeKinds, beforeCounts, beforeWear))
                    throw new System.InvalidOperationException("Отказ сортировки не восстановил инвентарь");
                bool threw = false;
                try { SortInventory(() => throw new System.InvalidOperationException("Сбой сохранения")); }
                catch (System.InvalidOperationException) { threw = true; }
                if (!threw || !SameSlots(beforeKinds, beforeCounts, beforeWear))
                    throw new System.InvalidOperationException("Исключение сохранения не восстановило инвентарь");
                if (!SortInventory(() => true) || kinds[0] != ResourceKind.Wood || counts[0] != 2 ||
                    kinds[6] != ResourceKind.Wood || counts[6] != 11 || kinds[7] != ResourceKind.Stone ||
                    kinds[8] != ResourceKind.StoneAxe || durability[8] != 17 || kinds[9] != ResourceKind.Berries ||
                    counts[9] != 3 || counts[10] != 0)
                    throw new System.InvalidOperationException("Сортировка не сохранила быстрые слоты, порядок, прочность или пустые слоты");
                for (int i = 0; i < 6; i++)
                    if (kinds[i] != beforeKinds[i] || counts[i] != beforeCounts[i] || durability[i] != beforeWear[i])
                        throw new System.InvalidOperationException("Сортировка изменила быстрый слот");
                var totalsBefore = new int[System.Enum.GetValues(typeof(ResourceKind)).Length];
                var totalsAfter = new int[totalsBefore.Length];
                for (int i = 0; i < Capacity; i++)
                {
                    if (beforeCounts[i] > 0) totalsBefore[(int)beforeKinds[i]] += beforeCounts[i];
                    if (counts[i] > 0) totalsAfter[(int)kinds[i]] += counts[i];
                }
                if (!System.Linq.Enumerable.SequenceEqual(totalsBefore, totalsAfter))
                    throw new System.InvalidOperationException("Сортировка изменила количество предметов");
            }
            finally { oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0); }
        }
        private bool SameSlots(ResourceKind[] expectedKinds, int[] expectedCounts, int[] expectedWear)
        {
            for (int i = 0; i < Capacity; i++)
                if (kinds[i] != expectedKinds[i] || counts[i] != expectedCounts[i] || durability[i] != expectedWear[i]) return false;
            return true;
        }
        // The Add/Remove/FreeFor primitives are the foundation every item move
        // (gather, storage, craft, death drop, pickup) builds on. They must never
        // lose, duplicate or overflow an item, so the systems above cannot either.
        internal void CheckInventoryConservation()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            int oldSelected = selected;
            try
            {
                // Add fills existing stacks first, then empty slots, never above
                // the stack limit, and returns exactly how much was stored.
                System.Array.Clear(kinds, 0, Capacity);
                System.Array.Clear(counts, 0, Capacity);
                System.Array.Clear(durability, 0, Capacity);
                kinds[0] = ResourceKind.Wood; counts[0] = Limit(ResourceKind.Wood) - 3;
                kinds[1] = ResourceKind.Wood; counts[1] = Limit(ResourceKind.Wood) - 1;
                int woodBefore = Count(ResourceKind.Wood);
                if (Add(ResourceKind.Wood, 5) != 5 || Count(ResourceKind.Wood) != woodBefore + 5 ||
                    counts[0] != Limit(ResourceKind.Wood) || counts[1] != Limit(ResourceKind.Wood) ||
                    counts[2] != 1)
                    throw new System.InvalidOperationException("Add потерял, продублировал или переполнил предметы");

                // Add caps at FreeFor: an over-request stores only the free room
                // and never exceeds a single stack limit.
                System.Array.Clear(kinds, 0, Capacity);
                System.Array.Clear(counts, 0, Capacity);
                kinds[0] = ResourceKind.Stone; counts[0] = Limit(ResourceKind.Stone) - 2;
                int stoneFree = FreeFor(ResourceKind.Stone);
                int stoneBefore = Count(ResourceKind.Stone);
                if (Add(ResourceKind.Stone, stoneFree + 1000) != stoneFree ||
                    Count(ResourceKind.Stone) != stoneBefore + stoneFree)
                    throw new System.InvalidOperationException("Add превысил свободное место инвентаря");
                for (int i = 0; i < Capacity; i++)
                    if (counts[i] < 0 || counts[i] > Limit(ResourceKind.Stone))
                        throw new System.InvalidOperationException("Add нарушил границы слота");

                // Remove takes exactly the requested amount from the back and
                // never leaves a negative count.
                System.Array.Clear(kinds, 0, Capacity);
                System.Array.Clear(counts, 0, Capacity);
                kinds[2] = ResourceKind.Metal; counts[2] = 3;
                kinds[5] = ResourceKind.Metal; counts[5] = 4;
                Remove(ResourceKind.Metal, 5);
                if (Count(ResourceKind.Metal) != 2 || counts[2] != 2 || counts[5] != 0)
                    throw new System.InvalidOperationException("Remove списал неверное количество или ушёл в минус");
                for (int i = 0; i < Capacity; i++)
                    if (counts[i] < 0)
                        throw new System.InvalidOperationException("Remove оставил отрицательный слот");

                // FreeFor and Add agree: after adding exactly the free room the
                // inventory is full and nothing more can be added.
                System.Array.Clear(kinds, 0, Capacity);
                System.Array.Clear(counts, 0, Capacity);
                kinds[0] = ResourceKind.Wood; counts[0] = Limit(ResourceKind.Wood) - 1;
                int free = FreeFor(ResourceKind.Wood);
                if (free <= 0 || Add(ResourceKind.Wood, free) != free || FreeFor(ResourceKind.Wood) != 0)
                    throw new System.InvalidOperationException("FreeFor и Add расходятся в расчёте свободного места");
            }
            finally
            {
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                selected = oldSelected;
            }
        }
#endif
        private bool MoveInventorySlots(int from, int to, System.Func<bool> persist)
        {
            if (from < 0 || from >= Capacity || to < 0 || to >= Capacity || from == to || counts[from] <= 0) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            if (counts[to] > 0 && kinds[to] == kinds[from] && !IsTool(kinds[from]))
            {
                int n = Mathf.Min(counts[from], Limit(kinds[to]) - counts[to]);
                if (n <= 0) return false;
                counts[to] += n; counts[from] -= n;
            }
            else
            {
                (kinds[to], kinds[from]) = (kinds[from], kinds[to]);
                (counts[to], counts[from]) = (counts[from], counts[to]);
                (durability[to], durability[from]) = (durability[from], durability[to]);
            }
            bool saved = false;
            try { saved = persist(); return saved; }
            finally
            {
                if (!saved) { oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0); }
            }
        }
        public bool SplitSelected()
        {
            if (moveFrom < 0 || counts[moveFrom] < 2) return false;
            if (!CanEditLocalStorage()) return false;
            for (int i = HotbarSize; i < Capacity; i++)
            {
                if (counts[i] != 0) continue;
                int source = moveFrom;
                if (!SplitInventoryStack(source, i, SaveNow))
                {
                    inventoryMessage = "Не удалось сохранить разделение стопки";
                    return false;
                }
                moveFrom = i;
                inventoryMessage = "Стопка разделена";
                return true;
            }
            inventoryMessage = "Нет свободного места";
            return false;
        }
        private bool SplitInventoryStack(int source, int destination, System.Func<bool> persist)
        {
            if (source < 0 || source >= Capacity || destination < 0 || destination >= Capacity ||
                source == destination || counts[source] < 2 || counts[destination] != 0) return false;
            int previousCount = counts[source];
            ResourceKind previousKind = kinds[destination]; int previousWear = durability[destination];
            int amount = previousCount / 2;
            kinds[destination] = kinds[source]; counts[destination] = amount; durability[destination] = 0;
            counts[source] -= amount;
            bool saved = false;
            try { saved = persist(); return saved; }
            finally
            {
                if (!saved)
                {
                    kinds[destination] = previousKind; counts[destination] = 0; durability[destination] = previousWear;
                    counts[source] = previousCount;
                }
            }
        }
        private bool CanSpawnInventoryDrop()
        {
            if (SandboxNetwork.RequestedMode != 1) return true;
            var drops = GetComponent<DropPersistence>();
            return drops && drops.Ready;
        }
        public bool DropOnDeath()
        {
            if (!saveReady || !CanSpawnInventoryDrop()) return false;
            int pendingSlots = 0;
            for (int i = 0; i < Capacity; i++) if (counts[i] > 0) pendingSlots++;
            if (deathJournal.Count + pendingSlots > Capacity * 100) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldJobs = jobs.ToArray();
            var oldDeathJournal = new List<DeathDropRecord>(deathJournal);
            bool oldHasDeathPosition = hasDeathPosition;
            Vector3 oldDeathPosition = deathPosition;
            hasDeathPosition = true;
            deathPosition = transform.position;
            float oldRemaining = craftRemaining; bool oldBlocked = outputBlocked;
            var drops = new List<(Vector3 position, ResourceKind kind, int count, int wear)>();
            for(int i=0;i<Capacity;i++)
            {
                if(counts[i]<=0)continue;
                float angle=i*2.399963f;
                var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(.4f+.08f*i);
                drops.Add((transform.position+Vector3.up+offset,kinds[i],counts[i],durability[i]));
                counts[i]=0;durability[i]=0;
            }
            jobs.Clear();craftRemaining=0;outputBlocked=false;moveFrom=-1;selected=0;
            Add(ResourceKind.StoneAxe,1);
            foreach (var drop in drops)
                deathJournal.Add(new DeathDropRecord
                {
                    id = System.Guid.NewGuid().ToString("N"), position = drop.position,
                    kind = drop.kind, count = drop.count, durability = drop.wear,
                    expiresAt = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + DeathDropExpirySeconds
                });
            if (!SaveNow())
            {
                deathJournal.Clear(); deathJournal.AddRange(oldDeathJournal);
                hasDeathPosition = oldHasDeathPosition;
                deathPosition = oldDeathPosition;
                oldKinds.CopyTo(kinds,0); oldCounts.CopyTo(counts,0); oldWear.CopyTo(durability,0);
                foreach (var job in oldJobs) jobs.Enqueue(job);
                craftRemaining=oldRemaining; outputBlocked=oldBlocked;
                inventoryMessage="Не удалось сохранить потерю предметов при смерти";
                return false;
            }
            if(expanded)Toggle();
            var persistence = GetComponent<DropPersistence>();
            if (!persistence) persistence = gameObject.AddComponent<DropPersistence>();
            if (persistence) persistence.ProcessDeathJournal();
            return true;
        }
#if UNITY_EDITOR
        internal System.Func<bool> deathSaveOverride;
        internal System.Func<bool> combatVitalsSaveOverride;
        internal System.Func<bool> vitalsTickSaveOverride;
        internal System.Action<Vector3,ResourceKind,int,int> deathDropOverride;
        internal int EditorPendingDeathDropCount => deathJournal.Count;
        internal void EditorSetDeathJournal(params DeathDropRecord[] records)
        {
            deathJournal.Clear();
            if (records != null) deathJournal.AddRange(records);
        }
        internal void CheckCombatVitalsSave()
        {
            var vitals = GetComponent<SurvivalVitals>();
            if (!vitals) throw new System.InvalidOperationException("Нет виталов для проверки квитанции");
            float health = vitals.Health, hunger = vitals.Hunger, thirst = vitals.Thirst, stamina = vitals.Stamina;
            float damagedHealth = Mathf.Max(0, health - 10);
            bool ready = saveReady;
            try
            {
                saveReady = true;
                combatVitalsSaveOverride = () => false;
                if (TryApplyCombatVitals(damagedHealth, hunger, thirst, stamina) || vitals.Health != health)
                    throw new System.InvalidOperationException("Отказ записи применил боевую квитанцию");
                combatVitalsSaveOverride = () => true;
                if (!TryApplyCombatVitals(damagedHealth, hunger, thirst, stamina) || vitals.Health != damagedHealth)
                    throw new System.InvalidOperationException("Успешная запись не применила боевую квитанцию");
                vitals.Health = health;
                combatVitalsSaveOverride = () => false;
                if (TryApplyCombatHealth(0) || vitals.Health != health)
                    throw new System.InvalidOperationException("Отказ записи применил нулевое боевое здоровье");
                combatVitalsSaveOverride = () => true;
                if (!TryApplyCombatHealth(0) || vitals.Health != 0)
                    throw new System.InvalidOperationException("Не сохранено нулевое здоровье цели");
            }
            finally
            {
                combatVitalsSaveOverride = null;
                vitals.Restore(health, hunger, thirst, stamina);
                saveReady = ready;
            }
        }
        internal void CheckSurvivalTickSave()
        {
            SurvivalVitals.CheckClimateExposure();
            if(IslandAtmosphere.CalculateAirTemperature(12f,0f)<=IslandAtmosphere.CalculateAirTemperature(0f,0f)||
                IslandAtmosphere.CalculateHumidity(1f)<=IslandAtmosphere.CalculateHumidity(0f)||
                IslandAtmosphere.CalculateAirTemperature(float.NaN,0f)!=14f)
                throw new System.InvalidOperationException("Некорректный расчёт климата острова");
            var vitals=GetComponent<SurvivalVitals>();
            if(!vitals)throw new System.InvalidOperationException("Нет виталов для проверки тика выживания");
            var old=(vitals.Health,vitals.Hunger,vitals.Thirst,vitals.Stamina,vitals.Bleeding);
            bool ready=saveReady;int mode=SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode=0;saveReady=true;
                vitals.Restore(70,50,40,100);vitals.RestoreBleeding(1.5f);
                vitalsTickSaveOverride=()=>false;
                vitals.CheckTick(1f);
                if(vitals.Health!=70||vitals.Hunger!=50||vitals.Thirst!=40||vitals.Bleeding!=1.5f)
                    throw new System.InvalidOperationException("Отказ записи тика выживания изменил виталы");
                vitalsTickSaveOverride=()=>true;
                vitals.CheckTick(1f);
                if(Mathf.Abs(vitals.Health-68.5f)>.001f||Mathf.Abs(vitals.Hunger-49.965f)>.001f||Mathf.Abs(vitals.Thirst-39.945f)>.001f||vitals.Bleeding!=1.5f)
                    throw new System.InvalidOperationException("Повтор тика выживания не применил показатели ровно один раз");
            }
            finally
            {
                vitalsTickSaveOverride=null;vitals.Restore(old.Health,old.Hunger,old.Thirst,old.Stamina);vitals.RestoreBleeding(old.Bleeding);
                saveReady=ready;SandboxNetwork.RequestedMode=mode;
            }
        }
        internal void CheckDeathDropSave()
        {
            var oldKinds=(ResourceKind[])kinds.Clone();var oldCounts=(int[])counts.Clone();var oldWear=(int[])durability.Clone();
            var oldJobs=jobs.ToArray();float oldRemaining=craftRemaining;bool oldBlocked=outputBlocked;
            bool oldHasDeathPosition=hasDeathPosition;Vector3 oldDeathPosition=deathPosition;
            var oldDeathJournal=new List<DeathDropRecord>(deathJournal);
            bool ready=saveReady;int mode=SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode=0;saveReady=true;jobs.Clear();craftRemaining=0;outputBlocked=false;deathDropOverride=(_,_,_,_)=>{};
                deathJournal.Clear();
                for(int i=0;i<Capacity;i++){kinds[i]=default;counts[i]=0;durability[i]=0;}
                kinds[0]=ResourceKind.Wood;counts[0]=7;durability[0]=0;
                deathSaveOverride=()=>false;
                if(DropOnDeath()||counts[0]!=7||kinds[0]!=ResourceKind.Wood||counts[HotbarSize-1]!=0||hasDeathPosition||deathJournal.Count!=0)
                    throw new System.InvalidOperationException("Отказ записи потери изменил инвентарь смерти");
                deathSaveOverride=()=>true;
                if(!DropOnDeath()||counts[0]!=0||Count(ResourceKind.StoneAxe)!=1||!TryGetDeathPosition(out var savedDeath)||savedDeath!=transform.position||deathJournal.Count!=1)
                    throw new System.InvalidOperationException("Повтор потери не зафиксировал сброс и стартовый топор");
                var journalEntry=deathJournal[0];
                long now=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if(journalEntry.expiresAt<now||journalEntry.expiresAt>now+DeathDropExpirySeconds)
                    throw new System.InvalidOperationException("Журнал смерти не фиксирует ограниченный срок жизни выпавших предметов");
                var saveData=new SaveData
                {
                    kinds=new ResourceKind[Capacity],counts=new int[Capacity],durability=new int[Capacity],
                    selected=0,smeltRemaining=0,remaining=0,deathDrops=new List<DeathDropRecord>(deathJournal)
                };
                var restored=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(saveData));
                if(restored.deathDrops==null||restored.deathDrops.Count!=1||restored.deathDrops[0].id!=journalEntry.id||
                    restored.deathDrops[0].count!=7||restored.deathDrops[0].kind!=ResourceKind.Wood)
                    throw new System.InvalidOperationException("Журнал смерти не сохраняет устойчивую запись стопки");
                ValidateInventory(restored);
            }
            finally
            {
                deathSaveOverride=null;deathDropOverride=null;System.Array.Copy(oldKinds,kinds,Capacity);System.Array.Copy(oldCounts,counts,Capacity);System.Array.Copy(oldWear,durability,Capacity);
                jobs.Clear();foreach(var job in oldJobs)jobs.Enqueue(job);craftRemaining=oldRemaining;outputBlocked=oldBlocked;
                hasDeathPosition=oldHasDeathPosition;deathPosition=oldDeathPosition;
                deathJournal.Clear();deathJournal.AddRange(oldDeathJournal);
                saveReady=ready;SandboxNetwork.RequestedMode=mode;
            }
        }
#endif
        public bool DropSelected()
        {
            if (!CanSpawnInventoryDrop())
            {
                inventoryMessage = "Предметы острова не загружены";
                return false;
            }
            int slot = moveFrom;
            if (slot < 0 || counts[slot] <= 0) return false;
            var camera = GetComponentInChildren<Camera>();
            if (!camera) return false;
            Vector3 position = camera.transform.position + camera.transform.forward * 1.4f;
            if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 1.4f, ~0, QueryTriggerInteraction.Ignore))
                position = hit.point + hit.normal * .2f;
            var oldKind = kinds[slot]; int oldCount = counts[slot], oldWear = durability[slot];
            counts[slot] = 0; durability[slot] = 0;
            if (!PersistInventory())
            {
                kinds[slot] = oldKind; counts[slot] = oldCount; durability[slot] = oldWear;
                inventoryMessage = "Не удалось сохранить выброс предмета";
                return false;
            }
            SpawnInventoryDrop(position, oldKind, oldCount, oldWear); moveFrom = -1;
            inventoryMessage = "Предмет выброшен";
            return true;
        }
        private int lastFieldKeyFrame = -1;
        internal bool FieldKeyUsed => lastFieldKeyFrame == Time.frameCount || FieldKeyHasPriority;
        private void DrawFieldAction()
        {
            var item = FindDropped();
            if (item) HudArtwork.ContextAction(PickupRect, "pickup",
                $"{item.FieldLabel}: {ItemCatalog.Get(item.Kind).Name} ×{item.Count}" + (UsesTouchHud ? "" : " [F]"));
            else
            {
                var site = FieldSite.Nearby(Eye,out int index);
                if (site) HudArtwork.ContextAction(PickupRect,"pickup",site.Prompt(index)+(UsesTouchHud ? "" : " [F]"));
            }
            if (Time.unscaledTime < fieldFeedbackUntil)
            {
                var feedback = FieldAction(-1);
                SystemArtwork.Notice(feedback,fieldFeedback,NoticeTone.Info,feedback.height*.4f,0f);
            }
        }

        private Rect DropRect => InventoryPanel.Action(1);
        private Rect SortRect
        {
            get
            {
                var layout = InventoryPanel;
                Rect sort = layout.Action(CanShowGrant ? 2 : 3);
                if (!CanShowGrant) sort.xMin = layout.Action(2).xMin;
                return sort;
            }
        }
        private Rect EquipmentRect(int i) => InventoryPanel.EquipmentSlot(i);
        private Rect SplitRect => InventoryPanel.Action(0);
        public int FreeFor(ResourceKind kind)
        {
            int free = 0;
            int limit = Limit(kind);
            for (int i = 0; i < Capacity; i++)
                if (counts[i] == 0 || kinds[i] == kind) free += limit - counts[i];
            return free;
        }
        public int Add(ResourceKind kind, int amount, int itemDurability = -1)
        {
            int left = Mathf.Max(0, amount);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Capacity && left > 0; i++)
                {
                    if (pass == 0 ? counts[i] == 0 || kinds[i] != kind : counts[i] != 0) continue;
                    int n = Mathf.Min(left, Limit(kind) - counts[i]);
                    kinds[i] = kind;
                    counts[i] += n;
                    if (n > 0 && IsTool(kind)) durability[i] = itemDurability < 0 ? ItemCatalog.Get(kind).Durability : Mathf.Clamp(itemDurability, 1, ItemCatalog.Get(kind).Durability);
                    left -= n;
                }
            return Mathf.Max(0, amount) - left;
        }
#if UNITY_EDITOR
        internal System.Func<bool> harvestSaveOverride;
#endif
        private string harvestReceipt;
        internal void SetHarvestRecoveryBlocked(bool blocked) => localHarvestRecoveryBlocked = blocked;
        internal bool ApplyLocalHarvestReceipt(string transactionId, ResourceKind kind, int amount)
        {
            if (SandboxNetwork.RequestedMode != 0 || !SaveReady ||
                string.IsNullOrWhiteSpace(transactionId) || amount <= 0) return false;
            if (string.Equals(harvestReceipt, transactionId, System.StringComparison.Ordinal)) return true;
            if (FreeFor(kind) < amount) return false;

            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldDurability = (int[])durability.Clone();
            string oldReceipt = harvestReceipt;
            if (Add(kind, amount) != amount)
            {
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldDurability.CopyTo(durability, 0);
                return false;
            }
            harvestReceipt = transactionId;
#if UNITY_EDITOR
            bool saved = harvestSaveOverride != null ? harvestSaveOverride() : SaveNow();
#else
            bool saved = SaveNow();
#endif
            if (saved) return true;
            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldDurability.CopyTo(durability, 0);
            harvestReceipt = oldReceipt;
            return false;
        }
        internal bool TryCommitLocalHarvest(ResourceKind kind, int amount)
        {
            if (SandboxNetwork.RequestedMode != 0 || !LocalWorldReady || amount <= 0 || FreeFor(kind) < amount)
                return false;

            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldDurability = (int[])durability.Clone();
            if (Add(kind, amount) != amount)
            {
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldDurability.CopyTo(durability, 0);
                return false;
            }
#if UNITY_EDITOR
            bool saved = harvestSaveOverride != null ? harvestSaveOverride() : SaveNow();
#else
            bool saved = SaveNow();
#endif
            if (saved) return true;

            oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldDurability.CopyTo(durability, 0);
            return false;
        }
        public void Toggle() { CancelInventoryPointer(); CloseInventoryKeyboard(); grantOpen=false; expanded = !expanded; craftOpen = false; researchOpen=false; if (!expanded) activeStorage = null; moveFrom = -1; if (!MobileControls.TouchInput) { Cursor.lockState = expanded ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = expanded; } }
        private bool ConsumableSelected=>Equipped==ResourceKind.RaidGrenade||Equipped==ResourceKind.RaidCharge||Equipped==ResourceKind.SleepingBag||Equipped==ResourceKind.Berries||Equipped==ResourceKind.CookedBerries||Equipped==ResourceKind.DrinkingWater||Equipped==ResourceKind.Bandage;
        private Rect ConsumeRect => GameplayHudLayout.Current.StationAction(1, UsesTouchHud, MirroredHud);
        private Rect RestRect => GameplayHudLayout.Current.StationAction(0, UsesTouchHud, MirroredHud);
        private void RestSelected()
        {
            if(!LocalWorldReady)return;
            var v=GetComponent<SurvivalVitals>();if(!v)return;
            if(v.Resting||v.CanRestHere())v.TryToggleRest();
        }
        private void ConsumeSelected()
        {
            if(!LocalWorldReady||!ConsumableSelected)return;
            var v=GetComponent<SurvivalVitals>();if(!v)return;
            var k=Equipped.Value;
            if(k==ResourceKind.RaidGrenade||k==ResourceKind.RaidCharge)
            {
                int previous=counts[selected];counts[selected]--;
                if(!SaveConsumableInventory()){counts[selected]=previous;inventoryMessage="Не удалось сохранить расход предмета";return;}
                var builder=GetComponent<HouseBuilder>();
                if(builder&&builder.TryRaidCharge(k==ResourceKind.RaidCharge))return;
                counts[selected]=previous;
                if(!SaveConsumableInventory())inventoryMessage="Не удалось сохранить возврат предмета после неудачного действия";
                return;
            }
            else if(k==ResourceKind.SleepingBag)
            {
                var controller=GetComponent<PlayerController>();
                if(!controller)return;
                CommitSleepingBagPlacement(controller);
                return;
            }
            else if(k==ResourceKind.Berries||k==ResourceKind.CookedBerries||k==ResourceKind.DrinkingWater||k==ResourceKind.Bandage)
            {
                if(!TryApplyConsumable(v,k))return;
                return;
            }
            else return;
        }

        private bool TryApplyConsumable(SurvivalVitals v,ResourceKind kind)
        {
            if(!v||selected<0||selected>=Capacity||counts[selected]<=0||kinds[selected]!=kind)return false;
            float hunger=v.Hunger,thirst=v.Thirst,health=v.Health,bleeding=v.Bleeding;
            if(kind==ResourceKind.Berries || kind==ResourceKind.CookedBerries)
            {
                if(hunger>=100)return false;
                v.Nourish(kind == ResourceKind.CookedBerries ? 25 : 15, kind == ResourceKind.CookedBerries ? 5 : 3, 0);
            }
            else if(kind==ResourceKind.DrinkingWater)
            {
                if(thirst>=100)return false;
                v.Nourish(0,30,0);
            }
            else if(kind==ResourceKind.Bandage)
            {
                if(!v.Bandage())return false;
            }
            else return false;
            CommitConsumable(v,kind,hunger,thirst,health,bleeding);
            return true;
        }

        private bool SaveConsumableInventory()
        {
#if UNITY_EDITOR
            if(consumableSaveOverride!=null)return consumableSaveOverride();
#endif
            return SaveNow();
        }

        private void CommitConsumable(SurvivalVitals v,ResourceKind k,float hunger,float thirst,float health,float bleeding)
        {
                counts[selected]--;
                bool saved=SaveConsumableInventory();
                if(saved)return;
                counts[selected]++;
                v.Restore(health,hunger,thirst,v.Stamina);
                v.RestoreBleeding(bleeding);
                inventoryMessage="Не удалось сохранить расход предмета";
#if UNITY_EDITOR
                if(consumableSaveOverride!=null)throw new System.InvalidOperationException("Отказ записи не откатил употребление");
#endif
        }
#if UNITY_EDITOR
        internal void CheckConsumableCommit(SurvivalVitals v)
        {
            var oldKinds=(ResourceKind[])kinds.Clone();var oldCounts=(int[])counts.Clone();int oldSelected=selected;
            var old=(v.Health,v.Hunger,v.Thirst,v.Stamina,v.Bleeding);
            try
            {
                selected=0;kinds[0]=ResourceKind.Berries;counts[0]=2;v.Restore(70,50,40,100);v.RestoreBleeding(1);
                consumableSaveOverride=()=>false;CommitConsumable(v,ResourceKind.Berries,50,40,70,1);
                if(counts[0]!=2||v.Hunger!=50||v.Thirst!=40)throw new System.InvalidOperationException("Откат еды после отказа записи не выполнен");
                consumableSaveOverride=()=>true;CommitConsumable(v,ResourceKind.Berries,50,40,70,1);
                if(counts[0]!=1||v.Hunger!=65||v.Thirst!=43)throw new System.InvalidOperationException("Успешная запись еды не применена");

                kinds[0]=ResourceKind.DrinkingWater;counts[0]=2;v.Restore(70,50,40,100);
                consumableSaveOverride=()=>false;
                if(!TryApplyConsumable(v,ResourceKind.DrinkingWater)||counts[0]!=2||v.Thirst!=40)
                    throw new System.InvalidOperationException("Отказ записи воды не откатил предмет и жажду");
                consumableSaveOverride=()=>true;
                if(!TryApplyConsumable(v,ResourceKind.DrinkingWater)||counts[0]!=1||v.Thirst!=70||v.Hunger!=50)
                    throw new System.InvalidOperationException("Успешное употребление воды изменило неверные показатели");

                kinds[0]=ResourceKind.Bandage;counts[0]=2;v.Restore(60,40,30,100);v.RestoreBleeding(1.5f);
                consumableSaveOverride=()=>false;
                if(!TryApplyConsumable(v,ResourceKind.Bandage)||counts[0]!=2||v.Health!=60||v.Bleeding!=1.5f)
                    throw new System.InvalidOperationException("Отказ записи бинта не откатил лечение");
                consumableSaveOverride=()=>true;
                if(!TryApplyConsumable(v,ResourceKind.Bandage)||counts[0]!=1||v.Health!=85||v.Bleeding!=0)
                    throw new System.InvalidOperationException("Успешное лечение бинтом применено неверно");

                kinds[0]=ResourceKind.Berries;counts[0]=2;v.Restore(70,100,100,100);
                if(TryApplyConsumable(v,ResourceKind.Berries)||counts[0]!=2)
                    throw new System.InvalidOperationException("Ягода потрачена при полном насыщении");
                kinds[0]=ResourceKind.CookedBerries;v.Restore(70,50,40,100);
                if(!TryApplyConsumable(v,ResourceKind.CookedBerries)||counts[0]!=1||v.Hunger!=75||v.Thirst!=45)
                    throw new System.InvalidOperationException("Запечённые ягоды не применили пищевой эффект");
                kinds[0]=ResourceKind.DrinkingWater;
                if(TryApplyConsumable(v,ResourceKind.DrinkingWater)||counts[0]!=2)
                    throw new System.InvalidOperationException("Вода потрачена при полной жажде");
                kinds[0]=ResourceKind.Bandage;v.Restore(100,100,100,100);v.RestoreBleeding(0);
                if(TryApplyConsumable(v,ResourceKind.Bandage)||counts[0]!=2)
                    throw new System.InvalidOperationException("Бинт потрачен без необходимости лечения");
            }
            finally
            {
                consumableSaveOverride=null;oldKinds.CopyTo(kinds,0);oldCounts.CopyTo(counts,0);selected=oldSelected;
                v.Restore(old.Health,old.Hunger,old.Thirst,old.Stamina);v.RestoreBleeding(old.Bleeding);
            }
        }
        internal void CheckSleepingBagCommit(PlayerController controller)
        {
            if(!controller)throw new System.InvalidOperationException("Нет контроллера для проверки спальника");
            var oldKinds=(ResourceKind[])kinds.Clone();var oldCounts=(int[])counts.Clone();var oldWear=(int[])durability.Clone();
            int oldSelected=selected;bool oldReady=saveReady;int oldMode=SandboxNetwork.RequestedMode;
            var oldBag=(controller.HasBag,controller.BagPosition,controller.BagReadyAt);
            try
            {
                SandboxNetwork.RequestedMode=0;saveReady=true;selected=0;
                System.Array.Clear(kinds,0,Capacity);System.Array.Clear(counts,0,Capacity);System.Array.Clear(durability,0,Capacity);
                kinds[0]=ResourceKind.SleepingBag;counts[0]=2;
                controller.RemoveSpawnBag();
                consumableSaveOverride=()=>false;CommitSleepingBagPlacement(controller);
                if(counts[0]!=2||controller.HasBag)
                    throw new System.InvalidOperationException("Отказ записи не восстановил предмет и удалённый спальник");
                consumableSaveOverride=()=>true;CommitSleepingBagPlacement(controller);
                if(counts[0]!=1||!controller.HasBag)
                    throw new System.InvalidOperationException("Повтор размещения спальника не сохранил расход и новое место");
            }
            finally
            {
                consumableSaveOverride=null;oldKinds.CopyTo(kinds,0);oldCounts.CopyTo(counts,0);oldWear.CopyTo(durability,0);selected=oldSelected;saveReady=oldReady;SandboxNetwork.RequestedMode=oldMode;
                if(oldBag.HasBag)controller.RestoreBag(oldBag.BagPosition,oldBag.BagReadyAt);else controller.RemoveSpawnBag();
            }
        }
        internal void CheckDropInventoryCommit()
        {
            var oldKinds=(ResourceKind[])kinds.Clone(); var oldCounts=(int[])counts.Clone();
            var oldWear=(int[])durability.Clone(); int oldMove=moveFrom; bool oldReady=saveReady;
            int previousMode=SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode=0; saveReady=true;
                System.Array.Clear(kinds,0,Capacity); System.Array.Clear(counts,0,Capacity); System.Array.Clear(durability,0,Capacity);
                kinds[0]=ResourceKind.Wood; counts[0]=4; moveFrom=0;
                dropSaveOverride=()=>false;
                if(DropSelected()||counts[0]!=4)throw new System.InvalidOperationException("Отказ записи выброса изменил предметы");
                dropSaveOverride=()=>true;
                if(!DropSelected()||counts[0]!=0)throw new System.InvalidOperationException("Выброс не сохранил очищенный слот");
            }
            finally
            {
                dropSaveOverride=null; oldKinds.CopyTo(kinds,0); oldCounts.CopyTo(counts,0); oldWear.CopyTo(durability,0);
                moveFrom=oldMove; saveReady=oldReady; SandboxNetwork.RequestedMode=previousMode;
            }
        }
#endif
        private bool CommitSleepingBagPlacement(PlayerController controller)
        {
            if(!controller||controller.HasBag||counts[selected]<=0)return false;
            var previousBag=(controller.HasBag,controller.BagPosition,controller.BagReadyAt);
            if(!controller.PlaceSpawnBag())return false;
            counts[selected]--;
            if(SaveConsumableInventory())return true;
            counts[selected]++;
            if(previousBag.HasBag)controller.RestoreBag(previousBag.BagPosition,previousBag.BagReadyAt);
            else controller.RemoveSpawnBag();
            inventoryMessage="Не удалось сохранить размещение спального мешка";
            return false;
        }
        public bool HandleTouch(Vector2 point)
        {
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return true;
            point.y = Screen.height - point.y;
            if (GameplayMapOpen) return true;
            var hud = GameplayHudLayout.Current;
            if (!expanded && SandboxNetwork.RequestedMode == 0 && hud.MapHit(point)) return true;
            if (ToggleRect.Contains(point)) { if (expanded && (craftOpen || researchOpen)) { CloseCraftSearch(); craftOpen = false; researchOpen=false; } else Toggle(); return true; }
            if (CraftToggleRect.Contains(point)) { ToggleCraft(); return true; }
            var builder = GetComponent<HouseBuilder>();
            bool worldContext = !expanded && (!builder || !builder.Active);
            if (worldContext && PickupRect.Contains(point) && TryFieldInteraction()) return true;
            if (worldContext && NearStation(researchStations) && ResearchEntry.Contains(point)) { OpenResearch(); return true; }
            if (worldContext && NearStation(forgeStations) && ForgeEntry.Contains(point)) { OpenForgeCraft(); return true; }
            if(expanded && researchOpen){ResearchTouch(point);return true;}
            if (expanded && craftOpen && !activeStorage)
            {
                if (SandboxNetwork.CreativeMode && (grantOpen || CreativeCatalogButtonRect.Contains(point))) return true;
                CraftGridTouch(point);
                return true;
            }
            if (InventoryPanelOpen) return HandleInventoryPanelTap(point);
            for (int i = 0; i < HotbarSize; i++)
                if (SlotRect(i, false).Contains(point)) { SelectSlot(i); return true; }
            if (!expanded)
            {
                bool building = builder && builder.UsesCompactVitals;
                bool mirrored = MirroredHud;
                bool mobile = UsesTouchHud;
                if ((!building && !mobile && hud.Vitals.Contains(point)) ||
                    hud.Quickbar(mirrored, mobile).Contains(point) ||
                    hud.EquippedLabel(mirrored, mobile).Contains(point) ||
                    ((building || mobile) && hud.CompactVitals(mirrored, mobile).Contains(point)) ||
                    (jobs.Count > 0 && hud.QueueReadout(mirrored, mobile).Contains(point))) return true;
            }
            if (worldContext && HandleAccessTouch(point, builder)) return true;
            if (worldContext && hud.ClaimStatus.Contains(point))
            {
                var core = FindClaimTarget();
                if (core && claimContainers.TryGetValue(core, out var stock) && TryClaimReadout(core, stock, out _))
                    return true;
            }
            if (worldContext && ConsumableSelected && ConsumeRect.Contains(point)) { ConsumeSelected(); return true; }
            if (worldContext && !StationSelected && RestRect.Contains(point))
            {
                var rest = GetComponent<SurvivalVitals>();
                if (rest && (rest.Resting || rest.CanRestHere())) { RestSelected(); return true; }
            }
            if (worldContext && StorageOpenRect.Contains(point)) { var storage = FindStorage(); if (storage) { OpenStorage(storage); return true; } }
            if (worldContext && StationSelected)
            {
                bool rotate = StationRotateRect.Contains(point);
                bool magnet = MagnetRect.Contains(point);
                bool place = StationRect.Contains(point);
                if (rotate || magnet || place)
                {
                    if (stationTouchFrame == Time.frameCount) return true;
                    stationTouchFrame = Time.frameCount;
                    if (rotate) stationYaw = (stationYaw + 90f) % 360f;
                    else if (magnet) stationMagnet = !stationMagnet;
                    else if (stationValid && stationGhost && Equipped == ghostKind) PlaceStation();
                    return true;
                }
            }
            return expanded;
        }
        private void Update()
        {
            if (SandboxNetwork.Dedicated)
            {
                if (HostProfileReady)
                {
                    TickSmelt(Time.deltaTime, Time.unscaledTime);
                    TickUpkeep();
                    TickSave();
                }
                return;
            }
            if (SurvivalVitals.Waiting) return;
            UpdateInventoryKeyboard();
            UpdateCraftSearch();
            if (SandboxNetwork.RequestedMode == 2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady) || GamePause.Paused)
            {
                CancelInventoryPointer();
                CloseInventoryKeyboard();
                return;
            }
            RefreshStationGhost();
            TickCraft();
            if (selectedCraftQueue != null && !CraftJobSelectionValid()) ClearCraftJobSelection();
            TickSmelt(Time.deltaTime, Time.unscaledTime);
            TickPicking();
            TickUpkeep();
            TickSave();
            UpdateInventoryMouse();
            if (!MobileControls.TouchInput && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                !InventoryPanelOpen && (expanded || Cursor.lockState != CursorLockMode.Locked))
                HandleTouch(Mouse.current.position.ReadValue());
            if (researchOpen && !NearStation(researchStations)) { Toggle(); return; }
            var keyboard = Keyboard.current;
            if (keyboard == null || containerKeyboard != null || containerNameFocused || craftKeyboard != null || craftSearchFocused) return;
            if (expanded && craftOpen && grantOpen && SandboxNetwork.CreativeMode)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
                    grantOpen = false;
                return;
            }
            if(!expanded && keyboard.nKey.wasPressedThisFrame)OpenResearch();
            if(researchOpen && keyboard.escapeKey.wasPressedThisFrame){Toggle();return;}
            if (!expanded && keyboard.iKey.wasPressedThisFrame) UpgradeLock();
            if (!expanded && keyboard.lKey.wasPressedThisFrame) LockAction();
            if (!expanded && keyboard.yKey.wasPressedThisFrame) StartSmelt();
            if (keyboard.tabKey.wasPressedThisFrame) { if (expanded && (craftOpen || researchOpen)) { CloseCraftSearch(); craftOpen=false; researchOpen=false; } else Toggle(); }
            if (keyboard.cKey.wasPressedThisFrame) ToggleCraft();
            if(!expanded && StationSelected && keyboard.mKey.wasPressedThisFrame)stationMagnet=!stationMagnet;
            if (!expanded && StationSelected && keyboard.rKey.wasPressedThisFrame) stationYaw = (stationYaw + 90f) % 360f;
            if (!expanded && keyboard.oKey.wasPressedThisFrame) OpenStorage(FindStorage());
            if (!expanded && keyboard.pKey.wasPressedThisFrame && stationTouchFrame != Time.frameCount) PlaceStation();
            if(!expanded&&keyboard.vKey.wasPressedThisFrame)ConsumeSelected();
            if(!expanded&&keyboard.eKey.wasPressedThisFrame)RestSelected();
            if (!expanded && keyboard.fKey.wasPressedThisFrame && FieldKeyHasPriority)
            {
                lastFieldKeyFrame = Time.frameCount;
                TryFieldInteraction();
            }
            if (expanded && !craftOpen && !researchOpen && inventoryPointer == -1 && keyboard.deleteKey.wasPressedThisFrame) DropSelected();
            if (expanded && !craftOpen && !researchOpen && inventoryPointer == -1 && keyboard.hKey.wasPressedThisFrame) SplitSelected();
            if (expanded && craftOpen && keyboard.zKey.wasPressedThisFrame) { ClearCraftJobSelection(); Craft(ResourceKind.StoneAxe); }
            if (expanded && craftOpen && keyboard.xKey.wasPressedThisFrame) { ClearCraftJobSelection(); Craft(ResourceKind.StonePickaxe); }
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
            for (int i = 0; i < HotbarSize; i++)
                if (keyboard[keys[i]].wasPressedThisFrame) selected = i;
        }
        private float Cell => Mathf.Min(Screen.height * .105f, Screen.width / 13f);
        private Rect ToggleRect => GameplayHudLayout.Current.Tab(HudTab.Inventory);
        private bool MirroredHud => PlayerPrefs.GetInt("game.mobileRightHanded", 0) != 0;
        internal bool UsesTouchHud
        {
            get
            {
                var controls = GetComponent<MobileControls>();
                return Application.isMobilePlatform || (controls && controls.isActiveAndEnabled && controls.UsesTouchHud);
            }
        }
        internal bool GameplayMapOpen => soloMapOpen && !expanded && SandboxNetwork.RequestedMode == 0;
        internal bool HandleGameplayMapTouch(Vector2 point)
        {
            if (GameplayMapOpen && TapMap(point)) return true;
            if (expanded || SandboxNetwork.RequestedMode != 0 ||
                !GameplayHudLayout.Current.MapHit(new Vector2(point.x, Screen.height - point.y)))
                return false;
            ToggleSoloMap();
            return true;
        }

        private void ToggleSoloMap()
        {
            soloMapOpen = !soloMapOpen;
            if (soloMapOpen) BuildSoloMap();
        }

        private void DrawMapButton(string title)
        {
            var layout = GameplayHudLayout.Current;
            Rect rect = layout.Tab(HudTab.Map);
            var builder = GetComponent<HouseBuilder>();
            if (!soloMapOpen && (!builder || !builder.UsesCompactVitals))
            {
                if (!soloMapTexture) BuildSoloMap();
                if (soloMapTexture && soloMapTerrain)
                {
                    RevealSoloMap();
                    var position = SoloMapPoint(new Rect(0, 0, 1, 1), transform.position);
                    GameplayHud.MiniMap(layout.MiniMap, soloMapTexture, soloMapVisible, position);
                    DrawMiniMapPins(layout.MiniMap, soloMapTerrain);
                }
                GameplayHud.DrawCompass(layout.Compass, transform.forward);
            }
            if (UsesTouchHud) GameplayHud.Tab(rect, title, soloMapOpen, "map");
            else if (GameplayHud.Button(rect, title, "map", soloMapOpen)) ToggleSoloMap();
        }

        private Rect SlotRect(int i, bool grid) => !grid && !expanded
            ? GameplayHudLayout.Current.QuickSlot(i, MirroredHud, UsesTouchHud)
            : InventoryPanel.InventorySlot(i);
        private bool grantOpen;
        private int grantQuantity = 100;
        private Vector2 grantScroll;
        private string grantSearch = "";
        private string grantFilter = "";
        private static readonly ResourceKind[] GrantItems =
            (ResourceKind[])System.Enum.GetValues(typeof(ResourceKind));
        private static readonly int[] SandboxCatalogGrantQuantities = { 1, 10, 100, 1000 };

        private static bool MatchesGrantSearch(string name, string filter) =>
            filter.Length == 0 || (!string.IsNullOrEmpty(name) &&
                name.IndexOf(filter, System.StringComparison.CurrentCultureIgnoreCase) >= 0);

        private static Rect CreativeCatalogButtonRect
        {
            get
            {
                return GameplayHudLayout.Current.Tab(HudTab.Build);
            }
        }

        private void DrawCreativeCatalog()
        {
            var safe = GameplayHudLayout.Current.Safe;
            var panel = CraftPanel.Card;
            GameplayHud.Panel(panel);
            GUILayout.BeginArea(new Rect(panel.x + 6f, panel.y + 6f, panel.width - 12f, panel.height - 12f));
            // Keep the list stable between IMGUI layout and repaint events.
            if (Event.current.type == EventType.Layout && grantFilter != grantSearch.Trim())
            {
                grantFilter = grantSearch.Trim();
                grantScroll = Vector2.zero;
            }
            float rowHeight = Mathf.Max(28f, safe.height * .064f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Поиск", GUILayout.ExpandWidth(false));
            grantSearch = GUILayout.TextField(grantSearch, 64, GUILayout.ExpandWidth(true), GUILayout.MinHeight(rowHeight));
            if (GUILayout.Button("Сбросить", GUILayout.ExpandWidth(false), GUILayout.MinHeight(rowHeight)))
            {
                grantSearch = "";
                GUI.FocusControl(null);
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            foreach (int quantity in SandboxCatalogGrantQuantities)
                if (GUILayout.Button((grantQuantity == quantity ? "✓ " : "") + quantity, GUILayout.MinHeight(rowHeight))) grantQuantity = quantity;
            if (GUILayout.Button("Назад", GUILayout.MinHeight(rowHeight)))
            {
                GUI.FocusControl(null);
                grantOpen = false;
            }
            GUILayout.EndHorizontal();
            grantScroll = GUILayout.BeginScrollView(grantScroll);
            bool found = false;
            foreach (ResourceKind kind in GrantItems)
            {
                var item = ItemCatalog.Get(kind);
                if (item == null || !MatchesGrantSearch(item.Name, grantFilter)) continue;
                found = true;
                int available = Mathf.Min(grantQuantity, FreeFor(kind));
                string action = available <= 0 ? "Нет места" :
                    available < grantQuantity ? $"+{available} из {grantQuantity}" : $"+{available}";
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && available > 0 && saveReady;
                Rect cell = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                    GUILayout.Height(rowHeight * 1.24f), GUILayout.ExpandWidth(true));
                cell.yMin += 2f; cell.yMax -= 2f;
                bool clicked = GUI.Button(cell, GUIContent.none, GUIStyle.none);
                if (Event.current.type == EventType.Repaint)
                {
                    IslandArt.DrawStill(cell, ArtSurface.InventoryAction, IslandArt.State(GUI.enabled));
                    Rect body = DrawInlineItemArt(cell, kind);
                    GameplayHud.Label(new Rect(body.x, body.y, body.width * .65f, body.height),
                        item.Name + "  ·  " + Count(kind), rowHeight * .39f, IslandTheme.TextColor, TextAnchor.MiddleLeft);
                    GameplayHud.Label(new Rect(body.x + body.width * .65f, body.y, body.width * .33f, body.height),
                        action, rowHeight * .37f, GUI.enabled ? IslandTheme.Accent : IslandTheme.MutedText, TextAnchor.MiddleRight);
                }
                GUI.enabled = enabled;
                if (clicked) TryGrantSandboxItem(kind, grantQuantity);
            }
            if (!found) GUILayout.Label("Ничего не найдено. Измените запрос или сбросьте поиск.");
            GUILayout.EndScrollView();
            GUILayout.Label(inventoryMessage ?? "");
            GUILayout.EndArea();
        }
        private bool TryGrantSandboxItem(ResourceKind kind, int amount)
        {
            if (!SandboxNetwork.CreativeMode || !saveReady || amount <= 0) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            bool saved = false;
            try
            {
                int added = Add(kind, amount);
                if (added == 0)
                {
                    inventoryMessage = "Нет свободного места";
                    return false;
                }
#if UNITY_EDITOR
                saved = grantSaveOverride != null ? grantSaveOverride() : SaveNow();
#else
                saved = SaveNow();
#endif
                if (!saved)
                {
                    inventoryMessage = "Не удалось сохранить выдачу предмета";
                    return false;
                }
                inventoryMessage = added < amount
                    ? $"Получено: {added} из {amount}. Больше нет места"
                    : "Получено: " + added;
                return true;
            }
            finally
            {
                if (!saved)
                {
                    oldKinds.CopyTo(kinds, 0);
                    oldCounts.CopyTo(counts, 0);
                    oldWear.CopyTo(durability, 0);
                }
            }
        }
#if UNITY_EDITOR
        internal System.Func<bool> grantSaveOverride;
        internal void CheckSandboxGrantSave()
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            string oldMessage = inventoryMessage;
            if (!MatchesGrantSearch("Каменный топор", "ТОП") ||
                !MatchesGrantSearch("Камень", "") || MatchesGrantSearch("Камень", "топор"))
                throw new System.InvalidOperationException("Ошибка поиска в каталоге песочницы");
            var oldOverride = grantSaveOverride;
            bool oldReady = saveReady; int oldMode = SandboxNetwork.RequestedMode;
            try
            {
                System.Array.Clear(kinds, 0, kinds.Length); System.Array.Clear(counts, 0, counts.Length);
                System.Array.Clear(durability, 0, durability.Length);
                saveReady = true; SandboxNetwork.RequestedMode = 1;
                grantSaveOverride = () => false;
                if (TryGrantSandboxItem(ResourceKind.Wood, 7) || Count(ResourceKind.Wood) != 0)
                    throw new System.InvalidOperationException("Отказ записи выдачи оставил предмет в инвентаре");
                int writes = 0; grantSaveOverride = () => { writes++; return true; };
                if (!TryGrantSandboxItem(ResourceKind.Wood, 7) || writes != 1 || Count(ResourceKind.Wood) != 7)
                    throw new System.InvalidOperationException("Повтор выдачи не сохранил ровно семь предметов");

                int limit = Limit(ResourceKind.Wood);
                for (int slot = 0; slot < Capacity; slot++)
                {
                    kinds[slot] = ResourceKind.Wood;
                    counts[slot] = limit;
                }
                counts[0]--;
                if (FreeFor(ResourceKind.Wood) != 1 || FreeFor(ResourceKind.Stone) != 0)
                    throw new System.InvalidOperationException("Каталог неверно учитывает остаток места в стопке");
                var failure = new System.IO.IOException("Проверка отката выдачи");
                grantSaveOverride = () => throw failure;
                try
                {
                    TryGrantSandboxItem(ResourceKind.Wood, 10);
                    throw new System.InvalidOperationException("Не вызвано сохранение частичной выдачи");
                }
                catch (System.IO.IOException ex) when (object.ReferenceEquals(ex, failure)) { }
                if (counts[0] != limit - 1)
                    throw new System.InvalidOperationException("Исключение при записи оставило предмет в инвентаре");
                grantSaveOverride = () => { writes++; return true; };
                if (!TryGrantSandboxItem(ResourceKind.Wood, 10) || counts[0] != limit || writes != 2 ||
                    !inventoryMessage.Contains("1 из 10"))
                    throw new System.InvalidOperationException("Ошибка частичной выдачи в последний свободный слот");
                if (FreeFor(ResourceKind.Wood) != 0 || TryGrantSandboxItem(ResourceKind.Wood, 1) || writes != 2)
                    throw new System.InvalidOperationException("Полный инвентарь вызвал лишнюю запись");
            }
            finally
            {
                inventoryMessage = oldMessage;
                grantSaveOverride = oldOverride;
                oldKinds.CopyTo(kinds, 0); oldCounts.CopyTo(counts, 0); oldWear.CopyTo(durability, 0);
                saveReady = oldReady; SandboxNetwork.RequestedMode = oldMode;
            }
        }
#endif
        private void OnGUI()
        {
            if (SurvivalVitals.Waiting) return;
            using var theme = IslandTheme.UseGuiSkin();
            ObserveInventoryFeedback();
            if (!InventoryPanelOpen || GamePause.Paused) dragVisual = false;
            if (profileConflict)
            {
                var hud = GameplayHudLayout.Current;
                var notice = new Rect(hud.Vitals.xMax + hud.Gap, hud.Vitals.y,
                    hud.Network.xMin - hud.Vitals.xMax - hud.Gap * 2f, hud.Unit * .115f);
                string message = stationRecoveryMessage != null ? stationRecoveryMessage :
                    recoveryFailed ? "Профиль не восстановлен. Запись и подбор отключены.\nПроверьте соединение и войдите снова." :
                    "Конфликт сохранений. Игра идёт локально.\nПодбор и синхронизация профиля приостановлены.";
                SystemArtwork.Notice(notice, message, NoticeTone.Error, hud.Unit * .024f, errorFeedback.Sample(message));
            }
            if(GamePause.Paused) { inventoryWindow.Reset(); mapWindow.Reset(); accessWindow.Reset(); return; }
            Rect mapFrame = new GameplayMapLayout(IslandSafeArea.GuiArea).Frame;
            if (GameplayMapOpen)
            {
                inventoryWindow.Reset();
                accessWindow.Reset();
                using (new IslandMotion.AlphaScope(mapWindow.Sample(1, mapFrame, Time.unscaledTime)))
                    DrawSoloMap();
                DrawMapButton("Закрыть карту");
                return;
            }
            var network = GetComponent<SandboxNetwork>();
            if (network && network.GameplayMapOpen) { inventoryWindow.Reset(); mapWindow.Reset(); accessWindow.Reset(); return; }
            mapWindow.DrawExit(mapWindow.Sample(0, mapFrame, Time.unscaledTime), shade: false);
            var builder = GetComponent<HouseBuilder>();
            bool worldContext = !expanded && (!builder || !builder.Active);
            if (worldContext) DrawClaimStatus();
            if (worldContext) DrawLock(builder);
            else accessWindow.Reset();
            var panel = InventoryPanel;
            Rect windowFrame = Rect.MinMaxRect(panel.Backing(panel.Equipment).xMin, panel.Backing(panel.Equipment).yMin,
                panel.Backing(panel.Pack).xMax, panel.Footer.yMax);
            windowFrame.xMax = Mathf.Max(windowFrame.xMax, panel.Backing(panel.Side).xMax);
            int view = !expanded ? 0 : researchOpen ? 3 : craftOpen && !activeStorage ? 2 : 1;
            if (view == 2 || view == 3)
                windowFrame = CraftPanel.Card;
            float windowAlpha = inventoryWindow.Sample(view, windowFrame, Time.unscaledTime);
            if (expanded)
            {
                using var fade = new IslandMotion.AlphaScope(windowAlpha);
                Tint(new Rect(0,0,Screen.width,Screen.height),IslandTheme.Overlay);
            }
            else inventoryWindow.DrawExit(windowAlpha);
            bool packActive = expanded && !craftOpen && !researchOpen;
            GameplayHud.Tab(ToggleRect, packActive ? "Закрыть" : "Инвентарь", packActive, packActive ? "close" : "bag");
            GameplayHud.Tab(CraftToggleRect, craftOpen ? "Закрыть крафт" : "Крафт", craftOpen, craftOpen ? "close" : "hammer");
            if (!expanded && (!builder || !builder.UsesCompactVitals)) DrawQueueStrip(false);
            if(expanded && researchOpen)
            {
                using var fade = new IslandMotion.AlphaScope(windowAlpha);
                DrawResearch();
                return;
            }
            if(expanded && craftOpen && !activeStorage)
            {
                using var fade = new IslandMotion.AlphaScope(windowAlpha);
                if (SandboxNetwork.CreativeMode)
                {
                    if (grantOpen) { DrawCreativeCatalog(); return; }
                    if (GameplayHud.Button(CreativeCatalogButtonRect, "Каталог", "plus"))
                    {
                        CloseCraftSearch();
                        ClearCraftJobSelection();
                        grantSearch = grantFilter = "";
                        grantScroll = Vector2.zero;
                        inventoryMessage = "";
                        grantOpen = true;
                        return;
                    }
                }
                DrawCraftGrid();
                return;
            }
            if (worldContext && Event.current.type == EventType.Repaint)
            {
                bool nearResearch = NearStation(researchStations);
                bool nearForge = NearStation(forgeStations);
                Rect researchEntry = ResearchEntry;
                Rect forgeEntry = ForgeEntry;
                if (nearResearch)
                    StationArtwork.Command(researchEntry, "Исследовать",
                        "research", StationArtwork.State(researchEntry));
                if (nearForge)
                    StationArtwork.Command(forgeEntry, "Кузница", "forge", StationArtwork.State(forgeEntry));
                var storage = FindStorage();
                if (storage)
                {
                    bool claim = claimContainers.ContainsKey(storage);
                    bool allowed = (!claim || CanAccessClaim(storage)) && CanOpenLock(storage);
                    string caption = !allowed ? (claim && !CanAccessClaim(storage) ? "Нет доступа к сердцу" : "Заперто") :
                        claim ? "Сердце" : furnaceStates.ContainsKey(storage) ? "Печь" : "Ящик";
                    string glyph = !allowed ? "locked" : claim ? "claim" : furnaceStates.ContainsKey(storage) ? "furnace" : "box";
                    StationArtwork.Command(StorageOpenRect, caption, glyph, StationArtwork.State(StorageOpenRect, allowed));
                }
                if (StationSelected)
                {
                    bool touch = UsesTouchHud;
                    if (touch)
                    {
                        HudArtwork.Placement(StationRect, StationRotateRect, stationValid && stationGhost);
                        Rect info = GameplayHudLayout.Current.StationAction(0);
                        IslandArt.DrawStill(info, ArtSurface.HudHint);
                        GameplayHud.Label(info, stationStatus, info.height * .405f,
                            stationValid ? CraftArtwork.Ready : CraftArtwork.Missing, emphasis: true);
                    }
                    else
                    {
                        ConstructionArtwork.Command(StationRect, "Установить [P]", stationStatus,
                            "tool_place", ConstructionArtwork.State(StationRect, stationValid), stationValid ? CraftArtwork.Ready : CraftArtwork.Missing);
                        ConstructionArtwork.Command(StationRotateRect, "Повернуть [R]",
                            $"{stationYaw:F0}°", "tool_rotate", ConstructionArtwork.State(StationRotateRect));
                    }
                    ConstructionArtwork.Command(MagnetRect, touch ? "Привязка" : "Привязка [M]",
                        stationMagnet ? "Включена" : "Выключена", "tool_place",
                        ConstructionArtwork.State(MagnetRect, active: stationMagnet));
                }
                if (ConsumableSelected)
                {
                    string action = Equipped == ResourceKind.SleepingBag ? "Разместить" : "Использовать";
                    HudArtwork.ContextAction(ConsumeRect, "hand", action + (UsesTouchHud ? "" : " [V]"));
                }
                var vitals = GetComponent<SurvivalVitals>();
                if (vitals && !StationSelected && (vitals.Resting || vitals.CanRestHere()))
                {
                    HudArtwork.ContextAction(RestRect, "energy",
                        (vitals.Resting ? "Встать" : "Отдых") + (UsesTouchHud ? "" : " [E]"),
                        enabled: true, active: vitals.Resting);
                }
                DrawFieldAction();
            }
            if (expanded)
            {
                using var fade = new IslandMotion.AlphaScope(windowAlpha);
                DrawInventoryPanel();
            }
            else
            {
                DrawGameplayHotbar();
                if (worldContext && !profileConflict) DrawGainNotice();
            }
            if (SandboxNetwork.RequestedMode == 0)
            {
                RevealSoloMap();
                if (!expanded) DrawMapButton("Карта • " + SoloMapSquare(transform.position));
            }
        }
        private void DrawSlot(int i, bool grid)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect rect = SlotRect(i, grid);
            bool dragging = pointerDragged && pointerCount > 0;
            bool source = dragging && pointerSlot == i;
            bool hovered = dragging && !source && rect.Contains(pointerPosition);
            bool target = hovered && InventoryDestinationCompatible(i);
            DrawItemTile(rect, kinds[i], counts[i], durability[i], counts[i] > 0, i == selected, i == moveFrom || source || target,
                pressed: inventoryPointer != -1 && pointerSlot == i && !pointerDragged, gainFeedback: true,
                quick: i < HotbarSize, source: source, number: i < HotbarSize ? i + 1 : 0);
            if (hovered) InventoryArtwork.Destination(rect, target);
        }
    }
}
