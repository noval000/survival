using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        [SerializeField] private bool testStarterResources = true;
        private float nextSave;
        private float nextCraftProgressSave;
        private bool saveReady, preserveBackup, recoveryFailed;
        public bool SaveReady=>saveReady;
#if UNITY_EDITOR
        internal bool EditorSaveReady
        {
            get => saveReady;
            set => saveReady = value;
        }
#endif
        internal bool HostProfileLoading => databaseBusy && !saveReady && !recoveryFailed && !profileConflict;
        internal bool HostProfileReady => SaveReady && !RecoveryBlocked && !recoveryFailed && !profileConflict;

#if UNITY_EDITOR
        internal void CheckDropStartup(DropPersistence drops, string path)
        {
            databaseBusy = true;
            drops.CheckProfileRejection(this, () =>
            {
                databaseBusy = false;
                recoveryFailed = true;
            }, path);
            recoveryFailed = false;
            databaseBusy = true;
            drops.CheckProfileRejection(this, () =>
            {
                databaseBusy = false;
                saveReady = profileConflict = true;
            }, path);
            saveReady = profileConflict = false;
            databaseBusy = true;
            drops.CheckProfileSuccess(this, () =>
            {
                databaseBusy = false;
                saveReady = true;
            }, path);
            saveReady = false;
            CheckWorldStartup(path);
        }

        private void CheckWorldStartup(string prefix)
        {
            var gatherer = gameObject.AddComponent<ResourceGatherer>();
            var node = gameObject.AddComponent<ResourceNode>();
            void CheckBlockedActions(ResourcePersistence resources)
            {
                if (LocalWorldReady || SpendWood(1) || SpendBuildingMaterial(ResourceKind.Stone, 1) ||
                    SpendConcreteMaterials(1, 1))
                    throw new InvalidOperationException("Строительство без допуска острова");
                gatherer.CheckBlockedImpact(this, resources, node);
                CheckConsumableCommit(GetComponent<SurvivalVitals>());
                CheckBlockedConsumable();
                CheckStationTimers(false);
            }

            int previous = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 1;
                foreach (string outcome in new[] { "failure", "conflict", "success" })
                {
                    var root = new GameObject("Проверка загрузки острова LAN");
                    try
                    {
                        var houses = root.AddComponent<HouseBuilder>();
                        var nodes = root.AddComponent<ResourcePersistence>();
                        string buildings = prefix + outcome + ".buildings";
                        string resources = prefix + outcome + ".resources";
                        databaseBusy = true;
                        var first = houses.LoadHostBuildings(this, buildings);
                        var second = nodes.LoadHostResources(this, resources);
                        if (!first.MoveNext() || !second.MoveNext() || !houses.Startup.Waiting ||
                            !nodes.Startup.Waiting || houses.Ready || nodes.Ready || nodes.NodesInitialized)
                            throw new InvalidOperationException("Пропущено ожидание профиля острова");
                        CheckBlockedActions(nodes);
                        root.SendMessage("OnApplicationPause", true);
                        if (File.Exists(buildings) || File.Exists(resources))
                            throw new InvalidOperationException("Запись острова до допуска профиля");

                        databaseBusy = false;
                        recoveryFailed = outcome == "failure";
                        profileConflict = outcome == "conflict";
                        saveReady = !recoveryFailed;
                        bool accepted = outcome == "success";
                        if (second.MoveNext() || first.MoveNext() || houses.Startup.Waiting ||
                            nodes.Startup.Waiting || houses.Ready != accepted || nodes.Ready != accepted ||
                            nodes.NodesInitialized != accepted ||
                            File.Exists(resources) != accepted)
                            throw new InvalidOperationException("Ошибка допуска, генерации или загрузки ресурсов");
                        if (accepted)
                        {
                            // The files are ready, but the LAN transport has not started yet.
                            CheckBlockedActions(nodes);
                            SandboxNetwork.RequestedMode = 2;
                            CheckStationTimers(false);
                            SandboxNetwork.RequestedMode = 0;
                            CheckStationTimers(true);
                            SandboxNetwork.RequestedMode = 1;
                            houses.SaveBuildings();
                            if (!File.Exists(buildings)) throw new InvalidOperationException("Нет файла построек");
                            profileConflict = true;
                            nodes.CheckBlockedResourceSave();
                        }
                        CheckBlockedActions(nodes);
                        root.SendMessage("OnApplicationPause", true);
                        root.SendMessage("OnApplicationQuit");
                        foreach (string path in new[] { buildings, resources })
                            if (File.Exists(path) != accepted || File.Exists(path + ".bak") || File.Exists(path + ".tmp"))
                                throw new InvalidOperationException("Запись острова после отказа профиля");
                    }
                    finally
                    {
                        databaseBusy = recoveryFailed = profileConflict = saveReady = false;
                        DestroyImmediate(root);
                    }
                }
            }
            finally { SandboxNetwork.RequestedMode = previous; }
        }

        private void CheckBlockedConsumable()
        {
            var vitals=GetComponent<SurvivalVitals>();if(!vitals)vitals=gameObject.AddComponent<SurvivalVitals>();
            var oldKinds=(ResourceKind[])kinds.Clone();var oldCounts=(int[])counts.Clone();int oldSelected=selected;
            var old=(vitals.Health,vitals.Hunger,vitals.Thirst,vitals.Stamina,vitals.Bleeding);
            try
            {
                selected=0;kinds[0]=ResourceKind.Berries;counts[0]=2;vitals.Restore(70,50,40,100);
                ConsumeSelected();
                if(counts[0]!=2||vitals.Hunger!=50||vitals.Thirst!=40)throw new InvalidOperationException("Еда использована без допуска мира");
            }
            finally
            {
                oldKinds.CopyTo(kinds,0);oldCounts.CopyTo(counts,0);selected=oldSelected;
                vitals.Restore(old.Health,old.Hunger,old.Thirst,old.Stamina);vitals.RestoreBleeding(old.Bleeding);
            }
        }

        private void CheckStationTimers(bool advance)
        {
            CheckManualStorage(advance);
            CheckLocalLocks(advance);
            var idle = new FurnaceState();
            idle.storage.kinds[0] = ResourceKind.IronOre;
            idle.storage.kinds[1] = ResourceKind.Wood;
            idle.storage.counts[0] = 10;
            idle.storage.counts[1] = 5;
            var paid = new FurnaceState { running = true, remaining = 1 };
            var output = new GameObject("Проверка допуска печи");
            var previous = (smelting, smeltRemaining, nextUpkeep, retryFurnacesAt);
            try
            {
                furnaceStates.Add(gameObject, idle);
                furnaceStates.Add(output, paid);
                smelting = true;
                smeltRemaining = 2;
                nextUpkeep = -1;
                retryFurnacesAt = 0;
                int writes = 0;
                TickSmelt(1, 1, () => { writes++; return true; });
                if (advance)
                {
                    if (writes != 1 || smeltRemaining != 1 || !furnaceStates[gameObject].running ||
                        furnaceStates[gameObject].storage.counts[0] != 0 ||
                        furnaceStates[output].storage.counts[2] != 5)
                        throw new InvalidOperationException("Плавка не запущена в одиночной игре");
                    return;
                }

                TickUpkeep();
                if (nextUpkeep != -1 || writes != 0 || smeltRemaining != 2 || paid.remaining != 1 ||
                    furnaceStates[gameObject] != idle || furnaceStates[output] != paid ||
                    idle.storage.counts[0] != 10 || idle.storage.counts[1] != 5 || paid.storage.counts[2] != 0)
                    throw new InvalidOperationException("Изменение печи или запуск содержания без допуска");
            }
            finally
            {
                (smelting, smeltRemaining, nextUpkeep, retryFurnacesAt) = previous;
                furnaceStates.Remove(gameObject);
                furnaceStates.Remove(output);
                DestroyImmediate(output);
            }
        }

        internal void CheckHostAdmission(GameObject host)
        {
            CheckConsumableCommit(GetComponent<SurvivalVitals>() ?? gameObject.AddComponent<SurvivalVitals>());
            SandboxNetwork.CheckAdmission(host, "профиль и станции", this);
            databaseBusy = true;
            SandboxNetwork.CheckAdmission(host, "профиль и станции", this, () =>
            {
                databaseBusy = false;
                recoveryFailed = true;
            });
            recoveryFailed = false;
            databaseBusy = true;
            SandboxNetwork.CheckAdmission(host, null, this, () => saveReady = true);
            SandboxNetwork.CheckStationSync(host, this);
            SandboxNetwork.CheckWorldChanges(host);
            // A background PUT must not close a valid session.
            SandboxNetwork.CheckAdmission(host, null, this);
            databaseBusy = false;
            SandboxNetwork.CheckAdmission(host, null, this, invalidate: BlockProfileSync);
            SandboxNetwork.CheckAdmission(host, "профиль и станции", this);
            saveReady = false;
        }
#endif
        private string SavePath =>
#if UNITY_EDITOR
            testProfilePath ??
#endif
            Path.Combine(PersistencePaths.RootDirectory, (SandboxNetwork.RequestedMode!=0?"sandbox-":"")+
                (Authenticated ? "player-"+databasePlayer+"-" : "player-")+gameObject.scene.name+"-v1.json");
        private string LegacySavePath => Path.Combine(PersistencePaths.RootDirectory,
            (SandboxNetwork.RequestedMode!=0?"sandbox-":"")+(Authenticated ? "player-"+databasePlayer+"-v1.json" : "player-v1.json"));

        [Serializable]
        private sealed class SaveData
        {
            public int version = 1;
            public bool syncBlocked;
            public long profileRevision;
            public long hostSequence, syncedHostSequence;
            public string hostReceipt;
            public string profileAttempt, syncedPickups;
            // Receipt for the single in-flight solo harvest journal.
            public string harvestReceipt;
            public List<PickupTransaction> pickups;
            public bool hasVitals;
            public bool hasDeathPosition;
            public Vector3 deathPosition;
            // Optional in v1 saves; non-empty records are an uncommitted death transaction.
            public List<DeathDropRecord> deathDrops;
            public bool[] exploredMap;
            public List<FieldRecord> expeditions;
            public float bleeding;
            public bool hasBag;
            public Vector3 bagPosition;
            public long bagReadyAt;
            public float health,hunger,thirst,stamina;
            public ResourceKind[] kinds;
            public int[] counts, durability;
            public int selected;
            // Worn gear: -1 for an empty slot, otherwise the GearKind value. Optional
            // in v1 saves; omitted entries mean "nothing equipped".
            public int[] equippedGear;
            public ResourceKind[] queue;
            public bool[] legacyLockpick;
            public ResourceKind[] learned;
            public StationRecord[] stations;
            public string stationScene, syncedStations;
            public bool smelting;
            public float smeltRemaining;
            public float remaining;
            public bool hasPosition;
            public Vector3 position;
            public float yaw;
            public string scene;
        }

        [Serializable]
        private sealed class StationRecord
        {
            public ResourceKind kind;
            public Vector3 position;
            public float yaw;
            public string containerName;
            public StorageData storage;
            public FurnaceState furnace;
            public int claimHp;
            public LockData lockData;
            public ClaimAccess access;
            public ClaimStock claimStock;
        }

        [Serializable] private sealed class StationWorld {public StationRecord[] stations; public bool claimUpgrade1; public bool claimToggle1; public bool claimLock1; public bool claimPlace1; public bool claimTransfer1; public bool furnaceTransfer1; public bool boxPut1; public bool boxIdentity1; public bool boxLock1; public bool boxToggle1; public bool boxUpgrade1;}
        internal string BoxIdentityPath => SavePath + ".box-key";
        internal bool HostSupportsClaimTransfer { get; private set; }
        internal bool HostSupportsFurnaceTransfer { get; private set; }
        internal bool HostSupportsBoxUpgrade { get; private set; }
        internal bool HostSupportsBoxToggle { get; private set; }
        internal bool HostSupportsClaimUpgrade { get; private set; }
        internal bool HostSupportsClaimToggle { get; private set; }
        internal bool HostSupportsClaimLock { get; private set; }
        internal bool HostSupportsClaimPlacement { get; private set; }
        internal bool HostSupportsBoxLock { get; private set; }
        internal bool HostSupportsIdentity { get; private set; }
        internal bool HostSupportsDeposits { get; private set; }
        [Serializable] private sealed class StationDelta {public List<StationRecord> upserts=new();public List<string> removals=new();}
        private static string StationKey(StationRecord r)=>FormattableString.Invariant($"{(int)r.kind}:{r.position.x:F2}:{r.position.y:F2}:{r.position.z:F2}");
        private const int MaxStations = 500;

        // Check components directly: squaring a finite, very large coordinate can overflow.
        private static bool ValidStationTransform(StationRecord record) => record != null &&
            Enum.IsDefined(typeof(ResourceKind), record.kind) &&
            IsFinite(record.position.x) && IsFinite(record.position.y) && IsFinite(record.position.z) &&
            Mathf.Abs(record.position.x) <= 100000f && Mathf.Abs(record.position.y) <= 100000f &&
            Mathf.Abs(record.position.z) <= 100000f && IsFinite(record.yaw) && Mathf.Abs(record.yaw) <= 360000f;

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static Dictionary<string, StationRecord> StationIndex(StationRecord[] records)
        {
            if (records == null || records.Length > MaxStations) return null;
            var index = new Dictionary<string, StationRecord>(records.Length);
            foreach (var record in records)
                if (!ValidStationTransform(record) || !index.TryAdd(StationKey(record), record)) return null;
            return index;
        }

        public string NetworkStations()
        {
            if (!saveReady) return null;
            var records = CaptureStations();
            if (StationIndex(records) == null) return null;
            var json = JsonUtility.ToJson(new StationWorld { claimUpgrade1 = true, claimToggle1 = true, claimLock1 = true, claimPlace1 = true, claimTransfer1 = true, furnaceTransfer1 = true, boxPut1 = true, boxIdentity1 = true, boxLock1 = true, boxToggle1 = true, boxUpgrade1 = true, stations = records });
            return SandboxNetwork.FitsWorldMessage(json) ? json : null;
        }
        private const int MaxStationChanges = 100;
        public string StationChanges(string before,string after)
        {
            if (!SandboxNetwork.FitsWorldMessage(before) || !SandboxNetwork.FitsWorldMessage(after)) return null;
            var old = StationIndex(JsonUtility.FromJson<StationWorld>(before)?.stations);
            var current = StationIndex(JsonUtility.FromJson<StationWorld>(after)?.stations);
            if (old == null || current == null) return null;
            var delta = new StationDelta();
            foreach(var p in current)if(!old.TryGetValue(p.Key,out var r)||JsonUtility.ToJson(r)!=JsonUtility.ToJson(p.Value))delta.upserts.Add(p.Value);
            foreach(var p in old)if(!current.ContainsKey(p.Key))delta.removals.Add(p.Key);
            int count = delta.upserts.Count + delta.removals.Count;
            return count == 0 || count > MaxStationChanges ? null : JsonUtility.ToJson(delta);
        }
        // Only mutate the temporary index. A key may occur once across both lists.
        private static StationRecord[] MergeStationChanges(StationRecord[] records, string json)
        {
            if (!SandboxNetwork.FitsWorldMessage(json)) return null;
            var delta = new StationDelta { upserts = null, removals = null };
            JsonUtility.FromJsonOverwrite(json, delta);
            if (delta.upserts == null || delta.removals == null) return null;
            int count = delta.upserts.Count + delta.removals.Count;
            if (count == 0 || count > MaxStationChanges) return null;

            var state = StationIndex(records);
            if (state == null) return null;
            var changed = new HashSet<string>();
            foreach (var key in delta.removals)
                if (string.IsNullOrEmpty(key) || !changed.Add(key) || !state.TryGetValue(key, out var removed) ||
                    removed.kind == ResourceKind.WoodenStorage || removed.kind == ResourceKind.Furnace || removed.kind == ResourceKind.ClaimCore || !state.Remove(key)) return null;
            foreach (var record in delta.upserts)
            {
                if (record == null) return null;
                string key = StationKey(record);
                if (!changed.Add(key)) return null;
                // Only the host can mutate an existing box, including its lock.
                if (record.kind == ResourceKind.WoodenStorage &&
                    (state.ContainsKey(key) || !string.IsNullOrEmpty(record.lockData?.owner) || record.storage?.counts == null ||
                     Array.Exists(record.storage.counts, amount => amount != 0))) return null;
                // Client placement must never import inventory or a prepaid batch.
                if (record.kind == ResourceKind.Furnace)
                {
                    var oven = record.furnace;
                    if (state.ContainsKey(key) || oven?.storage?.counts == null || oven.running ||
                        oven.remaining != 0 || Array.Exists(oven.storage.counts, amount => amount != 0)) return null;
                }
                if (record.kind == ResourceKind.ClaimCore) return null;
                state[key] = record;
            }
            if (state.Count > MaxStations) return null;
            var result = new List<StationRecord>(state.Values).ToArray();
            var snapshot = JsonUtility.ToJson(new StationWorld { claimUpgrade1 = true, claimToggle1 = true, claimLock1 = true, claimPlace1 = true, claimTransfer1 = true, furnaceTransfer1 = true, boxPut1 = true, boxIdentity1 = true, boxLock1 = true, boxToggle1 = true, boxUpgrade1 = true, stations = result });
            // RestoreStations normalizes nested objects. Keep live storage and timers isolated.
            return SandboxNetwork.FitsWorldMessage(snapshot)
                ? JsonUtility.FromJson<StationWorld>(snapshot).stations : null;
        }

#if UNITY_EDITOR
        internal void CheckStationSave()
        {
            var table = new GameObject("Проверка сохранения станций");
            researchStations.Add(table);
            try
            {
                string before = NetworkStations();
                var delta = new StationDelta();
                delta.removals.Add(StationKey(CaptureStations()[0]));
                string json = JsonUtility.ToJson(delta);
                int attempts = 0;
                bool Persist(StationRecord[] candidate)
                {
                    attempts++;
                    if (candidate.Length != 0 || !table.activeSelf || NetworkStations() != before)
                        throw new InvalidOperationException("Сцена изменена до записи станций");
                    return attempts == 2;
                }
                if (ApplyStationChanges(json, Persist) || attempts != 1 || !table.activeSelf ||
                    researchStations[0] != table || NetworkStations() != before)
                    throw new InvalidOperationException("Отказ записи изменил станцию");
                if (!ApplyStationChanges(json, Persist) || attempts != 2 || CaptureStations().Length != 0 ||
                    ApplyStationChanges(json, Persist) || attempts != 2)
                    throw new InvalidOperationException("Ошибка повтора удаления станции");
            }
            finally
            {
                if (researchStations.Remove(table) && table) DestroyImmediate(table);
            }
        }

        internal void CheckStationMerge()
        {
            StationRecord Table(int x) => new StationRecord
            {
                kind = ResourceKind.ResearchTable, position = new Vector3(x, 0, 0)
            };
            var original = new[] { Table(1), Table(2) };
            var delta = new StationDelta();
            void Reject()
            {
                if (MergeStationChanges(original, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Принята неверная дельта станций");
            }

            Reject();
            if (StationIndex(new[] { Table(1), new StationRecord { kind = ResourceKind.ResearchTable,
                    position = new Vector3(float.MaxValue, 0, 0) } }) != null ||
                StationIndex(new[] { Table(1), new StationRecord { kind = ResourceKind.ResearchTable,
                    position = new Vector3(100001f, 0, 0) } }) != null ||
                StationIndex(new[] { Table(1), new StationRecord { kind = ResourceKind.ResearchTable,
                    position = Vector3.zero, yaw = float.NaN } }) != null ||
                StationIndex(new[] { Table(1), new StationRecord { kind = ResourceKind.ResearchTable,
                    position = Vector3.zero, yaw = 360001f } }) != null ||
                StationIndex(new[] { Table(1), new StationRecord { kind = ResourceKind.ResearchTable,
                    position = new Vector3(100000f, -100000f, 100000f), yaw = 360000f } }) == null)
                throw new InvalidOperationException("Некорректная геометрия станции прошла проверку");
            string key = StationKey(original[0]);
            delta.removals.Add(key);
            delta.removals.Add(key);
            Reject();
            delta.removals[1] = StationKey(Table(3));
            Reject();
            delta.removals.RemoveAt(1);
            delta.upserts.Add(Table(1));
            Reject();
            delta.upserts.Clear();
            for (int i = 2; i <= 100; i++) delta.upserts.Add(Table(i));
            delta.upserts[0].yaw = 45;
            delta.upserts.Add(Table(101));
            Reject();
            delta.upserts.RemoveAt(99);
            delta.upserts[98] = Table(2);
            Reject();
            delta.upserts[98] = Table(100);
            string valid = JsonUtility.ToJson(delta);
            var merged = StationIndex(MergeStationChanges(original, valid));
            if (merged == null || merged.Count != 99 || merged.ContainsKey(key) ||
                merged[StationKey(original[1])].yaw != 45 || original[1].yaw != 0 ||
                !merged.ContainsKey(StationKey(Table(100))) ||
                MergeStationChanges(new[] { Table(1), Table(1) }, valid) != null)
                throw new InvalidOperationException("Ошибка повтора смешанной дельты станций");

            delta = new StationDelta();
            var box = new StationRecord { kind = ResourceKind.WoodenStorage, storage = new StorageData(),
                lockData = new LockData { owner = "local-player" } };
            delta.upserts.Add(box);
            Reject();
            box.lockData = null;
            if (MergeStationChanges(original, JsonUtility.ToJson(delta)) == null)
                throw new InvalidOperationException("Отклонён пустой ящик без замка");

            var full = new StationRecord[MaxStations];
            for (int i = 0; i < full.Length; i++) full[i] = Table(i);
            delta = new StationDelta();
            delta.upserts.Add(Table(MaxStations));
            if (MergeStationChanges(full, JsonUtility.ToJson(delta)) != null)
                throw new InvalidOperationException("Превышен предел станций");
        }
#endif

        internal bool ApplyStationChanges(string json) =>
            SandboxNetwork.RequestedMode == 1 && ApplyStationChanges(json, candidate => SaveNow(null, candidate));

        private bool ApplyStationChanges(string json, Func<StationRecord[], bool> persist)
        {
            if (!HostProfileReady) return false;
            var records = MergeStationChanges(CaptureStations(), json);
            return records != null && RestoreStations(records, persist);
        }

        public bool ApplyNetworkStations(string json)
        {
            if (!saveReady || !SandboxNetwork.FitsWorldMessage(json)) return false;
            try
            {
                var state = JsonUtility.FromJson<StationWorld>(json);
                if (StationIndex(state?.stations) == null) return false;
                RestoreStations(state.stations);
                HostSupportsDeposits = state.boxPut1;
                HostSupportsIdentity = state.boxIdentity1;
                HostSupportsBoxLock = state.boxIdentity1 && state.boxLock1;
                HostSupportsBoxToggle = HostSupportsBoxLock && state.boxToggle1;
                HostSupportsClaimTransfer = state.claimTransfer1 && HostSupportsIdentity && HostSupportsDeposits;
                HostSupportsClaimLock = HostSupportsClaimTransfer && state.claimLock1;
                HostSupportsClaimToggle = HostSupportsClaimLock && state.claimToggle1;
                HostSupportsClaimUpgrade = HostSupportsClaimToggle && state.claimUpgrade1;
                HostSupportsClaimPlacement = HostSupportsClaimTransfer && state.claimPlace1;
                HostSupportsFurnaceTransfer = state.furnaceTransfer1 && HostSupportsIdentity && HostSupportsDeposits;
                HostSupportsBoxUpgrade = HostSupportsBoxToggle && state.boxUpgrade1;
                return true;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidDataException) { return false; }
        }
        private StationRecord[] CaptureStations() =>
            CaptureStations(researchStations, forgeStations, furnaceStates, claimCores,
                claimHealth, claimAccess, claimStocks, claimContainers, storages, GetLock);

        private StationRecord[] CaptureStationsWithout(GameObject removed) =>
            CaptureStations(researchStations, forgeStations, furnaceStates,
                claimCores.FindAll(core => core && core != removed),
                Filter(claimHealth, removed), Filter(claimAccess, removed), Filter(claimStocks, removed),
                Filter(claimContainers, removed), storages, root => root == removed ? null : GetLock(root));

        private StationRecord[] CaptureStationsWithoutClaims(ISet<GameObject> removed)
        {
            var retained = claimCores.FindAll(core => core && !removed.Contains(core));
            var health = new Dictionary<GameObject, int>(claimHealth);
            var access = new Dictionary<GameObject, ClaimAccess>(claimAccess);
            var stocks = new Dictionary<GameObject, ClaimStock>(claimStocks);
            var containers = new Dictionary<GameObject, StorageData>(claimContainers);
            var filteredLocks = new Dictionary<GameObject, LockData>(locks);
            foreach (var core in removed)
            {
                health.Remove(core); access.Remove(core); stocks.Remove(core); containers.Remove(core); filteredLocks.Remove(core);
            }
            return CaptureStations(researchStations, forgeStations, furnaceStates, retained,
                health, access, stocks, containers, storages,
                root => filteredLocks.TryGetValue(root, out var data) ? data : null);
        }

#if UNITY_EDITOR
        private static bool CheckStationRemovalSnapshot(StationRecord[] records, GameObject removed)
        {
            if (records == null || removed == null) return false;
            string removedKey = StationKey(new StationRecord { kind = ResourceKind.ClaimCore, position = removed.transform.position });
            return System.Array.FindIndex(records, record => record != null && StationKey(record) == removedKey) < 0;
        }
#endif

        private static Dictionary<GameObject, T> Filter<T>(Dictionary<GameObject, T> source, GameObject removed)
        {
            var result = new Dictionary<GameObject, T>(source);
            result.Remove(removed);
            return result;
        }

        private static StationRecord[] CaptureStations(
            List<GameObject> researchStations, List<GameObject> forgeStations,
            Dictionary<GameObject, FurnaceState> furnaceStates, List<GameObject> claimCores,
            Dictionary<GameObject, int> claimHealth, Dictionary<GameObject, ClaimAccess> claimAccess,
            Dictionary<GameObject, ClaimStock> claimStocks, Dictionary<GameObject, StorageData> claimContainers,
            Dictionary<GameObject, StorageData> storages, Func<GameObject, LockData> readLock)
        {
            var records = new List<StationRecord>();
            CaptureStationList(researchStations, ResourceKind.ResearchTable, records);
            CaptureStationList(forgeStations, ResourceKind.WeaponForge, records);
            foreach (var pair in furnaceStates) if (pair.Key) records.Add(new StationRecord { kind=ResourceKind.Furnace, position=pair.Key.transform.position, yaw=pair.Key.transform.eulerAngles.y, containerName=NormalizeContainerName(pair.Key.name, DefaultContainerName(ResourceKind.Furnace)), furnace=pair.Value });
            foreach (var core in claimCores)
                if (core) records.Add(new StationRecord { kind = ResourceKind.ClaimCore, position = core.transform.position, yaw = core.transform.eulerAngles.y, containerName=NormalizeContainerName(core.name, DefaultContainerName(ResourceKind.ClaimCore)), claimHp = claimHealth[core], access = claimAccess[core], claimStock = claimStocks[core], storage = claimContainers[core], lockData = readLock(core) });
            foreach (var pair in storages)
                if (pair.Key) records.Add(new StationRecord { kind = ResourceKind.WoodenStorage, position = pair.Key.transform.position, yaw = pair.Key.transform.eulerAngles.y, containerName=NormalizeContainerName(pair.Key.name, DefaultContainerName(ResourceKind.WoodenStorage)), storage = pair.Value, lockData = readLock(pair.Key) });
            return records.ToArray();
        }

        private static void CaptureStationList(List<GameObject> stations, ResourceKind kind, List<StationRecord> records)
        {
            foreach (var station in stations)
                if (station) records.Add(new StationRecord {
                    kind = kind, position = station.transform.position, yaw = station.transform.eulerAngles.y
                });
        }

        private static void RemoveStationRoot(GameObject root)
        {
            root.SetActive(false);
            if (Application.isPlaying) Destroy(root);
            else DestroyImmediate(root);
        }

        private bool RestoreStations(StationRecord[] records, Func<StationRecord[], bool> persist = null)
        {
            if (records == null) return false;
            var created = new List<GameObject>();
            var tables = new List<GameObject>();
            var forges = new List<GameObject>();
            var restoredFurnaces = new List<GameObject>();
            var restoredFurnaceStates = new Dictionary<GameObject,FurnaceState>();
            var cores = new List<GameObject>();
            var restoredLocks = new Dictionary<GameObject, LockData>();
            var restoredAccess = new Dictionary<GameObject, ClaimAccess>();
            var restoredHealth = new Dictionary<GameObject, int>();
            var restoredContainers = new Dictionary<GameObject, StorageData>();
            var restoredStocks = new Dictionary<GameObject, ClaimStock>();
            var boxes = new Dictionary<GameObject, StorageData>();
            try
            {
                foreach (var record in records)
                {
                    if (!ValidStationTransform(record) || (record.kind != ResourceKind.ResearchTable && record.kind != ResourceKind.WeaponForge && record.kind != ResourceKind.WoodenStorage && record.kind != ResourceKind.ClaimCore && record.kind != ResourceKind.Furnace))
                        throw new InvalidDataException("Некорректная станция");
                    var root = CreateStationVisual(record.kind);
                    if (!root) throw new InvalidDataException("Модель станции не найдена");
                    if (record.kind == ResourceKind.WoodenStorage || record.kind == ResourceKind.ClaimCore || record.kind == ResourceKind.Furnace)
                        root.name = NormalizeContainerName(record.containerName, DefaultContainerName(record.kind));
                    created.Add(root);
                    var renderers = root.GetComponentsInChildren<Renderer>();
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    var box = root.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = bounds.size;
                    root.transform.SetPositionAndRotation(record.position, Quaternion.Euler(0, record.yaw, 0));
                    if (record.kind == ResourceKind.WoodenStorage)
                    {
                        var storage = record.storage;
                        if (storage == null || storage.counts == null || !IsValidBoxCapacity(storage.counts.Length))
                            throw new InvalidDataException("Некорректная вместимость ящика");
                        ValidateStoredSlots(storage, storage.counts.Length, null, "ящик");
                        boxes.Add(root, storage);
                        restoredLocks.Add(root, record.lockData);
                    }
                    else if (record.kind == ResourceKind.ClaimCore)
                    {
                        cores.Add(root);
                        restoredLocks.Add(root, record.lockData);
                        var access = record.access ?? new ClaimAccess { owner = databasePlayer };
                        if (string.IsNullOrWhiteSpace(access.owner)) throw new InvalidDataException("Некорректный владелец");
                        restoredAccess.Add(root, access);
                        restoredHealth.Add(root, record.claimHp == 0 ? 250 : Mathf.Clamp(record.claimHp, 1, 250));
                        var stock = record.claimStock ?? new ClaimStock();
                        if (float.IsNaN(stock.wood) || float.IsInfinity(stock.wood) || float.IsNaN(stock.stone) || float.IsInfinity(stock.stone))
                            throw new InvalidDataException("Некорректные запасы");
                        var container = record.storage ?? new StorageData(20);
                        if (record.storage == null)
                        {
                            int slot = 0;
                            foreach (var kind in new[] { ResourceKind.Wood, ResourceKind.Stone })
                            {
                                int remaining = Mathf.CeilToInt(Mathf.Clamp(kind == ResourceKind.Wood ? stock.wood : stock.stone, 0, 3000));
                                while (remaining > 0)
                                {
                                    int n = Mathf.Min(remaining, Limit(kind));
                                    container.kinds[slot] = kind; container.counts[slot++] = n; remaining -= n;
                                }
                            }
                            stock = new ClaimStock();
                        }
                        ValidateStoredSlots(container, 20, null, "сердце");
                        stock.wood = Mathf.Clamp(stock.wood, 0, .999999f);
                        stock.stone = Mathf.Clamp(stock.stone, 0, .999999f);
                        stock.metal = float.IsNaN(stock.metal) || float.IsInfinity(stock.metal) ? 0 : Mathf.Clamp(stock.metal,0,.999999f);
                        restoredStocks.Add(root, stock);
                        restoredContainers.Add(root, container);
                    }
                    else if (record.kind == ResourceKind.Furnace)
                    {
                        var state=record.furnace ?? new FurnaceState();
                        if (record.furnace == null) FurnaceKinds.CopyTo(state.storage.kinds, 0);
                        var slots=state.storage;
                        ValidateStoredSlots(slots, 4, FurnaceKinds, "печь", state.running);
                        if (slots.counts[0] > 0 && slots.counts[2] > 0 &&
                            ((slots.kinds[0] == ResourceKind.Berries && slots.kinds[2] != ResourceKind.CookedBerries) ||
                             (slots.kinds[0] == ResourceKind.IronOre && slots.kinds[2] != ResourceKind.Metal)))
                            throw new InvalidDataException("Несовместимый результат печи");
                        if (float.IsNaN(state.remaining)||float.IsInfinity(state.remaining)) throw new InvalidDataException("Некорректный таймер печи");
                        state.remaining=Mathf.Clamp(state.remaining,0,30);
                        restoredFurnaces.Add(root); restoredFurnaceStates.Add(root,state);
                    }
                    else (record.kind == ResourceKind.ResearchTable ? tables : forges).Add(root);
                }
                if (persist != null)
                {
                    // Persist exactly what the next snapshot will capture, including migrated storage.
                    LockData ReadLock(GameObject root) =>
                        restoredLocks.TryGetValue(root, out var data) && ValidLock(data) ? data : null;
                    var candidate = CaptureStations(tables, forges, restoredFurnaceStates, cores,
                        restoredHealth, restoredAccess, restoredStocks, restoredContainers, boxes, ReadLock);
                    if (StationIndex(candidate) == null ||
                        !SandboxNetwork.FitsWorldMessage(JsonUtility.ToJson(new StationWorld { claimUpgrade1 = true, claimToggle1 = true, claimLock1 = true, claimPlace1 = true, claimTransfer1 = true, furnaceTransfer1 = true, boxPut1 = true, boxIdentity1 = true, boxLock1 = true, boxToggle1 = true, boxUpgrade1 = true, stations = candidate })) ||
                        !persist(candidate))
                        return false;
                }
                created.Clear();
            }
            finally
            {
                foreach (var root in created) RemoveStationRoot(root);
            }
            foreach (var root in researchStations) if (root) { RemoveStationRoot(root); }
            foreach (var root in forgeStations) if (root) { RemoveStationRoot(root); }
            foreach (var root in storages.Keys) if (root) { ForgetLock(root); RemoveStationRoot(root); }
            storages.Clear();
            foreach (var pair in boxes) storages.Add(pair.Key, pair.Value);
            activeStorage = null;
            foreach (var root in claimCores) if (root) { ForgetLock(root); RemoveStationRoot(root); }
            claimCores.Clear();
            claimCores.AddRange(cores);
            claimContainers.Clear();
            foreach (var pair in restoredContainers) claimContainers.Add(pair.Key, pair.Value);
            claimStocks.Clear();
            foreach (var pair in restoredStocks) claimStocks.Add(pair.Key, pair.Value);
            claimAccess.Clear();
            foreach (var pair in restoredAccess) claimAccess.Add(pair.Key, pair.Value);
            foreach (var pair in restoredLocks) RestoreLock(pair.Key, pair.Value);
            claimHealth.Clear();
            foreach (var pair in restoredHealth) claimHealth.Add(pair.Key, pair.Value);
            researchStations.Clear();
            forgeStations.Clear();
            researchStations.AddRange(tables);
            forgeStations.AddRange(forges);
            foreach (var root in furnaces) if (root) { RemoveStationRoot(root); }
            furnaces.Clear(); furnaces.AddRange(restoredFurnaces);
            furnaceStates.Clear(); foreach (var pair in restoredFurnaceStates) furnaceStates.Add(pair.Key,pair.Value);
            return true;
        }

        private static void ValidateStoredSlots(StorageData storage, int size, ResourceKind[] expected, string label, bool preserveEmptyPrimary = false)
        {
            if (storage == null || storage.kinds == null || storage.counts == null || storage.durability == null ||
                storage.kinds.Length != size || storage.counts.Length != size || storage.durability.Length != size ||
                (expected != null && expected.Length != size))
                throw new InvalidDataException("Некорректные данные: " + label);
            for (int i = 0; i < size; i++)
            {
                var kind = storage.kinds[i];
                int count = storage.counts[i], wear = storage.durability[i];
                // Older empty furnace slots inherited ResourceKind's zero value (Wood).
                // Normalize empty legacy slots; populated input/output slots may use a recipe alternative.
                if (expected != null && count == 0 && !(preserveEmptyPrimary && i == 0)) storage.kinds[i] = kind = expected[i];
                if (!Enum.IsDefined(typeof(ResourceKind), kind) ||
                    (expected != null && !(i == 0 ? kind == ResourceKind.IronOre || kind == ResourceKind.Berries :
                        i == 2 ? kind == ResourceKind.Metal || kind == ResourceKind.CookedBerries : kind == expected[i])) || count < 0 || count > Limit(kind))
                    throw new InvalidDataException("Некорректный слот: " + label);
                int maxWear = IsTool(kind) ? ItemCatalog.Get(kind).Durability : 0;
                if (wear < 0 || wear > maxWear || (count > 0 && IsTool(kind) && wear == 0))
                    throw new InvalidDataException("Некорректная прочность: " + label);
            }
        }

        private static bool IsValidBoxCapacity(int size) => size == 12 || size == 30 || size == 48;

        internal static void CheckStoredSlotValidation()
        {
            var box = new StorageData(12);
            ValidateStoredSlots(box, 12, null, "ящик");
            ValidateStoredSlots(new StorageData(30), 30, null, "ящик 30 слотов");
            ValidateStoredSlots(new StorageData(48), 48, null, "ящик 48 слотов");
            if (!IsValidBoxCapacity(12) || !IsValidBoxCapacity(30) || !IsValidBoxCapacity(48) || IsValidBoxCapacity(13))
                throw new InvalidOperationException("Некорректная проверка уровней вместимости ящика");
            box.kinds[0] = ResourceKind.Stone; box.counts[0] = 4;
            ValidateStoredSlots(box, 12, null, "ящик");
            box.kinds[1] = ResourceKind.StonePickaxe; box.counts[1] = 1; box.durability[1] = 10;
            ValidateStoredSlots(box, 12, null, "ящик");
            void Reject(StorageData value, int size, ResourceKind[] expected, string label)
            {
                try { ValidateStoredSlots(value, size, expected, label); }
                catch (InvalidDataException) { return; }
                throw new InvalidOperationException("Не отклонён повреждённый слот контейнера: " + label);
            }
            var badWear = new StorageData(12); badWear.kinds[0] = ResourceKind.Stone; badWear.durability[0] = 1;
            Reject(badWear, 12, null, "прочность ресурса");
            var missingToolWear = new StorageData(12); missingToolWear.kinds[0] = ResourceKind.StonePickaxe; missingToolWear.counts[0] = 1;
            Reject(missingToolWear, 12, null, "прочность инструмента");
            var emptyTool = new StorageData(12); emptyTool.kinds[0] = ResourceKind.StonePickaxe; emptyTool.durability[0] = 10;
            ValidateStoredSlots(emptyTool, 12, null, "ящик legacy с остаточной прочностью");
            var badFurnace = new StorageData(4); badFurnace.kinds[0] = ResourceKind.Wood; badFurnace.counts[0] = 1;
            Reject(badFurnace, 4, FurnaceKinds, "тип слота печи");
            var legacyFurnace = new StorageData(4);
            ValidateStoredSlots(legacyFurnace, 4, FurnaceKinds, "пустые legacy-слоты печи");
            for (int i = 0; i < 4; i++)
                if (legacyFurnace.kinds[i] != FurnaceKinds[i]) throw new InvalidOperationException("Не нормализован пустой слот печи");
            Reject(new StorageData(11), 12, null, "размер массива");
            Reject(new StorageData(30), 12, null, "несовпадающий размер массива");
        }

        private void InitializeLocalSave()
        {
            bool hasCurrent = File.Exists(SavePath) || File.Exists(SavePath + ".bak");
            bool migratingLegacy = !hasCurrent && LegacySavePath != SavePath &&
                (File.Exists(LegacySavePath) || File.Exists(LegacySavePath + ".bak"));
            string[] candidates = hasCurrent
                ? new[] { SavePath, SavePath + ".bak" }
                : migratingLegacy ? new[] { LegacySavePath, LegacySavePath + ".bak" }
                : new[] { SavePath, SavePath + ".bak" };
            if (File.Exists(candidates[0]) || File.Exists(candidates[1]))
            {
                foreach (string path in candidates)
                {
                    if (!File.Exists(path)) continue;
                    try
                    {
                        var local = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                        if (migratingLegacy)
                        {
                            // A scene-less legacy profile cannot safely be assigned to an
                            // arbitrary island. Preserve it until its scene is established.
                            if (string.IsNullOrEmpty(local.scene))
                                throw new InvalidDataException("Старое сохранение не содержит сцены; миграция остановлена для защиты прогресса");
                            if (local.scene != gameObject.scene.name)
                            {
                                BlockStationRecovery(new StationSceneMismatch(local.scene));
                                return;
                            }
                        }
                        Restore(local);
                        preserveBackup = path != SavePath;
                        saveReady = true;
                        EnsureTestSupplies();
                        if (!SaveNow())
                        {
                            saveReady = false;
                            recoveryFailed = true;
                            return;
                        }
                        return;
                    }
                    // A valid island in another scene must never fall back to an older .bak.
                    catch (StationSceneMismatch e) { BlockStationRecovery(e); return; }
                    catch (Exception e) { Debug.LogWarning("Cannot restore " + path + ": " + e.Message); }
                }
                Debug.LogError("Сохранение повреждено. Запись отключена для защиты данных.");
                EnsureTestSupplies();
                return;
            }
            if (SandboxNetwork.Dedicated)
            {
                string seed = Path.Combine(PersistencePaths.RootDirectory, "stations-seed.json");
                var state = JsonUtility.FromJson<StationWorld>(File.ReadAllText(seed));
                if (state?.stations == null || !RestoreStations(state.stations)) return;
                saveReady = true;
                if (!SaveNow()) saveReady = false;
                return;
            }
            GrantStarterTool();
            EnsureTestSupplies();
            saveReady = true;
            SaveNow();
        }

        private void EnsureTestSupplies()
        {
            if (!testStarterResources || SandboxNetwork.Dedicated || SandboxNetwork.RequireSecureGameTransport) return;
            GrantStarterTool();
            Add(ResourceKind.Wood, Mathf.Max(0, 1000 - Count(ResourceKind.Wood)));
            Add(ResourceKind.Stone, Mathf.Max(0, 1000 - Count(ResourceKind.Stone)));
        }

        private List<CraftRecipe> ValidateInventory(SaveData data)
        {
            if (data == null || data.version != 1 || data.kinds == null ||
                data.counts == null || data.durability == null ||
                data.kinds.Length != Capacity || data.counts.Length != Capacity ||
                data.durability.Length != Capacity)
                throw new InvalidDataException("Invalid inventory format");
            if (data.profileRevision < 0 || data.hostSequence < 0 || data.syncedHostSequence < 0 ||
                data.hostSequence < data.syncedHostSequence ||
                (data.hostSequence == 0 ? !string.IsNullOrEmpty(data.hostReceipt) :
                    !Guid.TryParseExact(data.hostReceipt, "N", out _)) ||
                (!string.IsNullOrEmpty(data.profileAttempt) && !Guid.TryParseExact(data.profileAttempt, "N", out _)) ||
                (!string.IsNullOrEmpty(data.syncedPickups) && !IsProfileStamp(data.syncedPickups)) ||
                (!string.IsNullOrEmpty(data.syncedStations) && !IsProfileStamp(data.syncedStations)))
                throw new InvalidDataException("Повреждены метаданные синхронизации профиля");
            // Validate optional world state before Restore mutates stations, player
            // transforms, vitals, bags, or inventory. Older v1 saves may omit it.
            if (data.hasBag && !data.hasPosition)
                throw new InvalidDataException("Положение спального мешка не связано со сценой профиля");
            if (data.hasPosition && (string.IsNullOrWhiteSpace(data.scene) ||
                !Finite(data.position.x) || !Finite(data.position.y) || !Finite(data.position.z) ||
                !Finite(data.yaw) || Math.Abs(data.yaw) > 360000f))
                throw new InvalidDataException("Повреждена позиция игрока");
            if (data.hasBag && (!Finite(data.bagPosition.x) || !Finite(data.bagPosition.y) ||
                !Finite(data.bagPosition.z) || data.bagReadyAt < 0))
                throw new InvalidDataException("Повреждено сохранение спального мешка");
            if (data.hasDeathPosition && (!Finite(data.deathPosition.x) ||
                !Finite(data.deathPosition.y) || !Finite(data.deathPosition.z)))
                throw new InvalidDataException("Повреждена точка смерти");
            if (data.deathDrops != null)
            {
                if (data.deathDrops.Count > Capacity * 100)
                    throw new InvalidDataException("Слишком большой журнал смерти");
                var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var drop in data.deathDrops)
                    if (drop == null || !Guid.TryParseExact(drop.id, "N", out _) || !ids.Add(drop.id) ||
                        !Enum.IsDefined(typeof(ResourceKind), drop.kind) || drop.count <= 0 || drop.count > 1000 ||
                        !Finite(drop.position.x) || !Finite(drop.position.y) || !Finite(drop.position.z) ||
                        drop.durability < -1 || drop.durability > 1000000 || drop.expiresAt <= 0)
                        throw new InvalidDataException("Повреждён журнал смерти");
            }
            if (!FieldRecord.Valid(data.expeditions)) throw new InvalidDataException("Повреждены данные локаций");
            if (data.exploredMap != null && data.exploredMap.Length != 100)
                throw new InvalidDataException("Повреждена карта исследования");
            if (data.hasVitals && (!Finite(data.health) || data.health < 0 || data.health > 100 ||
                !Finite(data.hunger) || data.hunger < 0 || data.hunger > 100 ||
                !Finite(data.thirst) || data.thirst < 0 || data.thirst > 100 ||
                !Finite(data.stamina) || data.stamina < 0 || data.stamina > 100 ||
                !Finite(data.bleeding) || data.bleeding < 0 || data.bleeding > 3))
                throw new InvalidDataException("Повреждено сохранение показателей выживания");
            if (data.syncedHostSequence < 0 || data.hostSequence < data.syncedHostSequence ||
                (data.hostSequence == 0 ? !string.IsNullOrEmpty(data.hostReceipt) :
                    !Guid.TryParseExact(data.hostReceipt, "N", out _)))
                throw new InvalidDataException("Повреждена квитанция подбора хоста");
            // Older v1 saves have no pickup journal.
            if (data.pickups != null && data.pickups.Count > 0)
            {
                var endpoints = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in data.pickups)
                {
                    if (entry == null || !entry.IsValidClientRecord() || !endpoints.Add(entry.Endpoint))
                        throw new InvalidDataException("Повреждён журнал подбора");
                    bool placeHost = entry.Endpoint.StartsWith("claim-place-host:", StringComparison.Ordinal);
                    bool placement = placeHost || entry.Endpoint.StartsWith("claim-place-client:", StringComparison.Ordinal);
                    if (placement && (entry.Kind != ResourceKind.ClaimCore || entry.Capacity != 1 ||
                        entry.Durability != 0 || !ReadPlacement(entry.Id, out _, out _) ||
                        (placeHost && (!entry.Settled || !entry.Endpoint.EndsWith("/" + entry.Owner.ToString("x16"), StringComparison.Ordinal)))))
                        throw new InvalidDataException("Повреждена квитанция установки сердца");
                    bool coreHost = entry.Endpoint.StartsWith("claim-lock-host:", StringComparison.Ordinal);
                    bool coreLock = coreHost || entry.Endpoint.StartsWith("claim-lock-client:", StringComparison.Ordinal);
                    if (coreHost && !entry.Endpoint.EndsWith("/" + entry.Owner.ToString("x16"), StringComparison.Ordinal))
                        throw new InvalidDataException("Повреждена квитанция замка сердца");
                    bool lockHost = coreHost || entry.Endpoint.StartsWith("box-lock-host:", StringComparison.Ordinal);
                    bool lockOperation = coreLock || lockHost || entry.Endpoint.StartsWith("box-lock-client:", StringComparison.Ordinal);
                    if (lockOperation && (entry.Kind != ResourceKind.Metal || !ValidLockCommand(entry.Capacity) ||
                        (entry.Count != 0 && entry.Count != entry.Capacity) || entry.Durability != 0 ||
                        (lockHost && !entry.Settled)))
                        throw new InvalidDataException("Повреждена квитанция операции с замком");
                    bool boxHost = entry.Endpoint.StartsWith("box-host:", StringComparison.Ordinal);
                    bool depositHost = entry.Endpoint.StartsWith("box-put-host:", StringComparison.Ordinal);
                    bool claimHost = entry.Endpoint.StartsWith("claim-host:", StringComparison.Ordinal);
                    bool claimPutHost = entry.Endpoint.StartsWith("claim-put-host:", StringComparison.Ordinal);
                    bool claim = claimHost || entry.Endpoint.StartsWith("claim-client:", StringComparison.Ordinal);
                    bool claimPut = claimPutHost || entry.Endpoint.StartsWith("claim-put-client:", StringComparison.Ordinal);
                    bool ovenHost = entry.Endpoint.StartsWith("furnace-host:", StringComparison.Ordinal);
                    bool fuelHost = entry.Endpoint.StartsWith("furnace-put-host:", StringComparison.Ordinal);
                    bool oven = ovenHost || entry.Endpoint.StartsWith("furnace-client:", StringComparison.Ordinal);
                    bool fuel = fuelHost || entry.Endpoint.StartsWith("furnace-put-client:", StringComparison.Ordinal);
                    if (((ovenHost || fuelHost || claimHost || claimPutHost) && (!entry.Settled ||
                        !entry.Endpoint.EndsWith("/" + entry.Owner.ToString("x16"), StringComparison.Ordinal))) ||
                        ((oven || fuel) && entry.Durability != 0))
                        throw new InvalidDataException("Повреждена квитанция станции");
                    bool deposit = claimPut || fuel || depositHost || entry.Endpoint.StartsWith("box-put-client:", StringComparison.Ordinal);
                    if (deposit ? !ValidDeposit(entry.Kind, entry.Capacity, entry.ReservedWear) ||
                        (entry.Count > 0 && entry.Durability != entry.ReservedWear) : entry.ReservedWear != 0)
                        throw new InvalidDataException("Повреждён резерв ящика");
                    if (placement || claim || oven || lockOperation || deposit || boxHost || entry.Endpoint.StartsWith("box-client:", StringComparison.Ordinal))
                    {
                        if ((depositHost && (entry.Endpoint != DepositHostEndpoint(entry.Owner) || !entry.Settled)) ||
                            (boxHost && (entry.Endpoint != BoxHostEndpoint(entry.Owner) || !entry.Settled)) ||
                            entry.Pending == entry.Settled || entry.Overflow != 0 ||
                            (entry.Count == 0 && entry.Durability != 0))
                            throw new InvalidDataException("Повреждена квитанция ящика");
                    }
                }
            }
            var restoredJobs = new List<CraftRecipe>();
            int queueLength = data.queue == null ? 0 : data.queue.Length;
            if (data.legacyLockpick != null && data.legacyLockpick.Length > queueLength)
                throw new InvalidDataException("Invalid legacy craft flags");
            if (data.queue != null)
            {
                if (data.queue.Length > QueueLimit) throw new InvalidDataException("Invalid queue");
                for (int i=0;i<data.queue.Length;i++)
                {
                    var kind=data.queue[i];
                    bool legacy=data.legacyLockpick==null || (i<data.legacyLockpick.Length && data.legacyLockpick[i]);
                    if (legacy && kind != ResourceKind.Lockpick)
                        throw new InvalidDataException("Invalid legacy craft recipe flag");
                    var recipe = kind==ResourceKind.Lockpick && legacy ? new CraftRecipe(kind,20,20,seconds:1800f) : RecipeCatalog.Get(kind);
                    if (recipe == null) throw new InvalidDataException("Unknown recipe");
                    restoredJobs.Add(recipe);
                }
            }
            if (!Finite(data.remaining) || data.remaining < 0 ||
                (restoredJobs.Count > 0 && data.remaining > restoredJobs[0].Seconds) ||
                (restoredJobs.Count == 0 && data.remaining != 0))
                throw new InvalidDataException("Invalid craft timer");
            if (data.selected < 0 || data.selected >= HotbarSize)
                throw new InvalidDataException("Повреждён выбранный слот быстрого доступа");
            if (!Finite(data.smeltRemaining) || data.smeltRemaining < 0 || data.smeltRemaining > 30f ||
                (!data.smelting && data.smeltRemaining != 0))
                throw new InvalidDataException("Повреждён таймер плавки");
            if (data.learned != null)
            {
                var learned = new HashSet<ResourceKind>();
                foreach (var kind in data.learned)
                    if (!Enum.IsDefined(typeof(ResourceKind), kind) || RecipeCatalog.Get(kind) == null || !learned.Add(kind))
                        throw new InvalidDataException("Повреждён список изученных рецептов");
            }
            for (int i = 0; i < Capacity; i++)
            {
                if (!Enum.IsDefined(typeof(ResourceKind), data.kinds[i]) ||
                    data.counts[i] < 0 || data.counts[i] > Limit(data.kinds[i]))
                    throw new InvalidDataException("Invalid slot");
                int wear = data.durability[i];
                if (data.counts[i] == 0)
                {
                    if (wear != 0) throw new InvalidDataException("Прочность пустого слота должна быть нулевой");
                }
                else if (IsTool(data.kinds[i]))
                {
                    if (wear < 1 || wear > ItemCatalog.Get(data.kinds[i]).Durability)
                        throw new InvalidDataException("Invalid durability");
                }
                else if (wear != 0)
                    throw new InvalidDataException("У предмета нет прочности");
            }
            if (data.equippedGear != null)
            {
                if (data.equippedGear.Length != GearCatalog.SlotCount)
                    throw new InvalidDataException("Повреждена экипировка");
                for (int i = 0; i < GearCatalog.SlotCount; i++)
                {
                    int value = data.equippedGear[i];
                    if (value == -1) continue;
                    if (!Enum.IsDefined(typeof(GearKind), value) ||
                        !GearCatalog.FitsSlot((GearKind)value, (EquipSlot)i))
                        throw new InvalidDataException("Повреждён слот экипировки");
                }
            }
            return restoredJobs;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsProfileStamp(string value)
        {
            if (value == "empty" || value.Length != 32) return value == "empty";
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                    return false;
            }
            return true;
        }

#if UNITY_EDITOR
        internal void CheckSoloProfileIsolation()
        {
            int previousMode = SandboxNetwork.RequestedMode;
            bool previousUseDatabase = useDatabase;
            string previousUrl = databaseUrl, previousPlayer = databasePlayer, previousWorld = databaseWorld;
            string previousUrlSession = IslandSurvival.UI.LocalSession.Url;
            string previousPlayerSession = IslandSurvival.UI.LocalSession.PlayerId;
            string previousToken = IslandSurvival.UI.LocalSession.Token;
            const string testPlayer = "9f8c7844-c4fa-4b9b-aada-75fba1dc6021";
            try
            {
                IslandSurvival.UI.LocalSession.Set("http://127.0.0.1:8010", testPlayer, "editor-only-token");
                SandboxNetwork.RequestedMode = 0;
                useDatabase = true;
                databaseWorld = "sandbox-01";
                ConfigureProfileStorage();
                string path = SavePath;
                if (useDatabase || !TrackProfile || databasePlayer != testPlayer ||
                    !path.Contains("player-" + testPlayer + "-") || Path.GetFileName(path).StartsWith("sandbox-"))
                    throw new InvalidOperationException("Одиночный режим использует сетевую базу или профиль LAN");

                SandboxNetwork.RequestedMode = 1;
                ConfigureProfileStorage();
                if (!useDatabase || !TrackProfile || !Path.GetFileName(SavePath).StartsWith("sandbox-player-" + testPlayer + "-"))
                    throw new InvalidOperationException("Авторизованный LAN-профиль потерял отдельное сетевое хранилище");

                SandboxNetwork.RequestedMode = 0;
                IslandSurvival.UI.LocalSession.Clear();
                useDatabase = true; // Inspector configuration must not enable dev-database access in solo.
                ConfigureProfileStorage();
                if (useDatabase || !Path.GetFileName(SavePath).StartsWith("player-"))
                    throw new InvalidOperationException("Одиночный режим без авторизации не изолирован от базы");
            }
            finally
            {
                if (string.IsNullOrEmpty(previousToken)) IslandSurvival.UI.LocalSession.Clear();
                else IslandSurvival.UI.LocalSession.Set(previousUrlSession, previousPlayerSession, previousToken);
                SandboxNetwork.RequestedMode = previousMode;
                useDatabase = previousUseDatabase;
                databaseUrl = previousUrl;
                databasePlayer = previousPlayer;
                databaseWorld = previousWorld;
            }
        }

        internal static void CheckProfileWorldValidation()
        {
            SaveData Valid() => new SaveData
            {
                kinds = new ResourceKind[Capacity], counts = new int[Capacity], durability = new int[Capacity],
                selected = 0,
                hasPosition = true, scene = "SampleScene", position = new Vector3(1, 2, 3), yaw = 90,
                hasBag = true, bagPosition = new Vector3(-1, 0, 4), bagReadyAt = 123,
                hasDeathPosition = true, deathPosition = new Vector3(8, 1, -3),
                exploredMap = new bool[100],
                hasVitals = true, health = 70, hunger = 40, thirst = 35, stamina = 80, bleeding = 1.5f
            };
            var valid = Valid();
            valid.selected = 0;
            _ = new PlayerInventory().ValidateInventory(valid);
            // Legacy v1 profiles without optional world state stay readable.
            valid.hasPosition = valid.hasBag = valid.hasDeathPosition = valid.hasVitals = false;
            valid.exploredMap = null;
            _ = new PlayerInventory().ValidateInventory(valid);
            void Reject(SaveData data, string label)
            {
                try { new PlayerInventory().ValidateInventory(data); }
                catch (InvalidDataException) { return; }
                throw new InvalidOperationException("Не отклонено повреждённое поле профиля: " + label);
            }
            var badPosition = Valid(); badPosition.position.x = float.NaN; Reject(badPosition, "position");
            var badYaw = Valid(); badYaw.yaw = float.PositiveInfinity; Reject(badYaw, "yaw");
            var badBag = Valid(); badBag.bagReadyAt = -1; Reject(badBag, "bagReadyAt");
            var badBagPosition = Valid(); badBagPosition.bagPosition.y = float.NegativeInfinity; Reject(badBagPosition, "bagPosition");
            var orphanedBag = Valid(); orphanedBag.hasPosition = false; Reject(orphanedBag, "bag without scene position");
            var badDeathPosition = Valid(); badDeathPosition.deathPosition.z = float.NaN; Reject(badDeathPosition, "deathPosition");
            var badMap = Valid(); badMap.exploredMap = new bool[99]; Reject(badMap, "exploredMap");
            var badVitals = Valid(); badVitals.hunger = float.NaN; Reject(badVitals, "hunger");
            var highVitals = Valid(); highVitals.health = 101; Reject(highVitals, "health range");
            var negativeHealth = Valid(); negativeHealth.health = -0.01f; Reject(negativeHealth, "negative health");
            var deadProfile = Valid(); deadProfile.health = 0;
            _ = new PlayerInventory().ValidateInventory(deadProfile);
            var badBleeding = Valid(); badBleeding.bleeding = 3.1f; Reject(badBleeding, "bleeding range");
            var badSelectedLow = Valid(); badSelectedLow.selected = -1; Reject(badSelectedLow, "selected below hotbar");
            var badSelectedHigh = Valid(); badSelectedHigh.selected = HotbarSize; Reject(badSelectedHigh, "selected above hotbar");
            var badSmeltNaN = Valid(); badSmeltNaN.smeltRemaining = float.NaN; Reject(badSmeltNaN, "NaN smelt timer");
            var badSmeltInfinity = Valid(); badSmeltInfinity.smeltRemaining = float.PositiveInfinity; Reject(badSmeltInfinity, "infinite smelt timer");
            var badSmeltRange = Valid(); badSmeltRange.smelting = true; badSmeltRange.smeltRemaining = 31; Reject(badSmeltRange, "smelt timer range");
            var idleSmeltTimer = Valid(); idleSmeltTimer.smeltRemaining = 1; Reject(idleSmeltTimer, "idle smelt timer");
            var completedPaidSmelt = Valid(); completedPaidSmelt.smelting = true; completedPaidSmelt.smeltRemaining = 0;
            _ = new PlayerInventory().ValidateInventory(completedPaidSmelt);
            var badLearnedKind = Valid(); badLearnedKind.learned = new[] { (ResourceKind)(-1) }; Reject(badLearnedKind, "unknown learned recipe");
            var nonRecipeLearned = Valid(); nonRecipeLearned.learned = new[] { ResourceKind.Wood }; Reject(nonRecipeLearned, "non-recipe learned item");
            var duplicateLearned = Valid(); duplicateLearned.learned = new[] { ResourceKind.StoneAxe, ResourceKind.StoneAxe }; Reject(duplicateLearned, "duplicate learned recipe");
            var negativeCraftTime = Valid(); negativeCraftTime.queue = new[] { ResourceKind.StoneAxe };
            negativeCraftTime.remaining = -1; Reject(negativeCraftTime, "negative craft timer");
            var excessiveCraftTime = Valid(); excessiveCraftTime.queue = new[] { ResourceKind.StoneAxe };
            excessiveCraftTime.remaining = RecipeCatalog.Get(ResourceKind.StoneAxe).Seconds + 1;
            Reject(excessiveCraftTime, "craft timer beyond active recipe");
            var extraLegacyCraftFlags = Valid(); extraLegacyCraftFlags.queue = new[] { ResourceKind.StoneAxe };
            extraLegacyCraftFlags.legacyLockpick = new[] { false, true };
            Reject(extraLegacyCraftFlags, "legacy craft flags beyond queue");
            var misplacedLegacyCraftFlag = Valid(); misplacedLegacyCraftFlag.queue = new[] { ResourceKind.StoneAxe };
            misplacedLegacyCraftFlag.legacyLockpick = new[] { true };
            Reject(misplacedLegacyCraftFlag, "legacy lockpick flag on another recipe");
            var emptyQueueTimer = Valid(); emptyQueueTimer.remaining = 1;
            Reject(emptyQueueTimer, "craft timer without queued recipe");
            var oldLegacyLockpickQueue = Valid(); oldLegacyLockpickQueue.queue = new[] { ResourceKind.Lockpick };
            oldLegacyLockpickQueue.legacyLockpick = null; oldLegacyLockpickQueue.remaining = 900;
            _ = new PlayerInventory().ValidateInventory(oldLegacyLockpickQueue);
            var emptyQueue = Valid(); emptyQueue.remaining = 0;
            _ = new PlayerInventory().ValidateInventory(emptyQueue);

            // Existing v1 saves retain the same slot shape; optional world fields remain optional.
            var oldV1 = Valid();
            oldV1.hasPosition = oldV1.hasBag = oldV1.hasVitals = false;
            oldV1.kinds[0] = ResourceKind.Wood; oldV1.counts[0] = 12;
            oldV1.kinds[1] = ResourceKind.StoneAxe; oldV1.counts[1] = 1;
            oldV1.durability[1] = ItemCatalog.Get(ResourceKind.StoneAxe).Durability;
            _ = new PlayerInventory().ValidateInventory(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(oldV1)));
            // Legacy v1 profiles may omit the learned-recipe list; default selected slot and idle smelting remain valid.
            oldV1.learned = null; oldV1.selected = 0; oldV1.smelting = false; oldV1.smeltRemaining = 0;
            _ = new PlayerInventory().ValidateInventory(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(oldV1)));

            var negativeRevision = Valid(); negativeRevision.profileRevision = -1; Reject(negativeRevision, "profileRevision");
            var malformedAttempt = Valid(); malformedAttempt.profileAttempt = "not-a-guid"; Reject(malformedAttempt, "profileAttempt");
            var malformedPickupStamp = Valid(); malformedPickupStamp.syncedPickups = "bad-hash"; Reject(malformedPickupStamp, "syncedPickups");
            var malformedStationStamp = Valid(); malformedStationStamp.syncedStations = "bad-hash"; Reject(malformedStationStamp, "syncedStations");
            var impossibleHostReceipt = Valid(); impossibleHostReceipt.hostSequence = 1; Reject(impossibleHostReceipt, "hostReceipt");

            var emptyWithWear = Valid(); emptyWithWear.durability[0] = 1; Reject(emptyWithWear, "empty slot durability");
            var resourceWithWear = Valid(); resourceWithWear.kinds[0] = ResourceKind.Wood;
            resourceWithWear.counts[0] = 1; resourceWithWear.durability[0] = 1;
            Reject(resourceWithWear, "resource durability");
            var missingToolWear = Valid(); missingToolWear.kinds[0] = ResourceKind.StoneAxe;
            missingToolWear.counts[0] = 1; Reject(missingToolWear, "missing tool durability");
        }

        internal void CheckSceneSaveMigration(string directory)
        {
            int previousMode = SandboxNetwork.RequestedMode;
            string previousTestPath = testProfilePath;
            bool previousReady = saveReady;
            bool previousBlocked = recoveryFailed;
            bool previousRecoveryBlocked = RecoveryBlocked;
            bool previousTestSupplies = testStarterResources;
            string scene = gameObject.scene.name;
            string legacy = Path.Combine(directory, Authenticated ? "player-" + databasePlayer + "-v1.json" : "player-v1.json");
            string current = Path.Combine(directory, "player-" + scene + "-v1.json");
            try
            {
                SandboxNetwork.RequestedMode = 0;
                testStarterResources = false;
                Directory.CreateDirectory(directory);
                testProfilePath = current;
                saveReady = false;
                recoveryFailed = false;
                File.Delete(current); File.Delete(current + ".bak");
                File.Delete(legacy); File.Delete(legacy + ".bak");

                var legacyData = new SaveData
                {
                    kinds = new ResourceKind[Capacity], counts = new int[Capacity], durability = new int[Capacity],
                    scene = scene
                };
                legacyData.kinds[0] = ResourceKind.Wood;
                legacyData.counts[0] = 17;
                File.WriteAllText(legacy, JsonUtility.ToJson(legacyData));
                InitializeLocalSave();
                if (!saveReady || Count(ResourceKind.Wood) != 17 || !File.Exists(current) || !File.Exists(legacy))
                    throw new InvalidOperationException("Совместимый legacy-профиль не перенесён с сохранением исходника");

                File.Delete(current); File.Delete(current + ".bak");
                legacyData.scene = scene + "_Other";
                File.WriteAllText(legacy, JsonUtility.ToJson(legacyData));
                saveReady = recoveryFailed = false;
                InitializeLocalSave();
                if (saveReady || !RecoveryBlocked || !File.Exists(legacy) || File.Exists(current))
                    throw new InvalidOperationException("Legacy-профиль другой сцены не был безопасно заблокирован");

                legacyData.scene = null;
                File.WriteAllText(legacy, JsonUtility.ToJson(legacyData));
                saveReady = recoveryFailed = RecoveryBlocked = false;
                InitializeLocalSave();
                if (saveReady || !File.Exists(legacy) || File.Exists(current))
                    throw new InvalidOperationException("Legacy-профиль без сцены был записан в профиль текущего острова");
            }
            finally
            {
                SandboxNetwork.RequestedMode = previousMode;
                testProfilePath = previousTestPath;
                saveReady = previousReady;
                recoveryFailed = previousBlocked;
                RecoveryBlocked = previousRecoveryBlocked;
                testStarterResources = previousTestSupplies;
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
#endif

        // LAN roles share a profile. Client scene objects belong to the remote host.
        private StationRecord[] retainedHostStations;
        private string retainedHostScene;

        private static string StationScene(SaveData data) =>
            string.IsNullOrEmpty(data.stationScene) ? data.scene : data.stationScene;

        private sealed class StationSceneMismatch : Exception
        {
            public StationSceneMismatch(string scene) : base(string.IsNullOrEmpty(scene)
                ? "В сохранении не указана сцена станций."
                : $"Станции сохранены на другом острове. Откройте «{scene}».") { }
        }

        private string stationRecoveryMessage;

        private void BlockStationRecovery(StationSceneMismatch error)
        {
            saveReady = databaseReady = false;
            RecoveryBlocked = recoveryFailed = profileConflict = true;
            stationRecoveryMessage = error.Message + "\nЗапись профиля и подбор отключены.";
            Debug.LogError(stationRecoveryMessage);
        }

        private void LoadProfileStations(SaveData data, bool client)
        {
            if (client)
            {
                retainedHostStations = data.stations;
                retainedHostScene = StationScene(data);
                return;
            }
            if (data.stations == null) return;
            string scene = StationScene(data);
            if (string.IsNullOrEmpty(scene) || scene != gameObject.scene.name)
            {
                if (data.stations.Length != 0) throw new StationSceneMismatch(scene);
                return;
            }
            if (!RestoreStations(data.stations))
                throw new InvalidDataException("Не удалось восстановить станции острова");
        }

        private void WriteProfileStations(SaveData data, bool client, StationRecord[] staged)
        {
            data.stationScene = client ? retainedHostScene : data.scene;
            data.stations = client ? retainedHostStations : (staged ?? CaptureStations());
        }

        private void Restore(SaveData data)
        {
            var restoredJobs = ValidateInventory(data);
            LoadProfileStations(data, SandboxNetwork.RequestedMode == 2);
            hasDeathPosition = data.hasDeathPosition;
            deathPosition = data.hasDeathPosition ? data.deathPosition : Vector3.zero;
            deathJournal.Clear();
            if (data.deathDrops != null) deathJournal.AddRange(data.deathDrops);
            SetExploredMap(data.exploredMap);
            if (SandboxNetwork.RequestedMode == 0) fieldRecords = data.expeditions ?? new List<FieldRecord>();
            pickups = data.pickups ?? new List<PickupTransaction>();
            harvestReceipt = data.harvestReceipt;
            smelting = data.smelting;
            smeltRemaining = float.IsNaN(data.smeltRemaining) || float.IsInfinity(data.smeltRemaining) ? 30f : Mathf.Clamp(data.smeltRemaining,0,30f);
            if (data.hasPosition && data.scene == gameObject.scene.name &&
                !float.IsNaN(data.position.sqrMagnitude) && !float.IsInfinity(data.position.sqrMagnitude) &&
                !float.IsNaN(data.yaw) && !float.IsInfinity(data.yaw))
            {
                var motor = GetComponent<CharacterController>();
                bool enabledBefore = motor && motor.enabled;
                if (enabledBefore) motor.enabled = false;
                transform.SetPositionAndRotation(data.position, Quaternion.Euler(0, data.yaw, 0));
                if (enabledBefore) motor.enabled = true;
            }
            if(data.scene==gameObject.scene.name&&data.hasBag)GetComponent<PlayerController>().RestoreBag(data.bagPosition,data.bagReadyAt);
            if(data.hasVitals)
            {
                var vitals=GetComponent<SurvivalVitals>();
                if(!vitals)vitals=gameObject.AddComponent<SurvivalVitals>();
                vitals.Restore(data.health,data.hunger,data.thirst,data.stamina);
                vitals.RestoreBleeding(data.bleeding);
            }
            Array.Copy(data.kinds, kinds, Capacity);
            Array.Copy(data.counts, counts, Capacity);
            Array.Copy(data.durability, durability, Capacity);
            selected = Mathf.Clamp(data.selected, 0, HotbarSize - 1);
            RestoreEquippedGear(data.equippedGear);
            learnedRecipes.Clear();
            if (data.learned != null)
                foreach (var kind in data.learned)
                    if (Enum.IsDefined(typeof(ResourceKind), kind) && RecipeCatalog.Get(kind) != null) learnedRecipes.Add(kind);
            jobs.Clear();
            foreach (var recipe in restoredJobs) jobs.Enqueue(recipe);
            craftRemaining = jobs.Count == 0 ? 0 : Mathf.Clamp(data.remaining, 0, jobs.Peek().Seconds);
        }

        private void InitializeSave()
        {
            if (!SandboxNetwork.ServerPrepared) return;
            ConfigureProfileStorage();
            // Doors share the profile journal in solo play and LAN. Replay before either load.
            pendingProfile = SavePath;
            if (!FlushHostPickup())
            {
                RecoveryBlocked = recoveryFailed = true;
                return;
            }
            if (useDatabase) StartCoroutine(LoadDatabase());
            else InitializeLocalSave();
        }

        private void ConfigureProfileStorage()
        {
            if (Authenticated)
            {
                databasePlayer = IslandSurvival.UI.LocalSession.PlayerId;
                databaseUrl = IslandSurvival.UI.LocalSession.Url;
            }
            useDatabase = Authenticated && SandboxNetwork.RequestedMode != 0;
            if (SandboxNetwork.RequestedMode == 1) databaseWorld = "sandbox-01";
            else if (SandboxNetwork.RequestedMode == 2) databaseWorld = "Island 39";
        }

        private void TickSave()
        {
            // Craft progress changes every frame; persist it independently of the
            // general profile cadence so a mobile suspend cannot lose a long interval.
            if (SandboxNetwork.RequestedMode == 0 && jobs.Count > 0 &&
                Time.unscaledTime >= nextCraftProgressSave)
            {
                nextCraftProgressSave = Time.unscaledTime + 1f;
                if (!SaveNow()) nextCraftProgressSave = Time.unscaledTime + .25f;
                else if (useDatabase && databaseReady && !databaseBusy) StartCoroutine(PushDatabase());
            }
            if (Time.unscaledTime < nextSave) return;
            nextSave = Time.unscaledTime + 5f;
            if (!SaveNow()) return;
            if (useDatabase && databaseReady && !databaseBusy) StartCoroutine(PushDatabase());
        }

        public void SaveForExit()=>SaveNow();
        internal bool SaveVitalsTick()
        {
            if(!saveReady||profileConflict)return false;
#if UNITY_EDITOR
            if(vitalsTickSaveOverride!=null)return vitalsTickSaveOverride();
#endif
            return SaveNow();
        }
        internal bool SaveVitalsTickImmediate()
        {
            if(!saveReady||profileConflict)return false;
#if UNITY_EDITOR
            if(vitalsTickSaveOverride!=null)return vitalsTickSaveOverride();
#endif
            return SaveNow();
        }
        internal bool TryApplyCombatVitals(float health, float hunger, float thirst, float stamina)
        {
            var vitals = GetComponent<SurvivalVitals>();
            if (!vitals || !saveReady || !FiniteCombatVital(health) || !FiniteCombatVital(hunger) ||
                !FiniteCombatVital(thirst) || !FiniteCombatVital(stamina) || health > vitals.Health + .01f ||
                Mathf.Abs(hunger - vitals.Hunger) >= .01f || Mathf.Abs(thirst - vitals.Thirst) >= .01f ||
                Mathf.Abs(stamina - vitals.Stamina) >= .01f) return false;

            float oldHealth = vitals.Health, oldHunger = vitals.Hunger, oldThirst = vitals.Thirst, oldStamina = vitals.Stamina;
            vitals.Restore(health, hunger, thirst, stamina);
#if UNITY_EDITOR
            bool saved = combatVitalsSaveOverride != null ? combatVitalsSaveOverride() : SaveNow();
#else
            bool saved = SaveNow();
#endif
            if (saved) return true;
            vitals.Restore(oldHealth, oldHunger, oldThirst, oldStamina);
            return false;
        }
        internal bool TryApplyCombatHealth(float health)
        {
            var vitals = GetComponent<SurvivalVitals>();
            if (!vitals || !saveReady || profileConflict || !FiniteCombatVital(health) ||
                health >= vitals.Health) return false;

            float oldHealth = vitals.Health;
            vitals.Health = health;
#if UNITY_EDITOR
            bool saved = combatVitalsSaveOverride != null ? combatVitalsSaveOverride() : SaveNow();
#else
            bool saved = SaveNow();
#endif
            if (saved) return true;
            vitals.Health = oldHealth;
            return false;
        }
        private static bool FiniteCombatVital(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0 && value <= 100;
        private List<PickupTransaction> pickups = new();

        internal PickupTransaction FindPickup(string endpoint)
        {
            if (!saveReady || profileConflict) return null;
            foreach (var entry in pickups)
                if (entry != null && entry.Endpoint == endpoint) return entry;
            return null;
        }

        internal PickupTransaction PickupToSend(string endpoint)
        {
            var pickup = FindPickup(endpoint);
            return pickup != null && !pickup.Settled ? pickup : null;
        }

        internal bool CommitPickupAck(string endpoint, ulong owner, ulong sequence, int amount)
            => ApplyPickupAck(endpoint, owner, sequence, amount, SaveNow);

        private bool ApplyPickupAck(string endpoint, ulong owner, ulong sequence, int amount, Func<bool> save)
        {
            var receipt = FindPickup(endpoint);
            if (receipt == null || receipt.Owner != owner || receipt.Overflow != amount) return false;
            var settled = receipt.Copy();
            if (!settled.Settle(sequence, amount)) return false;
            int index = pickups.IndexOf(receipt);
            pickups[index] = settled;
            if (save()) return true;
            pickups[index] = receipt;
            return false;
        }

        internal bool BeginPickup(string endpoint, DroppedItem item, int capacity)
            => BeginRequest(endpoint, item.WorldId, item.Kind, capacity);

        private bool BeginRequest(string endpoint, string id, ResourceKind kind, int capacity)
            => StoreRequest(endpoint, id, kind, capacity, 0, SaveNow);

        private bool StoreRequest(string endpoint, string id, ResourceKind kind, int capacity, int wear, Func<bool> save)
        {
            if (!saveReady || profileConflict || string.IsNullOrWhiteSpace(endpoint)) return false;
            var previous = FindPickup(endpoint);
            if (previous != null && !previous.Settled) return false;
            var request = previous?.Copy() ?? new PickupTransaction(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0), endpoint);
            if (request.Owner == 0 || !request.Begin(request.Sequence + 1, id, kind, capacity, wear)) return false;
            int index = previous == null ? pickups.Count : pickups.IndexOf(previous);
            if (previous == null) pickups.Add(request);
            else pickups[index] = request;
            bool saved = false;
            try { return saved = save(); }
            finally
            {
                if (!saved)
                {
                    if (previous == null) pickups.RemoveAt(index);
                    else pickups[index] = previous;
                }
            }
        }

        internal bool CommitPickup(PickupTransaction request, ulong sequence, string id, ResourceKind kind, int count, int wear)
            => ApplyPickup(request, sequence, id, kind, count, wear, SaveNow);

        private bool ApplyPickup(PickupTransaction request, ulong sequence, string id, ResourceKind kind,
            int count, int wear, Func<bool> save, bool box = false)
        {
            if (request == null || request != FindPickup(request.Endpoint)) return false;
            var receipt = request.Copy();
            int index = pickups.IndexOf(request);
            if (index < 0 || !receipt.Complete(sequence, id, kind, count, wear)) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            if (box && !receipt.Settle(sequence, 0)) return false;
            receipt.RecordOverflow(count - Add(kind, count, wear));
            pickups[index] = receipt;
            if ((!box || receipt.Overflow == 0) && save()) return true;
            pickups[index] = request;
            oldKinds.CopyTo(kinds, 0);
            oldCounts.CopyTo(counts, 0);
            oldWear.CopyTo(durability, 0);
            return false;
        }

#if UNITY_EDITOR
        public static void CheckPickupRecovery()
        {
            var root = new GameObject("Pickup recovery check");
            root.SetActive(false); // Keep Awake from loading the real profile.
            try
            {
                var inventory = root.AddComponent<PlayerInventory>();
                const ResourceKind kind = ResourceKind.Wood;
                string id = Guid.NewGuid().ToString("N");
                var request = new PickupTransaction(42, "test");
                if (!request.Begin(1, id, kind, 4)) throw new InvalidOperationException("Начало подбора");
                inventory.pickups.Add(request);
                string Snapshot() => JsonUtility.ToJson(new SaveData {
                    pickups = inventory.pickups, kinds = inventory.kinds,
                    counts = inventory.counts, durability = inventory.durability
                });
                string before = Snapshot();
                var local = DroppedItem.Spawn(Vector3.zero, ResourceKind.StoneAxe, 1, 5);
                try
                {
                    if (inventory.SaveHostPickup(local, 1, null, null) || Snapshot() != before || local.Count != 1 ||
                        inventory.hostSequence != 0 || inventory.hostReceipt != null)
                        throw new InvalidOperationException("Предмет остался после отказа записи профиля");
                }
                finally { DestroyImmediate(local.gameObject); }
                bool UnexpectedSave() => throw new InvalidOperationException("Запись заблокированного подбора");
                if (inventory.PickupToSend("test") != null ||
                    inventory.ApplyPickup(request, 1, id, kind, 4, -1, UnexpectedSave))
                    throw new InvalidOperationException("Выдача до загрузки профиля");
                inventory.saveReady = true;
                var sent = inventory.PickupToSend("test");
                inventory.BlockProfileSync();
                if (sent != request || inventory.PickupToSend("test") != null ||
                    inventory.ApplyPickup(sent, 1, id, kind, 4, -1, UnexpectedSave) || Snapshot() != before)
                    throw new InvalidOperationException("Запоздалая выдача после конфликта профиля");
                inventory.profileConflict = false;
                if (inventory.ApplyPickup(request, 1, id, kind, 4, -1, () => false) || Snapshot() != before)
                    throw new InvalidOperationException("Откат при ошибке записи");

                inventory.pickups = JsonUtility.FromJson<SaveData>(before).pickups;
                var restored = inventory.FindPickup("test");
                string after = null;
                if (restored == null || restored.Owner != 42 ||
                    !inventory.ApplyPickup(restored, 1, id, kind, 4, -1, () => { after = Snapshot(); return true; }))
                    throw new InvalidOperationException("Разрыв до записи");

                var outstanding = inventory.PickupToSend("test");
                if (outstanding == null || outstanding.Pending)
                    throw new InvalidOperationException("Нет возврата после выдачи");
                foreach (int amount in new[] { 0, 2, 4 })
                {
                    var open = outstanding.Copy();
                    open.RecordOverflow(amount);
                    inventory.pickups[0] = open;
                    string waiting = Snapshot();
                    inventory.BlockProfileSync();
                    if (inventory.PickupToSend("test") != null ||
                        inventory.ApplyPickupAck("test", 42, 1, amount, UnexpectedSave) || Snapshot() != waiting)
                        throw new InvalidOperationException("Подтверждение после конфликта профиля");
                    inventory.profileConflict = false;
                    if (inventory.ApplyPickupAck("test", 43, 1, amount, UnexpectedSave) ||
                        inventory.ApplyPickupAck("test", 42, 2, amount, UnexpectedSave) ||
                        inventory.ApplyPickupAck("test", 42, 1, amount + 1, UnexpectedSave) ||
                        inventory.ApplyPickupAck("test", 42, 1, amount, () => false) ||
                        inventory.PickupToSend("test") != open || Snapshot() != waiting ||
                        !inventory.ApplyPickupAck("test", 42, 1, amount, () => inventory.FindPickup("test").Settled) ||
                        inventory.PickupToSend("test") != null ||
                        inventory.ApplyPickupAck("test", 42, 1, amount, UnexpectedSave))
                        throw new InvalidOperationException("Повтор подтверждения возврата");
                }
                inventory.pickups[0] = outstanding;
                inventory.CheckProfileRecovery(before, after);
                var saved = JsonUtility.FromJson<SaveData>(after);
                inventory.pickups = saved.pickups;
                saved.counts.CopyTo(inventory.counts, 0);
                saved.kinds.CopyTo(inventory.kinds, 0);
                var receipt = inventory.FindPickup("test");
                if (receipt == null || receipt.Pending || receipt.Settled ||
                    inventory.ApplyPickup(receipt, 1, id, kind, 4, -1, () => true) ||
                    inventory.Count(kind) != 4 || !receipt.Settle(1, 0) || receipt.Settle(1, 0))
                    throw new InvalidOperationException("Повтор после записи");
            }
            finally
            {
                var inventory = root.GetComponent<PlayerInventory>();
                if (inventory) inventory.saveReady = false;
                DestroyImmediate(root);
            }
        }
#endif

        [Serializable]
        private sealed class HostPickup
        {
            public string file, world, player, checksum;
            public bool keepBackup;

            public string Checksum() => Hash128.Compute(JsonUtility.ToJson(new HostPickup
            {
                file = file, world = world, player = player, keepBackup = keepBackup
            })).ToString();
        }

        private string pendingProfile;
        internal bool RecoveryBlocked { get; private set; }

        private static void InstallSnapshot(string path, string json, bool keepBackup)
        {
            // Replaying the first write must not rotate the backup a second time.
            if (File.Exists(path) && File.ReadAllText(path) == json) return;
            File.WriteAllText(path + ".tmp", json);
            if (File.Exists(path)) File.Replace(path + ".tmp", path, keepBackup ? null : path + ".bak");
            else File.Move(path + ".tmp", path);
        }

        private static void ValidateWorldTarget(string profile, HostPickup record, out bool drops)
        {
            bool sandbox = Path.GetFileName(profile).StartsWith("sandbox-", StringComparison.Ordinal);
            string file = record?.file;
            drops = file != null && file.StartsWith(sandbox ? "sandbox-drops-" : "drops-", StringComparison.Ordinal);
            string buildings = sandbox ? "sandbox-buildings-" : "buildings-";
            if (string.IsNullOrEmpty(file) || (!drops && !file.StartsWith(buildings, StringComparison.Ordinal)) ||
                !file.EndsWith(".json", StringComparison.Ordinal) ||
                file.IndexOfAny(new[] { '/', (char)92, ':' }) >= 0 ||
                file.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                string.IsNullOrEmpty(record.player) || string.IsNullOrEmpty(record.world))
                throw new InvalidDataException("Недопустимый снимок локального мира");
        }

        private static void ReplayHostPickup(string profile, Action<string, string, bool> install)
        {
            string journal = profile + ".pickup";
            string json;
            try { json = File.ReadAllText(journal); }
            catch (FileNotFoundException) { return; }
            var record = JsonUtility.FromJson<HostPickup>(json);
            ValidateWorldTarget(profile, record, out bool drops);
            if (record.checksum != record.Checksum())
                throw new InvalidDataException("Повреждён журнал локального мира");
            string world = Path.Combine(Path.GetDirectoryName(profile), record.file);
            install(world, record.world, true);
            install(world + ".bak", record.world, true);
            if (drops) install(world + ".hash", Hash128.Compute(record.world).ToString(), true);
            // Neither profile copy may predate the debit once the journal is gone.
            // Keep the old backup until the primary is installed, including on replay.
            install(profile, record.player, true);
            install(profile + ".bak", record.player, true);
            File.Delete(journal);
        }

        internal bool FlushHostPickup()
        {
            if (pendingProfile == null) return true;
            try
            {
                ReplayHostPickup(pendingProfile, InstallSnapshot);
                pendingProfile = null;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Не удалось восстановить профиль и мир. " + e.Message);
                return false;
            }
        }

        private static void PublishHostPickup(string profile, HostPickup record)
        {
            ValidateWorldTarget(profile, record, out _);
            record.checksum = record.Checksum();
            string journal = profile + ".pickup";
            File.WriteAllText(journal + ".tmp", JsonUtility.ToJson(record));
            File.Move(journal + ".tmp", journal);
        }

        private bool SaveWorldChange(string file, string world)
        {
            // Profile reconciliation must preserve the debit across an in-flight upload.
            if (profileConflict || hostSequence == long.MaxValue) return false;
            string previous = hostReceipt;
            hostReceipt = Guid.NewGuid().ToString("N");
            hostSequence++;
            if (SaveNow(new HostPickup { file = file, world = world })) return true;
            hostSequence--;
            hostReceipt = previous;
            return false;
        }

        internal bool SaveHostPickup(DroppedItem item, int amount, string file, string world)
        {
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            if (Add(item.Kind, amount, item.Durability) == amount && SaveWorldChange(file, world)) return true;
            oldKinds.CopyTo(kinds, 0);
            oldCounts.CopyTo(counts, 0);
            oldWear.CopyTo(durability, 0);
            return false;
        }

#if UNITY_EDITOR
        private string testProfilePath;

        private static void CheckDoorJournal()
        {
            int mode = SandboxNetwork.RequestedMode;
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var root = new GameObject("Проверка записи замка двери");
            root.SetActive(false);
            try
            {
                SandboxNetwork.RequestedMode = 0;
                var profile = root.AddComponent<PlayerInventory>();
                profile.testProfilePath = Path.Combine(directory, "player-v1.json");
                profile.saveReady = true;
                root.AddComponent<HouseBuilder>().CheckRaidDamageSave(profile, Path.Combine(directory, "buildings-raid-test.json"));
                profile.Add(ResourceKind.Metal, BoxLockCost + UpgradeCost(1) + UpgradeCost(2));
                var houses = root.AddComponent<HouseBuilder>();
                houses.CheckDoorSave(profile, Path.Combine(directory, "buildings-test.json"), (door, placed) =>
                {
                    if (profile.SaveLocalLock(door, BoxLockAction.Install) != placed ||
                        profile.Count(ResourceKind.Metal) != (placed ? 120 : 150) ||
                        (profile.GetLock(door) != null) != placed || profile.hostSequence != (placed ? 1 : 0) ||
                        File.Exists(profile.SavePath) != placed || File.Exists(profile.SavePath + ".pickup"))
                        throw new InvalidOperationException("Ошибка отката установки замка двери");
                    if (!placed) return;

                    var original = profile.GetLock(door);
                    if (profile.ChangeLocalLock(door, BoxLockAction.Toggle, () => false) ||
                        profile.GetLock(door) != original || !original.locked || profile.hostSequence != 1 ||
                        profile.Count(ResourceKind.Metal) != 120)
                        throw new InvalidOperationException("Не отменено переключение замка двери при отказе записи");
                    if (!profile.SaveLocalLock(door, BoxLockAction.Toggle) || profile.GetLock(door).locked ||
                        profile.hostSequence != 2 || profile.Count(ResourceKind.Metal) != 120)
                        throw new InvalidOperationException("Не сохранено переключение замка двери");
                    if (profile.ChangeLocalLock(door, BoxLockAction.Upgrade, () => false) ||
                        profile.GetLock(door).tier != 1 || profile.Count(ResourceKind.Metal) != 120 ||
                        profile.hostSequence != 2)
                        throw new InvalidOperationException("Не отменено улучшение замка двери при отказе записи");
                    if (!profile.SaveLocalLock(door, BoxLockAction.Upgrade) || profile.GetLock(door).tier != 2 ||
                        profile.hostSequence != 3 || profile.Count(ResourceKind.Metal) != 75 ||
                        !profile.SaveLocalLock(door, BoxLockAction.Upgrade) || profile.GetLock(door).tier != 3 ||
                        profile.hostSequence != 4 || profile.Count(ResourceKind.Metal) != 0 ||
                        profile.SaveLocalLock(door, BoxLockAction.Upgrade) || profile.GetLock(door).tier != 3 ||
                        profile.hostSequence != 4)
                        throw new InvalidOperationException("Ошибка уровней или стоимости улучшения замка двери");
                });
                string json = File.ReadAllText(profile.SavePath);
                var saved = JsonUtility.FromJson<SaveData>(json);
                string world = File.ReadAllText(Path.Combine(directory, "buildings-test.json"));
                if (Array.Exists(saved.counts, count => count != 0) || File.ReadAllText(profile.SavePath + ".bak") != json ||
                    !HouseBuilder.IsValidBuildingSnapshot(world) ||
                    !world.Contains("\"tier\":3") || !world.Contains("\"locked\":false") ||
                    File.ReadAllText(Path.Combine(directory, "buildings-test.json.bak")) != world ||
                    profile.hostSequence != 4)
                    throw new InvalidOperationException("Расход и состояние улучшенного замка не сохранены согласованно");
            }
            finally
            {
                SandboxNetwork.RequestedMode = mode;
                DestroyImmediate(root);
                Directory.Delete(directory, true);
            }
        }

        public static void CheckLocalHostRecovery()
        {
            CheckDoorJournal();
            foreach (string invalid in new[] { "buildings-test.json", "sandbox-buildings-../test.json", "sandbox-player-v1.json" })
            {
                var record = new HostPickup { file = invalid, player = "player", world = "world" };
                try
                {
                    ValidateWorldTarget("sandbox-player-v1.json", record, out _);
                    throw new InvalidOperationException("Принят неверный путь локального мира");
                }
                catch (InvalidDataException) { }
            }
            foreach (string file in new[] { "sandbox-drops-test.json", "sandbox-buildings-test.json", "buildings-test.json", "drops-test.json" })
            {
                bool drops = file.StartsWith("sandbox-drops-", StringComparison.Ordinal) || file.StartsWith("drops-", StringComparison.Ordinal);
                int total = drops ? 5 : 4;
                for (int failedWrite = 1; failedWrite <= total + 1; failedWrite++)
                    CheckSnapshotRecovery(file, drops, total, failedWrite);
            }
        }

        private static void CheckSnapshotRecovery(string file, bool drops, int total, int failedWrite)
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string profile = Path.Combine(directory, file.StartsWith("sandbox-", StringComparison.Ordinal)
                    ? "sandbox-player-v1.json" : "player-v1.json");
                string world = Path.Combine(directory, file);
                File.WriteAllText(profile, "before-player");
                if (failedWrite != 1) File.WriteAllText(profile + ".bak", "older-player");
                File.WriteAllText(world, "before-world");
                var record = new HostPickup { file = file, player = "after-player", world = "after-world" };
                PublishHostPickup(profile, record);
                int writes = 0;
                void Interrupt(string path, string json, bool keep)
                {
                    if (++writes == failedWrite) throw new IOException("Сбой записи");
                    InstallSnapshot(path, json, keep);
                    if (failedWrite == total + 1 && writes == total) throw new IOException("Сбой перед очисткой");
                }
                try
                {
                    ReplayHostPickup(profile, Interrupt);
                    throw new InvalidOperationException("Пропущен сбой записи мира");
                }
                catch (IOException) { }
                if (!File.Exists(profile + ".pickup"))
                    throw new InvalidOperationException("Журнал удалён до завершения записи");
                ReplayHostPickup(profile, InstallSnapshot);
                ReplayHostPickup(profile, (_, _, _) => throw new InvalidOperationException("Повтор записи"));
                if (File.Exists(profile + ".pickup") || File.ReadAllText(profile) != record.player ||
                    File.ReadAllText(world) != record.world || File.ReadAllText(profile + ".bak") != record.player ||
                    File.ReadAllText(world + ".bak") != record.world ||
                    (drops ? File.ReadAllText(world + ".hash") != Hash128.Compute(record.world).ToString() : File.Exists(world + ".hash")))
                    throw new InvalidOperationException("Ошибка восстановления профиля и мира");
            }
            finally { Directory.Delete(directory, true); }
        }
#endif

        private bool SaveNow() => SaveNow(null);

        private bool SaveNow(HostPickup transfer, StationRecord[] stagedStations = null)
        {
#if UNITY_EDITOR
            if(deathSaveOverride!=null)return deathSaveOverride();
#endif
            if (!saveReady || !FlushHostPickup()) return false;
            try
            {
                var queue = new List<ResourceKind>();
                var legacyLockpick=new List<bool>();
                foreach (var recipe in jobs) { queue.Add(recipe.Output); legacyLockpick.Add(recipe.Output==ResourceKind.Lockpick && recipe.Metal==0); }
                var data = new SaveData
                {
                    pickups = pickups, kinds = kinds, counts = counts, durability = durability,
                    harvestReceipt = harvestReceipt,
                    learned = new List<ResourceKind>(learnedRecipes).ToArray(),
                    smelting = smelting, smeltRemaining = smeltRemaining,
                    selected = selected, queue = queue.ToArray(), legacyLockpick=legacyLockpick.ToArray(), remaining = craftRemaining,
                    hasPosition = true, position = transform.position,
                    yaw = transform.eulerAngles.y, scene = gameObject.scene.name
                };
                data.equippedGear = new int[GearCatalog.SlotCount];
                for (int i = 0; i < GearCatalog.SlotCount; i++)
                    data.equippedGear[i] = equippedGear[i].HasValue ? (int)equippedGear[i].Value : -1;
                WriteProfileStations(data, SandboxNetwork.RequestedMode == 2, stagedStations);
                if (hasDeathPosition)
                {
                    data.hasDeathPosition = true;
                    data.deathPosition = deathPosition;
                }
                if (deathJournal.Count > 0) data.deathDrops = new List<DeathDropRecord>(deathJournal);
                if (SandboxNetwork.RequestedMode == 0) data.expeditions = fieldRecords;
                if (exploredMap != null) data.exploredMap = (bool[])exploredMap.Clone();
                var controller=GetComponent<PlayerController>();
                if(controller){data.hasBag=controller.HasBag;data.bagPosition=controller.BagPosition;data.bagReadyAt=controller.BagReadyAt;}
                var vitals=GetComponent<SurvivalVitals>();
                if(vitals){data.hasVitals=true;data.bleeding=vitals.Bleeding;data.health=vitals.Health;data.hunger=vitals.Hunger;data.thirst=vitals.Thirst;data.stamina=vitals.Stamina;}
                if (TrackProfile) StampProfile(data);
                Directory.CreateDirectory(PersistencePaths.RootDirectory);
                if (transfer != null)
                {
                    transfer.player = JsonUtility.ToJson(data);
                    transfer.keepBackup = preserveBackup;
                    string path = SavePath;
                    PublishHostPickup(path, transfer);
                    // The journal commits both snapshots even if either replacement fails.
                    pendingProfile = path;
                    preserveBackup = false;
                    FlushHostPickup();
                    return true;
                }
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(SavePath))
                    File.Replace(temp, SavePath, preserveBackup ? null : SavePath + ".bak");
                else File.Move(temp, SavePath);
                preserveBackup = false;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Player save failed: " + e.Message); return false; }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            CancelInventoryPointer();
            CloseInventoryKeyboard();
            SaveNow();
        }
        private void OnApplicationQuit() => SaveNow();
    }
}
