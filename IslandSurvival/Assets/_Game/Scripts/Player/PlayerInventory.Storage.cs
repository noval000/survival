using System;
using System.Collections.Generic;
using IslandSurvival.UI;
using UnityEngine;

namespace IslandSurvival.Player
{
    internal enum ContainerRoute { Box, Furnace, Claim }

    public sealed partial class PlayerInventory
    {
        [Serializable]
        private sealed class StorageData
        {
            public ResourceKind[] kinds = new ResourceKind[12];
            public int[] counts = new int[12];
            public int[] durability = new int[12];
            public StorageData() { }
            public StorageData(int size) { kinds = new ResourceKind[size]; counts = new int[size]; durability = new int[size]; }
        }
        private readonly Dictionary<GameObject, StorageData> storages = new Dictionary<GameObject, StorageData>();
        private GameObject activeStorage;
        private int activeStoragePage;
        private GameObject nameDraftStorage;
        private string containerNameDraft = "";
        private Rect ContainerNameRect => InventoryPanel.NameField;
        private Rect ContainerNameSaveRect => InventoryPanel.NameSave;
        private static string DefaultContainerName(ResourceKind kind) => kind == ResourceKind.ClaimCore ? "Сердце дома" : kind == ResourceKind.Furnace ? "Печь" : "Деревянный ящик";
        private static string NormalizeContainerName(string value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            value = value.Trim().Replace("\r", " ").Replace("\n", " ");
            return value.Length > 24 ? value.Substring(0, 24).Trim() : value;
        }
        private GameObject FindStorage()
        {
            var camera = GetComponentInChildren<Camera>();
            if (!camera) return null;
            var hits = Physics.RaycastAll(camera.transform.position, camera.transform.forward, 3f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                return (storages.ContainsKey(hit.collider.gameObject) || claimContainers.ContainsKey(hit.collider.gameObject) || furnaceStates.ContainsKey(hit.collider.gameObject)) ? hit.collider.gameObject : null;
            }
            return null;
        }
        private Rect StorageOpenRect => StorageOpenButton(GameplayHudLayout.Current);
        private static Rect StorageOpenButton(GameplayHudLayout hud) => new Rect(hud.Safe.xMin + hud.Safe.width * .61f,
            hud.Safe.yMin + hud.Safe.height * .519f, hud.Safe.width * .083f, hud.Safe.height * .076f);
        private Rect QuickStorageTransferRect => InventoryPanel.Transfer;
        private Rect StorageUpgradeRect => InventoryPanel.Upgrade;
        private Rect StoragePageBackRect => InventoryPanel.Page(0);
        private Rect StoragePageNextRect => InventoryPanel.Page(2);
        private bool TryContainer(GameObject root, out StorageData storage)
        {
            if (storages.TryGetValue(root,out storage) || claimContainers.TryGetValue(root,out storage)) return true;
            if (furnaceStates.TryGetValue(root,out var furnace)) { storage=furnace.storage; return true; }
            return false;
        }
        private Rect StorageSlotRect(int i) => InventoryPanel.StorageSlot(i - activeStoragePage * 12,
            activeStorage && furnaceStates.ContainsKey(activeStorage));
        private void OpenStorage(GameObject root)
        {
            if (!root || !TryContainer(root, out _)) return;
            if (claimContainers.ContainsKey(root) && !CanAccessClaim(root)) { inventoryMessage = "Нет доступа к сердцу"; lockNoticeUntil = Time.unscaledTime + 3f; return; }
            if (!CanOpenLock(root)) { inventoryMessage = "Заперто"; lockNoticeUntil = Time.unscaledTime + 3f; return; }
            if (!expanded) Toggle();
            CancelInventoryPointer();
            CloseInventoryKeyboard();
            grantOpen = false;
            activeStorage = root;
            activeStoragePage = 0;
            nameDraftStorage = root;
            containerNameDraft = NormalizeContainerName(root.name, DefaultContainerName(claimContainers.ContainsKey(root) ? ResourceKind.ClaimCore : furnaceStates.ContainsKey(root) ? ResourceKind.Furnace : ResourceKind.WoodenStorage));
        }
        private bool StorageTouch(Vector2 point)
        {
            if (!activeStorage || !TryContainer(activeStorage, out var storage)) return false;
            if (claimContainers.ContainsKey(activeStorage) && !CanAccessClaim(activeStorage)) return false;
            if (!CanOpenLock(activeStorage)) return false;
            bool furnace = furnaceStates.TryGetValue(activeStorage, out var state);
            if (SandboxNetwork.RequestedMode != 2 && ContainerNameRect.Contains(point))
            {
                if (Application.isMobilePlatform && containerKeyboard == null)
                    containerKeyboard = TouchScreenKeyboard.Open(containerNameDraft ?? "", TouchScreenKeyboardType.Default,
                        false, false, false, false, "Имя контейнера", 24);
                return true;
            }
            if (SandboxNetwork.RequestedMode != 2 && ContainerNameSaveRect.Contains(point))
            {
                SaveActiveContainerName();
                return true;
            }
            if (storages.ContainsKey(activeStorage) && StorageUpgradeRect.Contains(point))
            {
                if (SandboxNetwork.RequestedMode == 2) { inventoryMessage = "Вместимость ящика меняет хост"; return true; }
                if (storage.counts.Length < 48) UpgradeStorage(storage, SaveNow);
                return true;
            }
            int pages = Mathf.Max(1, (storage.counts.Length + 11) / 12);
            if (pages > 1 && StoragePageBackRect.Contains(point)) { activeStoragePage = Mathf.Max(0, activeStoragePage - 1); return true; }
            if (pages > 1 && StoragePageNextRect.Contains(point)) { activeStoragePage = Mathf.Min(pages - 1, activeStoragePage + 1); return true; }
            if (QuickStorageTransferRect.Contains(point))
            {
                if (HasSelection) QuickTransferToStorage(storage, furnace, SaveNow);
                return true;
            }
            if (furnace && FurnaceToggleRect.Contains(point))
            {
                if (SandboxNetwork.RequestedMode == 2) inventoryMessage = "Режим печи меняет хост";
                else ToggleFurnace(state, SaveNow);
                return true;
            }
            for (int i = activeStoragePage * 12; i < Mathf.Min(storage.counts.Length, activeStoragePage * 12 + 12); i++)
            {
                if (!StorageSlotRect(i).Contains(point)) continue;
                if (SandboxNetwork.RequestedMode == 2)
                {
                    var network = GetComponent<SandboxNetwork>();
                    if (furnace && (!HostSupportsFurnaceTransfer || !network || network.VerifiedBoxOwner == null))
                    {
                        inventoryMessage = HostSupportsFurnaceTransfer ? "Ожидание подтверждения ключа" : "Хост не поддерживает переносы печи";
                        return true;
                    }
                    bool claim = claimContainers.ContainsKey(activeStorage);
                    if (claim && !HostSupportsClaimTransfer)
                    {
                        inventoryMessage = "Хост не поддерживает переносы сердца дома";
                        return true;
                    }
                    var route = claim ? ContainerRoute.Claim : furnace ? ContainerRoute.Furnace : ContainerRoute.Box;
                    string id = furnace ? FurnaceId(activeStorage, i) : BoxId(activeStorage, i, claim);
                    if (moveFrom >= 0 && counts[moveFrom] > 0)
                    {
                        var kind = kinds[moveFrom];
                        int room = Limit(kind) - storage.counts[i];
                        if (furnace && (i >= 2 || !FurnaceKindFits(i, kind)))
                            inventoryMessage = "Выберите слот сырья или топлива";
                        else if (!HostSupportsDeposits)
                            inventoryMessage = "Хост не поддерживает внесение в ящик";
                        else if (room <= 0 || (storage.counts[i] > 0 && (storage.kinds[i] != kind || IsTool(kind))))
                            inventoryMessage = "Выберите свободный или совместимый слот";
                        else
                            inventoryMessage = network && network.RequestDeposit(id, moveFrom, room, route)
                                ? "Предметы зарезервированы до ответа хоста" : "Не удалось создать резерв";
                    }
                    else if (furnace && i < 2)
                        inventoryMessage = "Забрать можно готовые продукты";
                    else if (storage.counts[i] > 0)
                    {
                        int amount = Mathf.Min(storage.counts[i], FreeFor(storage.kinds[i]), 1000);
                        inventoryMessage = amount == 0 ? "Нет свободного места" :
                            network && network.RequestBox(id, storage.kinds[i], amount, route)
                            ? "Ожидание ответа хоста" : "Запрос недоступен или уже отправлен";
                    }
                    return true;
                }
                inventoryMessage = "Перенос недоступен: проверьте свободное место и тип предмета";
                TransferStorage(storage, i, furnace, SaveNow);
                return true;
            }
            return false;
        }

        private bool UpgradeStorage(StorageData storage, Func<bool> persist)
        {
            if (SandboxNetwork.RequestedMode == 2 || !LocalWorldReady || storage == null) return false;
            int oldSize = storage.counts.Length;
            int newSize = oldSize == 12 ? 30 : oldSize == 30 ? 48 : 0;
            if (newSize == 0) { inventoryMessage = "Ящик уже улучшен"; return false; }
            int woodCost = oldSize == 12 ? 30 : 60;
            int stoneCost = oldSize == 12 ? 15 : 30;
            if (Count(ResourceKind.Wood) < woodCost || Count(ResourceKind.Stone) < stoneCost)
            {
                inventoryMessage = $"Нужно {woodCost} дерева и {stoneCost} камня";
                return false;
            }
            var oldKinds = storage.kinds; var oldCounts = storage.counts; var oldWear = storage.durability;
            var oldInventoryKinds = (ResourceKind[])kinds.Clone();
            var oldInventoryCounts = (int[])counts.Clone();
            var oldInventoryWear = (int[])durability.Clone();
            bool saved = false;
            try
            {
                Remove(ResourceKind.Wood, woodCost);
                Remove(ResourceKind.Stone, stoneCost);
                storage.kinds = new ResourceKind[newSize]; storage.counts = new int[newSize]; storage.durability = new int[newSize];
                Array.Copy(oldKinds, storage.kinds, oldSize); Array.Copy(oldCounts, storage.counts, oldSize); Array.Copy(oldWear, storage.durability, oldSize);
                bool networkSnapshotFits = SandboxNetwork.RequestedMode != 1 || NetworkStations() != null;
                saved = networkSnapshotFits && persist != null && persist();
                if (!saved) inventoryMessage = networkSnapshotFits ? "Не удалось сохранить улучшение ящика" : "Мир превышает сетевой лимит станций";
                else { activeStoragePage = 0; inventoryMessage = $"Вместимость ящика увеличена до {newSize} слотов"; }
                return saved;
            }
            catch { inventoryMessage = "Не удалось сохранить улучшение ящика"; return false; }
            finally
            {
                if (!saved)
                {
                    storage.kinds = oldKinds; storage.counts = oldCounts; storage.durability = oldWear;
                    oldInventoryKinds.CopyTo(kinds, 0); oldInventoryCounts.CopyTo(counts, 0); oldInventoryWear.CopyTo(durability, 0);
                }
            }
        }

        private bool SaveActiveContainerName()
        {
            if (!activeStorage || SandboxNetwork.RequestedMode == 2) { inventoryMessage = "Имя контейнера меняет хост"; return false; }
            string oldName = activeStorage.name;
            string nextName = NormalizeContainerName(containerNameDraft, "");
            if (string.IsNullOrEmpty(nextName)) { inventoryMessage = "Введите имя до 24 символов"; return false; }
            if (nextName == oldName) { inventoryMessage = "Имя не изменилось"; return true; }
            activeStorage.name = nextName;
            if (!SaveNow()) { activeStorage.name = oldName; inventoryMessage = "Не удалось сохранить имя"; return false; }
            containerNameDraft = nextName;
            inventoryMessage = "Имя сохранено";
            return true;
        }

        // Use the same rounded coordinates as station deltas and the existing 128-bit pickup wire ID.
        private static string BoxId(GameObject root, int slot, bool claim = false)
        {
            var key = StationKey(new StationRecord { kind = claim ? ResourceKind.ClaimCore : ResourceKind.WoodenStorage, position = root.transform.position });
            return Hash128.Compute(key + "/" + slot).ToString();
        }

        private static string FurnaceId(GameObject root, int slot)
        {
            var key = StationKey(new StationRecord { kind = ResourceKind.Furnace, position = root.transform.position });
            return Hash128.Compute(key + "/" + slot).ToString();
        }

        private static string BoxHostEndpoint(ulong owner) => "box-host:" + owner.ToString("x16");

        private static string DepositHostEndpoint(ulong owner) => "box-put-host:" + owner.ToString("x16");

        private static bool ValidDeposit(ResourceKind kind, int amount, int wear) =>
            amount > 0 && amount <= Limit(kind) && (IsTool(kind)
                ? amount == 1 && wear > 0 && wear <= ItemCatalog.Get(kind).Durability
                : wear == 0);

        internal bool BeginDeposit(string endpoint, string id, int from, int room)
            => ReserveDeposit(endpoint, id, from, room, SaveNow);

        private bool ReserveDeposit(string endpoint, string id, int from, int room, Func<bool> save)
        {
            if (!HostProfileReady || from < 0 || from >= Capacity) return false;
            var kind = kinds[from];
            int amount = Mathf.Min(1000, Mathf.Min(counts[from], room));
            int previousWear = durability[from];
            int wear = IsTool(kind) ? previousWear : 0;
            if (!ValidDeposit(kind, amount, wear)) return false;
            counts[from] -= amount;
            if (counts[from] == 0) durability[from] = 0;
            bool saved = false;
            try
            {
                saved = StoreRequest(endpoint, id, kind, amount, wear, save);
                if (saved) moveFrom = -1;
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    counts[from] += amount;
                    durability[from] = previousWear;
                }
            }
        }

        // Four IEEE 754 values fit the existing 128-bit request ID. Retries keep the original pose.
        private static string PlacementId(Vector3 point, float yaw)
        {
            string Bits(float value) => BitConverter.SingleToInt32Bits(value).ToString("x8");
            return Bits(point.x) + Bits(point.y) + Bits(point.z) + Bits(yaw);
        }

        private static bool ReadPlacement(string id, out Vector3 point, out float yaw)
        {
            point = default;
            yaw = 0;
            if (!Guid.TryParseExact(id, "N", out _) || id.Length != 32) return false;
            float Read(int offset) => BitConverter.Int32BitsToSingle(Convert.ToInt32(id.Substring(offset, 8), 16));
            point = new Vector3(Read(0), Read(8), Read(16));
            yaw = Read(24);
            return point.sqrMagnitude < float.PositiveInfinity && yaw >= 0 && yaw <= 360;
        }

        internal bool BeginPlacement(string endpoint, Vector3 point, float yaw, int slot)
        {
            string id = PlacementId(point, yaw);
            return HostSupportsClaimPlacement && slot >= 0 && slot < Capacity && kinds[slot] == ResourceKind.ClaimCore &&
                ReadPlacement(id, out _, out _) && BeginDeposit(endpoint, id, slot, 1);
        }

        internal PickupTransaction GrantPlacement(ulong owner, ulong sequence, string id, ResourceKind kind,
            int amount, Vector3? peer, string identity)
            => kind == ResourceKind.ClaimCore && amount == 1
                ? ResolvePlacement(owner, sequence, id, peer, identity, SaveNow) : null;

        private PickupTransaction ResolvePlacement(ulong owner, ulong sequence, string id, Vector3? peer,
            string identity, Func<bool> save)
        {
            const ResourceKind kind = ResourceKind.ClaimCore;
            if (!HostProfileReady || SandboxNetwork.RequestedMode != 1 || string.IsNullOrEmpty(identity) ||
                owner == 0 || !ReadPlacement(id, out var point, out float yaw)) return null;
            string endpoint = "claim-place-host:" + identity + "/" + owner.ToString("x16");
            var previous = FindPickup(endpoint);
            if (previous != null && previous.Matches(sequence, id, kind, 1))
                return previous.Settled ? previous : null;
            if (!peer.HasValue || sequence != (previous?.Sequence ?? 0UL) + 1 ||
                (previous == null && pickups.Count >= 1024)) return null;
            var result = new PickupTransaction(owner, endpoint);
            if (!result.Begin(sequence, id, kind, 1)) return null;

            var rotation = Quaternion.Euler(0, yaw, 0);
            var delta = point - peer.Value;
            bool allowed = delta.sqrMagnitude <= 25f && delta.x * delta.x + delta.z * delta.z >= 2.25f &&
                ClaimSiteError(GetComponent<HouseBuilder>(), point) == "" && CanBuildAt(point, identity);
            if (allowed)
            {
                Physics.SyncTransforms();
                var half = ClaimSize * .5f;
                half.y -= .06f;
                allowed = !Physics.CheckBox(point + Vector3.up * (half.y + .12f), half, rotation,
                    ~0, QueryTriggerInteraction.Ignore);
            }

            int index = previous == null ? pickups.Count : pickups.IndexOf(previous);
            if (previous == null) pickups.Add(result);
            else pickups[index] = result;
            GameObject core = null;
            bool saved = false;
            try
            {
                if (allowed)
                {
                    core = CreateClaimVisual();
                    core.transform.SetPositionAndRotation(point, rotation);
                    var box = core.AddComponent<BoxCollider>();
                    box.center = Vector3.up * (ClaimSize.y * .5f);
                    box.size = ClaimSize;
                    RegisterClaim(core, identity);
                    if (NetworkStations() == null)
                    {
                        RemoveClaim(core);
                        core = null;
                    }
                }
                if (!result.Complete(sequence, id, kind, core ? 0 : 1, 0) || !result.Settle(sequence, 0)) return null;
                saved = save();
                return saved ? result : null;
            }
            finally
            {
                if (!saved)
                {
                    if (previous == null) pickups.RemoveAt(index);
                    else pickups[index] = previous;
                    if (core) RemoveClaim(core);
                }
            }
        }

        internal const int BoxLockCost = 30;

        // The lock journal uses capacity as the command and echoes it on denial.
        // Upgrade prices also identify the expected source tier on retries.
        private const int TierTwoCost = 45;
        private const int TierThreeCost = 75;
        private static int UpgradeCost(int tier) => tier == 1 ? TierTwoCost : tier == 2 ? TierThreeCost : 0;
        internal static bool IsUpgradeCommand(int amount) => amount == TierTwoCost || amount == TierThreeCost;
        private const int UnlockCommand = 1;
        private const int LockCommand = 2;
        private static bool ValidLockCommand(int value)
            => IsUpgradeCommand(value) || value == BoxLockCost || value == UnlockCommand || value == LockCommand;

        private bool OwnsClaim(GameObject root, string identity) =>
            root && !string.IsNullOrEmpty(identity) && claimAccess.TryGetValue(root, out var access) &&
            access.owner == identity;

        internal bool BeginClaimLock(string endpoint, GameObject root, string identity, bool upgrade)
        {
            if (!HostSupportsClaimLock || !OwnsClaim(root, identity)) return false;
            var current = GetLock(root);
            if (upgrade) return HostSupportsClaimUpgrade && current != null && current.owner == identity &&
                ReserveBoxLock(endpoint, root, SaveNow, UpgradeCost(current.tier), claim: true);
            return current == null ? ReserveBoxLock(endpoint, root, SaveNow, claim: true)
                : HostSupportsClaimToggle && QueueLockState(endpoint, root, identity, SaveNow, claim: true);
        }

        internal bool BeginBoxLock(string endpoint, GameObject root, string identity, bool upgrade)
        {
            if (!root || !storages.ContainsKey(root)) return false;
            var current = GetLock(root);
            if (upgrade) return HostSupportsBoxUpgrade && current != null && current.owner == identity &&
                ReserveBoxLock(endpoint, root, SaveNow, UpgradeCost(current.tier));
            if (current == null) return HostSupportsBoxLock && ReserveBoxLock(endpoint, root, SaveNow);
            return HostSupportsBoxToggle && QueueLockState(endpoint, root, identity, SaveNow);
        }

        private bool QueueLockState(string endpoint, GameObject root, string identity, Func<bool> save, bool claim = false)
        {
            var current = GetLock(root);
            return HostProfileReady && current != null && current.owner == identity &&
                StoreRequest(endpoint, BoxId(root, -1, claim), ResourceKind.Metal,
                    current.locked ? UnlockCommand : LockCommand, 0, save);
        }

        private bool ReserveBoxLock(string endpoint, GameObject root, Func<bool> save, int cost = BoxLockCost, bool claim = false)
        {
            if (!HostProfileReady || !root || !(claim ? claimContainers : storages).ContainsKey(root) || cost <= 0 ||
                cost != (GetLock(root) is LockData current ? UpgradeCost(current.tier) : BoxLockCost) ||
                Count(ResourceKind.Metal) < cost) return false;
            var before = (int[])counts.Clone();
            bool saved = false;
            try
            {
                Remove(ResourceKind.Metal, cost);
                return saved = StoreRequest(endpoint, BoxId(root, -1, claim), ResourceKind.Metal, cost, 0, save);
            }
            finally
            {
                if (!saved) before.CopyTo(counts, 0);
            }
        }

        internal PickupTransaction GrantBoxLock(ulong owner, ulong sequence, string id, ResourceKind kind,
            int amount, Vector3? position, string identity, bool claim)
            => ResolveBoxLock(owner, sequence, id, kind, amount, position, identity, SaveNow, claim);

        private PickupTransaction ResolveBoxLock(ulong owner, ulong sequence, string id, ResourceKind kind,
            int amount, Vector3? position, string identity, Func<bool> save, bool claim = false)
        {
            if (!HostProfileReady || SandboxNetwork.RequestedMode == 2 || string.IsNullOrEmpty(identity) ||
                (claim && SandboxNetwork.RequestedMode != 1) ||
                owner == 0 || kind != ResourceKind.Metal || !ValidLockCommand(amount)) return null;
            // Bind retries to the verified key as well as the client's journal.
            string endpoint = (claim ? "claim-lock-host:" : "box-lock-host:") + identity + "/" + owner.ToString("x16");
            var previous = FindPickup(endpoint);
            if (previous != null && previous.Matches(sequence, id, kind, amount))
                return previous.Settled ? previous : null;
            if (!position.HasValue || sequence != (previous?.Sequence ?? 0UL) + 1 ||
                (previous == null && pickups.Count >= 1024)) return null;
            var result = new PickupTransaction(owner, endpoint);
            if (!result.Begin(sequence, id, kind, amount)) return null;
            bool upgrade = IsUpgradeCommand(amount);
            GameObject target = null;
            LockData original = null;
            foreach (var root in (claim ? claimContainers : storages).Keys)
            {
                if (!root || !((root.transform.position - position.Value).sqrMagnitude <= 16f) ||
                    BoxId(root, -1, claim) != id || (claim && !OwnsClaim(root, identity))) continue;
                original = GetLock(root);
                if (amount == BoxLockCost
                    ? original == null && CanBuildAt(root.transform.position, identity)
                    : original != null && original.owner == identity &&
                      (!upgrade || (UpgradeCost(original.tier) == amount && CanBuildAt(root.transform.position, identity))))
                    target = root;
                break;
            }
            int status = target ? 0 : amount;
            if (!result.Complete(sequence, id, kind, status, 0) || !result.Settle(sequence, 0)) return null;
            int index = previous == null ? pickups.Count : pickups.IndexOf(previous);
            if (previous == null) pickups.Add(result);
            else pickups[index] = result;
            bool saved = false;
            try
            {
                if (target)
                {
                    locks[target] = new LockData { owner = identity, tier = upgrade ? original.tier + 1 : (original?.tier ?? 1),
                        locked = upgrade ? original.locked : amount != UnlockCommand };
                    if (NetworkStations() == null) return null;
                }
                saved = save();
                return saved ? result : null;
            }
            finally
            {
                if (!saved)
                {
                    if (target && original != null) locks[target] = original;
                    else if (target) ForgetLock(target);
                    if (previous == null) pickups.RemoveAt(index);
                    else pickups[index] = previous;
                }
            }
        }

        private bool SettleLockState(PickupTransaction request, int result, Func<bool> save)
        {
            if (request != FindPickup(request.Endpoint) || !request.Pending ||
                (request.Capacity != UnlockCommand && request.Capacity != LockCommand) ||
                (result != 0 && result != request.Capacity)) return false;
            // A denial is a status code, never a metal refund.
            var receipt = request.Copy();
            if (!receipt.Complete(request.Sequence, request.Id, request.Kind, result, 0) ||
                !receipt.Settle(request.Sequence, 0)) return false;
            int index = pickups.IndexOf(request);
            pickups[index] = receipt;
            bool saved = false;
            try { return saved = save(); }
            finally { if (!saved) pickups[index] = request; }
        }

        internal bool BeginBox(string endpoint, string id, ResourceKind kind, int amount)
            => BeginRequest(endpoint, id, kind, amount);

        internal void ReceiveBox(string endpoint, ulong owner, ulong sequence, string id,
            ResourceKind kind, int count, int wear, bool deposit = false, bool lockOperation = false, bool placement = false)
        {
            var request = FindPickup(endpoint);
            if (request == null || !request.Pending || request.Owner != owner ||
                !request.Matches(sequence, id, kind, request.Capacity) || count > request.Capacity) return;
            if (placement)
            {
                if (kind != ResourceKind.ClaimCore || wear != 0 || request.Capacity != 1) return;
                lockNoticeUntil = Time.unscaledTime + 3f;
            }
            if (deposit && wear != (count == 0 ? 0 : request.ReservedWear)) return;
            if (lockOperation)
            {
                if (kind != ResourceKind.Metal || wear != 0 || (count != 0 && count != request.Capacity)) return;
                pickingMessage = "";
                lockNoticeUntil = Time.unscaledTime + 3f;
                if (request.Capacity == UnlockCommand || request.Capacity == LockCommand)
                {
                    inventoryMessage = !SettleLockState(request, count, SaveNow) ? "Запрос будет повторён" :
                        count != 0 ? "Хост отклонил изменение замка" :
                        endpoint.StartsWith("claim-lock-client:", StringComparison.Ordinal)
                            ? (request.Capacity == LockCommand ? "Сердце заперто" : "Сердце отперто") :
                        request.Capacity == LockCommand ? "Ящик заперт" : "Ящик отперт";
                    return;
                }
            }
            if (FreeFor(kind) < count)
            {
                inventoryMessage = "Освободите место для получения предметов";
                return;
            }
            if (!ApplyPickup(request, sequence, id, kind, count, wear, SaveNow, true))
                inventoryMessage = "Не удалось сохранить перенос, запрос будет повторён";
            else if (placement)
                inventoryMessage = count == 0 ? "Сердце установлено" : "Хост отказал, сердце возвращено";
            else if (lockOperation)
            {
                inventoryMessage = count != 0 ? "Хост отказал, металл возвращён" :
                    IsUpgradeCommand(request.Capacity) ? "Замок улучшен" : "Замок установлен";
            }
            else if (deposit)
                inventoryMessage = $"Внесено {request.Capacity - count}, возвращено {count}";
            else inventoryMessage = count == 0 ? "Контейнер или предмет недоступен" : "Предметы получены";
        }

        internal PickupTransaction GrantBox(ulong owner, ulong sequence, string id, ResourceKind kind,
            int capacity, Vector3? position, int? depositWear = null, string verifiedOwner = null, ContainerRoute route = ContainerRoute.Box)
            => ResolveBox(owner, sequence, id, kind, capacity, position, SaveNow, depositWear, verifiedOwner, route);

        private PickupTransaction ResolveBox(ulong owner, ulong sequence, string id, ResourceKind kind,
            int capacity, Vector3? position, Func<bool> save, int? depositWear = null, string verifiedOwner = null, ContainerRoute route = ContainerRoute.Box)
        {
            if (!HostProfileReady || owner == 0) return null;
            bool deposit = depositWear.HasValue;
            int reservedWear = depositWear ?? 0;
            if (deposit && !ValidDeposit(kind, capacity, reservedWear)) return null;
            bool furnace = route == ContainerRoute.Furnace;
            bool claim = route == ContainerRoute.Claim;
            if (claim && (string.IsNullOrEmpty(verifiedOwner) || SandboxNetwork.RequestedMode == 2)) return null;
            if (furnace && (FurnaceSlot(kind) < 0 || string.IsNullOrEmpty(verifiedOwner) || SandboxNetwork.RequestedMode == 2 || reservedWear != 0)) return null;
            string endpoint = claim
                ? (deposit ? "claim-put-host:" : "claim-host:") + verifiedOwner + "/" + owner.ToString("x16")
                : furnace
                ? (deposit ? "furnace-put-host:" : "furnace-host:") + verifiedOwner + "/" + owner.ToString("x16")
                : deposit ? DepositHostEndpoint(owner) : BoxHostEndpoint(owner);
            var previous = FindPickup(endpoint);
            if (previous != null && previous.Matches(sequence, id, kind, capacity))
                return previous.Settled && previous.ReservedWear == reservedWear ? previous : null;
            if (!position.HasValue || sequence != (previous?.Sequence ?? 0UL) + 1 ||
                (previous == null && pickups.Count >= 1024)) return null;
            var result = new PickupTransaction(owner, endpoint);
            if (!result.Begin(sequence, id, kind, capacity, reservedWear)) return null;

            StorageData source = null;
            int slot = 0, count = 0, wear = 0;
            if (!furnace)
            {
                foreach (var pair in (claim ? claimContainers : storages))
                {
                    var root = pair.Key;
                    if (claim && !CanAccessClaim(root, verifiedOwner)) continue;
                    var access = GetLock(root);
                    if (!root || (access?.locked == true && (verifiedOwner == null || access.owner != verifiedOwner)) ||
                        !((root.transform.position - position.Value).sqrMagnitude <= 16f)) continue;
                    var storage = pair.Value;
                    for (int i = 0; i < storage.counts.Length; i++)
                    {
                        int stored = storage.counts[i];
                        if (stored > 0 && storage.kinds[i] != kind) continue;
                        if (deposit ? stored >= Limit(kind) || (stored > 0 && IsTool(kind)) : stored <= 0) continue;
                        if (BoxId(root, i, claim) != id) continue;
                        source = storage;
                        slot = i;
                        count = Mathf.Min(capacity, deposit ? Limit(kind) - stored : stored);
                        wear = deposit || !IsTool(kind) ? 0 : storage.durability[i];
                        break;
                    }
                    if (source != null) break;
                }
            }
            else
            {
                int target = FurnaceSlot(kind);
                bool validDirection = target >= 0 && (deposit ? target < 2 : target >= 2);
                if (validDirection)
                {
                    foreach (var pair in furnaceStates)
                    {
                        var root = pair.Key;
                        if (!root || !((root.transform.position - position.Value).sqrMagnitude <= 16f) ||
                            FurnaceId(root, target) != id || !CanBuildAt(root.transform.position, verifiedOwner)) continue;
                        var access = GetLock(root);
                        if (access?.locked == true && access.owner != verifiedOwner) continue;
                        var storage = pair.Value.storage;
                        int stored = storage.counts[target];
                        if (stored > 0 && storage.kinds[target] != kind) continue;
                        if (deposit && stored > 0 && storage.kinds[target] != kind) continue;
                        if (deposit && target == 0 && kind == ResourceKind.Berries && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.CookedBerries) continue;
                        if (deposit && target == 0 && kind == ResourceKind.IronOre && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.Metal) continue;
                        int available = deposit ? Limit(kind) - stored : stored;
                        if (available <= 0) continue;
                        source = storage;
                        slot = target;
                        count = Mathf.Min(capacity, available);
                        break;
                    }
                }
            }
            // Both directions journal the amount due to the client, including a full refund on denial.
            int due = deposit ? capacity - count : count;
            if (deposit && due > 0) wear = reservedWear;
            if (!result.Complete(sequence, id, kind, due, wear) || !result.Settle(sequence, 0)) return null;
            int index = previous == null ? pickups.Count : pickups.IndexOf(previous);
            if (previous == null) pickups.Add(result);
            else pickups[index] = result;
            var oldKind = source == null ? default : source.kinds[slot];
            int oldWear = source == null ? 0 : source.durability[slot];
            int change = deposit ? count : -count;
            if (source != null)
            {
                source.counts[slot] += change;
                if (deposit)
                {
                    source.kinds[slot] = kind;
                    source.durability[slot] = reservedWear;
                }
            }
            bool saved = false;
            try
            {
                saved = save();
                return saved ? result : null;
            }
            finally
            {
                if (!saved)
                {
                    if (source != null)
                    {
                        source.counts[slot] -= change;
                        source.kinds[slot] = oldKind;
                        source.durability[slot] = oldWear;
                    }
                    if (previous == null) pickups.RemoveAt(index);
                    else pickups[index] = previous;
                }
            }
        }

        private bool CanEditLocalStorage()
        {
            if (SandboxNetwork.RequestedMode != 2 && LocalWorldReady) return true;
            inventoryMessage = profileConflict ? "Конфликт сохранения. Перезайдите в игру" : "Хранилище пока недоступно";
            return false;
        }

        private void ToggleFurnace(FurnaceState state, Func<bool> persist)
        {
            if (!CanEditLocalStorage()) return;
            bool previous = state.enabled;
            bool saved = false;
            try
            {
                state.enabled = !previous;
                saved = persist();
                inventoryMessage = saved ? "" : "Не удалось сохранить режим печи";
            }
            finally
            {
                if (!saved) state.enabled = previous;
            }
        }

        // Add can fill several stacks. Keep the existing arrays so any open UI retains its references.
        private void TransferStorage(StorageData storage, int slot, bool furnace, Func<bool> persist)
        {
            if (!CanEditLocalStorage()) return;
            int from = moveFrom;
            bool deposit = from >= 0 && counts[from] > 0;
            int amount = storage.counts[slot];
            if (deposit)
            {
                var kind = kinds[from];
                if (furnace && (slot >= 2 || !FurnaceKindFits(slot, kind) ||
                    (storage.counts[slot] > 0 && storage.kinds[slot] != kind) ||
                    (slot == 0 && kind == ResourceKind.Berries && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.CookedBerries) ||
                    (slot == 0 && kind == ResourceKind.IronOre && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.Metal))) return;
                if (amount > 0 && (storage.kinds[slot] != kind || IsTool(kind))) return;
                amount = Mathf.Min(counts[from], Limit(kind) - amount);
            }
            if (amount <= 0) return;

            var previous = (storage.kinds[slot], storage.counts[slot], storage.durability[slot]);
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            bool saved = false;
            try
            {
                if (deposit)
                {
                    storage.kinds[slot] = kinds[from];
                    storage.durability[slot] = durability[from];
                    storage.counts[slot] += amount;
                    counts[from] -= amount;
                }
                else
                {
                    int moved = Add(storage.kinds[slot], amount, storage.durability[slot]);
                    if (moved == 0) { inventoryMessage = "Нет свободного места"; return; }
                    storage.counts[slot] -= moved;
                }
                saved = persist();
                if (saved && deposit) moveFrom = -1;
                inventoryMessage = saved ? "" : "Не удалось сохранить перенос предметов";
            }
            finally
            {
                if (!saved)
                {
                    (storage.kinds[slot], storage.counts[slot], storage.durability[slot]) = previous;
                    oldKinds.CopyTo(kinds, 0);
                    oldCounts.CopyTo(counts, 0);
                    oldWear.CopyTo(durability, 0);
                }
            }
        }

        private bool QuickTransferToStorage(StorageData storage, bool furnace, Func<bool> persist)
        {
            if (SandboxNetwork.RequestedMode == 2)
                return QuickTransferToStorageNetwork(storage, furnace);
            if (!CanEditLocalStorage() || moveFrom < 0 || moveFrom >= Capacity || counts[moveFrom] <= 0)
            {
                inventoryMessage = "Выберите предмет в инвентаре";
                return false;
            }

            int source = moveFrom;
            ResourceKind kind = kinds[source];
            if (furnace && (IsTool(kind) || FurnaceSlot(kind) < 0 || FurnaceSlot(kind) >= 2))
            {
                inventoryMessage = "Этот предмет нельзя загрузить в печь";
                return false;
            }

            int remaining = counts[source];
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            var oldStorageKinds = (ResourceKind[])storage.kinds.Clone();
            var oldStorageCounts = (int[])storage.counts.Clone();
            var oldStorageWear = (int[])storage.durability.Clone();
            bool saved = false;
            try
            {
                // Merge into compatible stacks before using empty slots. Furnace slots are fixed.
                for (int pass = 0; pass < 2 && remaining > 0; pass++)
                {
                    for (int i = 0; i < storage.counts.Length && remaining > 0; i++)
                    {
                        if (furnace && (i >= 2 || !FurnaceKindFits(i, kind) || (storage.counts[i] > 0 && storage.kinds[i] != kind) ||
                            (i == 0 && kind == ResourceKind.Berries && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.CookedBerries) ||
                            (i == 0 && kind == ResourceKind.IronOre && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.Metal))) continue;
                        bool empty = storage.counts[i] == 0;
                        if (pass == 0 ? empty || storage.kinds[i] != kind : !empty) continue;
                        int moved = Mathf.Min(remaining, Limit(kind) - storage.counts[i]);
                        if (moved <= 0) continue;
                        storage.kinds[i] = kind;
                        storage.durability[i] = IsTool(kind) ? durability[source] : 0;
                        storage.counts[i] += moved;
                        remaining -= moved;
                    }
                }

                int movedTotal = counts[source] - remaining;
                if (movedTotal <= 0)
                {
                    inventoryMessage = "В хранилище нет места";
                    return false;
                }
                counts[source] = remaining;
                if (remaining == 0) durability[source] = 0;
                saved = persist();
                if (saved && remaining == 0) moveFrom = -1;
                inventoryMessage = saved
                    ? (remaining > 0 ? "Часть предметов осталась в инвентаре" : "Предметы перенесены")
                    : "Не удалось сохранить перенос предметов";
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    oldKinds.CopyTo(kinds, 0);
                    oldCounts.CopyTo(counts, 0);
                    oldWear.CopyTo(durability, 0);
                    oldStorageKinds.CopyTo(storage.kinds, 0);
                    oldStorageCounts.CopyTo(storage.counts, 0);
                    oldStorageWear.CopyTo(storage.durability, 0);
                }
            }
        }

        private bool QuickTransferToStorageNetwork(StorageData storage, bool furnace)
        {
            if (moveFrom < 0 || moveFrom >= Capacity || counts[moveFrom] <= 0)
            {
                inventoryMessage = "Выберите предмет в инвентаре";
                return false;
            }
            bool claim = claimContainers.ContainsKey(activeStorage);
            var network = GetComponent<SandboxNetwork>();
            if (!network || !HostSupportsDeposits ||
                (claim && !HostSupportsClaimTransfer) ||
                (furnace && (!HostSupportsFurnaceTransfer || network.VerifiedBoxOwner == null)))
            {
                inventoryMessage = "Хост не поддерживает быстрый перенос";
                return false;
            }

            ResourceKind kind = kinds[moveFrom];
            if (furnace && (IsTool(kind) || FurnaceSlot(kind) < 0 || FurnaceSlot(kind) >= 2))
            {
                inventoryMessage = "Этот предмет нельзя загрузить в печь";
                return false;
            }
            int target = -1;
            for (int pass = 0; pass < 2 && target < 0; pass++)
            {
                for (int i = 0; i < storage.counts.Length; i++)
                {
                    if (furnace && (i >= 2 || !FurnaceKindFits(i, kind) || (storage.counts[i] > 0 && storage.kinds[i] != kind) ||
                        (i == 0 && kind == ResourceKind.Berries && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.CookedBerries) ||
                        (i == 0 && kind == ResourceKind.IronOre && storage.counts[2] > 0 && storage.kinds[2] != ResourceKind.Metal))) continue;
                    bool empty = storage.counts[i] == 0;
                    if (pass == 0 ? empty || storage.kinds[i] != kind : !empty) continue;
                    if (storage.counts[i] < Limit(kind)) { target = i; break; }
                }
            }
            if (target < 0)
            {
                inventoryMessage = "В хранилище нет места";
                return false;
            }
            int room = Limit(kind) - storage.counts[target];
            string id = furnace ? FurnaceId(activeStorage, target) : BoxId(activeStorage, target, claim);
            var route = claim ? ContainerRoute.Claim : furnace ? ContainerRoute.Furnace : ContainerRoute.Box;
            bool requested = network.RequestDeposit(id, moveFrom, room, route);
            inventoryMessage = requested
                ? "Один слот зарезервирован до ответа хоста"
                : "Не удалось создать резерв переноса";
            return requested;
        }

#if UNITY_EDITOR
        internal void CheckBoxTransfer()
        {
            var root = new GameObject("Проверка ящика LAN");
            var storage = new StorageData();
            var journal = pickups;
            int oldMove = moveFrom;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            try
            {
                pickups = new List<PickupTransaction>();
                storages.Add(root, storage);
                const ResourceKind wood = ResourceKind.Wood;
                storage.kinds[3] = wood;
                storage.counts[3] = 5;
                string id = BoxId(root, 3);
                int writes = 0;
                PickupTransaction Take(ulong sequence, Vector3? position, int amount = 3) =>
                    ResolveBox(42, sequence, id, wood, amount, position, () => ++writes > 1);
                if (Take(1, Vector3.zero) != null || pickups.Count != 0 || storage.counts[3] != 5 ||
                    Take(1, Vector3.zero)?.Count != 3 || storage.counts[3] != 2)
                    throw new InvalidOperationException("Ошибка отката выдачи ящика");
                var json = JsonUtility.ToJson(new SaveData
                {
                    pickups = pickups, kinds = kinds, counts = counts, durability = durability
                });
                var restored = JsonUtility.FromJson<SaveData>(json);
                ValidateInventory(restored);
                pickups = restored.pickups;
                if (Take(1, null)?.Count != 3 || Take(1, Vector3.zero, 2) != null ||
                    Take(3, Vector3.zero) != null || writes != 2 || storage.counts[3] != 2)
                    throw new InvalidOperationException("Повторное списание из ящика");
                RestoreLock(root, new LockData { owner = "test" });
                if (Take(2, Vector3.zero)?.Count != 0) throw new InvalidOperationException("Ящик заперт");
                ForgetLock(root);
                if (Take(2, Vector3.zero)?.Count != 0 || Take(3, Vector3.one * 10)?.Count != 0 ||
                    Take(4, Vector3.zero)?.Count != 2 || storage.counts[3] != 0)
                    throw new InvalidOperationException("Ошибка проверки доступа к ящику");

                const string owner = "lan-box-v1:owner";
                RestoreLock(root, new LockData { owner = owner });
                PickupTransaction Move(ulong sequence, string identity, int? deposit) =>
                    ResolveBox(73, sequence, id, wood, 1, Vector3.zero, () => true, deposit, identity);
                if (Move(1, "lan-box-v1:other", 0)?.Count != 1 || storage.counts[3] != 0 ||
                    Move(2, owner, 0)?.Count != 0 || storage.counts[3] != 1 ||
                    Move(1, "lan-box-v1:other", null)?.Count != 0 || storage.counts[3] != 1 ||
                    Move(2, owner, null)?.Count != 1 || storage.counts[3] != 0)
                    throw new InvalidOperationException("Ошибка доступа владельца к запертому ящику");
                ForgetLock(root);

                var record = new StationRecord { kind = ResourceKind.WoodenStorage, storage = storage };
                var delta = new StationDelta();
                delta.upserts.Add(record);
                if (MergeStationChanges(new[] { record }, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Разрешена перезапись ящика");
                delta.upserts.Clear();
                delta.removals.Add(StationKey(record));
                if (MergeStationChanges(new[] { record }, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Разрешено удаление ящика");

                Array.Clear(counts, 0, Capacity);
                var request = new PickupTransaction(42, "box-client:test");
                pickups.Add(request);
                bool Accept(bool save) => ApplyPickup(request, 1, id, wood, 3, 0, () => save, true);
                if (!request.Begin(1, id, wood, 3) || Accept(false) || counts[0] != 0 ||
                    !Accept(true) || Accept(true) || counts[0] != 3 || PickupToSend(request.Endpoint) != null)
                    throw new InvalidOperationException("Ошибка подтверждения выдачи ящика");
                CheckBoxDeposit(storage, id);
                CheckBoxLocks(root);
            }
            finally
            {
                moveFrom = oldMove;
                pickups = journal;
                oldKinds.CopyTo(kinds, 0);
                oldCounts.CopyTo(counts, 0);
                oldWear.CopyTo(durability, 0);
                storages.Remove(root);
                ForgetLock(root);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private void CheckRemoteInstallation(GameObject root, bool claim = false)
        {
            string endpoint = claim ? "claim-lock-client:test" : "box-lock-client:test";
            string identity = claim ? claimAccess[root].owner : "lan-box-v1:first";
            const ResourceKind metal = ResourceKind.Metal;
            Array.Clear(counts, 0, Capacity);
            Array.Clear(durability, 0, Capacity);
            kinds[0] = kinds[1] = metal;
            counts[0] = counts[1] = 15;
            bool Reserve(bool save) => ReserveBoxLock(endpoint, root, () => save, claim: claim);
            if (Reserve(false) || counts[0] != 15 || counts[1] != 15 || FindPickup(endpoint) != null ||
                !Reserve(true) || Count(metal) != 0)
                throw new InvalidOperationException("Ошибка резерва металла");
            var pending = PickupToSend(endpoint);
            int writes = 0;
            PickupTransaction Install(string key, Vector3? position) =>
                ResolveBoxLock(pending.Owner, 1, pending.Id, metal, 30, position, key, () => ++writes > 1, claim);
            if (claim)
            {
                claimAccess[root].authorized = new[] { "guest" };
                if (pending.Id != BoxId(root, -1, true) ||
                    ResolveBoxLock(pending.Owner, 1, pending.Id, metal, TierTwoCost, Vector3.zero,
                        identity, () => true, true) != null ||
                    ResolveBoxLock(pending.Owner, 1, pending.Id, metal, 30, Vector3.zero,
                        "guest", () => true, true)?.Count != 30 || GetLock(root) != null)
                    throw new InvalidOperationException("Гость получил право на замок сердца");
            }
            if (Install(null, Vector3.zero) != null || writes != 0 || Install(identity, Vector3.zero) != null ||
                GetLock(root) != null || Install(identity, Vector3.zero)?.Count != 0 ||
                GetLock(root)?.owner != identity || !GetLock(root).locked ||
                Install("lan-box-v1:second", Vector3.zero)?.Count != 30 || GetLock(root).owner != identity)
                throw new InvalidOperationException("Ошибка назначения владельца замка");
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData
            {
                pickups = pickups, kinds = kinds, counts = counts, durability = durability
            }));
            ValidateInventory(data);
            pickups = data.pickups;
            pending = PickupToSend(endpoint);
            ForgetLock(root);
            if (Install(identity, null)?.Count != 0 || Install("lan-box-v1:second", Vector3.zero)?.Count != 30 ||
                writes != 3 || GetLock(root) != null ||
                !ApplyPickup(pending, 1, pending.Id, metal, 0, 0, () => true, true) || Count(metal) != 0)
                throw new InvalidOperationException("Повтор установки после загрузки");
            counts[0] = 30;
            if (!Reserve(true)) throw new InvalidOperationException("Нет второго резерва металла");
            pending = PickupToSend(endpoint);
            var denied = ResolveBoxLock(pending.Owner, 2, pending.Id, metal, 30, Vector3.one * 10, identity, () => true, claim);
            bool Refund(bool save) => ApplyPickup(pending, 2, pending.Id, metal, 30, 0, () => save, true);
            if (denied?.Count != 30 || Refund(false) || Count(metal) != 0 || !Refund(true) ||
                Refund(true) || Count(metal) != 30 || GetLock(root) != null)
                throw new InvalidOperationException("Ошибка возврата металла");
        }

        private void CheckRemoteLockState(GameObject root, bool claim = false)
        {
            string endpoint = claim ? "claim-lock-client:toggle" : "box-lock-client:toggle";
            string key = claim ? claimAccess[root].owner : "lan-box-v1:toggle";
            const ResourceKind metal = ResourceKind.Metal;
            int before = Count(metal);
            RestoreLock(root, new LockData { owner = key, tier = 3 });
            bool Queue(bool save) => QueueLockState(endpoint, root, key, () => save, claim);
            if (Queue(false) || FindPickup(endpoint) != null || !Queue(true) || Queue(true))
                throw new InvalidOperationException("Ошибка записи команды замка");
            var pending = PickupToSend(endpoint);
            int writes = 0;
            PickupTransaction Send(string identity, Vector3? position, bool save = true) =>
                ResolveBoxLock(pending.Owner, pending.Sequence, pending.Id, metal, pending.Capacity,
                    position, identity, () => { writes++; return save; }, claim);
            if (pending.Capacity != UnlockCommand || Send(claim ? "guest" : "other", Vector3.zero)?.Count != UnlockCommand ||
                Send(key, Vector3.zero, false) != null || !GetLock(root).locked ||
                Send(key, Vector3.zero)?.Count != 0 || GetLock(root).locked || GetLock(root).tier != 3)
                throw new InvalidOperationException("Ошибка проверки владельца или отката замка");
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData
            {
                pickups = pickups, kinds = kinds, counts = counts, durability = durability
            }));
            ValidateInventory(data);
            pickups = data.pickups;
            pending = PickupToSend(endpoint);
            GetLock(root).locked = true;
            if (Send(key, null)?.Count != 0 || writes != 3 || !GetLock(root).locked ||
                SettleLockState(pending, LockCommand, () => true) || SettleLockState(pending, 0, () => false) ||
                !SettleLockState(pending, 0, () => true) || SettleLockState(pending, 0, () => true))
                throw new InvalidOperationException("Повтор команды изменил замок или квитанцию");
            GetLock(root).locked = false;
            if (!Queue(true)) throw new InvalidOperationException("Нет команды запирания");
            pending = PickupToSend(endpoint);
            if (pending.Capacity != LockCommand || Send(key, Vector3.one * 10)?.Count != LockCommand ||
                Send(key, Vector3.zero)?.Count != LockCommand || GetLock(root).locked ||
                !SettleLockState(pending, LockCommand, () => true) || !Queue(true))
                throw new InvalidOperationException("Повтор отказа по дистанции");
            pending = PickupToSend(endpoint);
            if (Send(key, Vector3.zero)?.Count != 0 || !GetLock(root).locked || GetLock(root).owner != key ||
                !SettleLockState(pending, 0, () => true) || Count(metal) != before)
                throw new InvalidOperationException("Ошибка запирания контейнера");
            ForgetLock(root);
        }

        private void CheckStationProfileRecovery(SaveData guest, int index)
        {
            string json = JsonUtility.ToJson(guest);
            var local = JsonUtility.FromJson<SaveData>(json);
            var server = JsonUtility.FromJson<SaveData>(json);
            var remote = new DatabaseSnapshot { revision = 7, payload = server };
            local.profileRevision = 7;
            local.syncedPickups = PickupStamp(local);
            void Expect(ProfileSource expected)
            {
                if (ChooseProfile(local, remote) != expected || ChooseBackup(local, remote) != expected)
                    throw new InvalidOperationException("Ошибка выбора снимка станций после смены роли");
            }

            // Same receipts, different lock. The old format has no acknowledged baseline.
            server.scene = server.stationScene;
            server.stationScene = null;
            Expect(ProfileSource.Local);
            server.stations[index].lockData.tier = 1;
            Expect(ProfileSource.Conflict);
            local.syncedStations = StationStamp(server);
            Expect(ProfileSource.Local);
            remote.revision++;
            Expect(ProfileSource.Conflict);
            local.syncedStations = StationStamp(local);
            Expect(ProfileSource.Remote);
            local.stations = Array.Empty<StationRecord>();
            Expect(ProfileSource.Conflict);
            local.stations = guest.stations;
            local.stationScene = "OtherIsland";
            Expect(ProfileSource.Conflict);

            local.stationScene = guest.stationScene;
            local.syncedStations = StationStamp(server);
            local.profileAttempt = server.profileAttempt = Guid.NewGuid().ToString("N");
            Expect(ProfileSource.Conflict);
            if (CanAcceptRetry(local, remote, local.pickups))
                throw new InvalidOperationException("Подтверждён другой замок после конфликта записи");
            server.stations[index].lockData.tier = 2;
            if (ChooseProfile(local, remote) != ProfileSource.Accepted ||
                ChooseBackup(local, remote) != ProfileSource.Remote ||
                !CanAcceptRetry(local, remote, local.pickups))
                throw new InvalidOperationException("Потеряно подтверждение снимка станций");
        }

        private void CheckStationSceneRecovery(SaveData guest)
        {
            string original = JsonUtility.ToJson(guest);
            string Snapshot() => JsonUtility.ToJson(new StationWorld { stations = CaptureStations() });
            string live = Snapshot();
            var host = JsonUtility.FromJson<SaveData>(original);
            string other = gameObject.scene.name + "_Other";
            void ExpectBlocked()
            {
                string before = JsonUtility.ToJson(host);
                try { LoadProfileStations(host, false); }
                catch (StationSceneMismatch)
                {
                    if (JsonUtility.ToJson(host) != before || Snapshot() != live)
                        throw new InvalidOperationException("Отказ загрузки изменил станции или квитанции");
                    return;
                }
                throw new InvalidOperationException("Разрешена запись поверх другого острова");
            }

            // The player position matches the active scene, but the island does not.
            host.scene = gameObject.scene.name;
            host.stationScene = other;
            ExpectBlocked();
            host.stationScene = null;
            host.scene = other;
            ExpectBlocked();
            host.scene = null;
            ExpectBlocked();

            host.scene = other;
            host.stations = Array.Empty<StationRecord>();
            LoadProfileStations(host, false);
            if (Snapshot() != live || JsonUtility.ToJson(guest) != original)
                throw new InvalidOperationException("Пустой остров изменил станции после смены роли");
        }

        private SaveData CheckLockRoleRecovery(GameObject root, bool claim, string key)
        {
            var previousStations = retainedHostStations;
            var previousScene = retainedHostScene;
            var live = GetLock(root);
            try
            {
                // Simulate a lost reply and a v1 host profile opened twice as a guest.
                var data = new SaveData { scene = "HostIsland", stations = CaptureStations(),
                    pickups = pickups, kinds = kinds, counts = counts, durability = durability };
                string json = JsonUtility.ToJson(data);
                live.tier = 3;
                for (int i = 0; i < 2; i++)
                {
                    data = JsonUtility.FromJson<SaveData>(json);
                    ValidateInventory(data);
                    LoadProfileStations(data, true);
                    if (GetLock(root) != live || live.tier != 3)
                        throw new InvalidOperationException("Станции хоста изменили мир гостя");
                    data = new SaveData { scene = "GuestIsland", pickups = data.pickups,
                        kinds = data.kinds, counts = data.counts, durability = data.durability };
                    WriteProfileStations(data, true, Array.Empty<StationRecord>());
                    json = JsonUtility.ToJson(data);
                }
                data = JsonUtility.FromJson<SaveData>(json);
                ValidateInventory(data);
                var kind = claim ? ResourceKind.ClaimCore : ResourceKind.WoodenStorage;
                var record = Array.Find(data.stations, item => item.kind == kind &&
                    item.position == root.transform.position);
                if (StationScene(data) != "HostIsland" || data.scene != "GuestIsland" ||
                    record?.lockData?.tier != 2 || record.lockData.owner != key || record.lockData.locked)
                    throw new InvalidOperationException("Потерян замок хоста после смены роли");
                CheckStationSceneRecovery(data);
                CheckStationProfileRecovery(data, Array.IndexOf(data.stations, record));
                return data;
            }
            finally
            {
                live.tier = 2;
                retainedHostStations = previousStations;
                retainedHostScene = previousScene;
            }
        }

        private void CheckRemoteUpgrade(GameObject root, bool claim = false)
        {
            string endpoint = claim ? "claim-lock-client:upgrade" : "box-lock-client:upgrade";
            string key = claim ? claimAccess[root].owner : "lan-box-v1:upgrade";
            const ResourceKind metal = ResourceKind.Metal;
            Array.Clear(counts, 0, Capacity);
            kinds[0] = kinds[1] = metal;
            counts[0] = 100;
            counts[1] = 20;
            RestoreLock(root, new LockData { owner = key, locked = false });
            bool Reserve(int cost, bool save = true) => ReserveBoxLock(endpoint, root, () => save, cost, claim);
            if (Reserve(75) || Reserve(45, false) || counts[0] != 100 || counts[1] != 20 ||
                !Reserve(45) || Reserve(45) || Count(metal) != 75)
                throw new InvalidOperationException("Ошибка резерва улучшения");
            var pending = PickupToSend(endpoint);
            PickupTransaction Send(string identity, bool save = true) =>
                ResolveBoxLock(pending.Owner, pending.Sequence, pending.Id, metal, pending.Capacity,
                    Vector3.zero, identity, () => save, claim);
            bool Accept(int amount, bool save = true) =>
                ApplyPickup(pending, pending.Sequence, pending.Id, metal, amount, 0, () => save, true);
            if (claim)
            {
                GetLock(root).owner = "guest";
                if (Send("guest")?.Count != 45 || Send(key)?.Count != 45 || GetLock(root).tier != 1 ||
                    !Accept(45) || Count(metal) != 120)
                    throw new InvalidOperationException("Улучшение при разных владельцах сердца и замка");
                GetLock(root).owner = key;
                if (!Reserve(45)) throw new InvalidOperationException("Нет нового резерва после отказа");
                pending = PickupToSend(endpoint);
            }
            if (Send(claim ? "guest" : "other")?.Count != 45 || Send(key, false) != null || GetLock(root).tier != 1 ||
                Send(key)?.Count != 0 || GetLock(root).tier != 2 || GetLock(root).locked)
                throw new InvalidOperationException("Ошибка перехода на второй уровень");
            var data = CheckLockRoleRecovery(root, claim, key);
            pickups = data.pickups;
            pending = PickupToSend(endpoint);
            if (Send(key)?.Count != 0 || GetLock(root).tier != 2 || !Accept(0) ||
                !Reserve(75) || Count(metal) != 0)
                throw new InvalidOperationException("Ошибка повтора улучшения после загрузки");
            pending = PickupToSend(endpoint);
            GetLock(root).tier = 1;
            if (Send(key)?.Count != 75 || GetLock(root).tier != 1)
                throw new InvalidOperationException("Пропущен уровень замка");
            GetLock(root).tier = 2;
            GetLock(root).locked = true;
            if (Send(key)?.Count != 75 || Accept(75, false) || Count(metal) != 0 ||
                !Accept(75) || Accept(75) || Count(metal) != 75 || !Reserve(75))
                throw new InvalidOperationException("Ошибка возврата резерва улучшения");
            pending = PickupToSend(endpoint);
            if (Send(key)?.Count != 0 || !Accept(0) || Count(metal) != 0 ||
                GetLock(root).tier != 3 || !GetLock(root).locked || GetLock(root).owner != key)
                throw new InvalidOperationException("Ошибка перехода на третий уровень");
            counts[0] = 100;
            if (Reserve(45) || Reserve(75) || Count(metal) != 100)
                throw new InvalidOperationException("Списан металл на максимальном уровне");
            counts[0] = 0;
            ForgetLock(root);
        }

        private void CheckClaimPlacement(HouseBuilder builder)
        {
            if (claimCores.Count != 0) throw new InvalidOperationException("Для проверки нужен дом без сердца");
            const string endpoint = "claim-place-client:test";
            const ResourceKind kind = ResourceKind.ClaimCore;
            var journal = pickups;
            pickups = new List<PickupTransaction>();
            Array.Clear(counts, 0, Capacity);
            kinds[0] = kind;
            counts[0] = 1;
            var point = Vector3.up * .4f;
            var peer = Vector3.back * 2;
            string id = PlacementId(point, 90);
            try
            {
                if (ReadPlacement(PlacementId(Vector3.zero, float.NaN), out _, out _) ||
                    ReserveDeposit(endpoint, id, 0, 1, () => false) || counts[0] != 1 ||
                    !ReserveDeposit(endpoint, id, 0, 1, () => true) || counts[0] != 0)
                    throw new InvalidOperationException("Ошибка резерва сердца");
                var request = FindPickup(endpoint);
                PickupTransaction Place(bool save) => ResolvePlacement(request.Owner, 1, id, peer, "owner", () => save);
                if (ResolvePlacement(42, 1, id, peer, "guest", () => true)?.Count != 1 ||
                    claimCores.Count != 0) throw new InvalidOperationException("Сердце без фундамента");
                pickups.RemoveAt(1);
                if (Place(false) != null || pickups.Count != 1 || claimCores.Count != 0)
                    throw new InvalidOperationException("Ошибка отката отказа без фундамента");
                builder.WithTestFoundations(2, () =>
                {
                    if (ResolvePlacement(42, 1, id, Vector3.back * 6, "guest", () => true)?.Count != 1)
                        throw new InvalidOperationException("Сердце установлено издалека");
                    pickups.RemoveAt(1);
                    if (Place(false) != null || claimCores.Count != 0 || pickups.Count != 1 ||
                        Place(true)?.Count != 0 || claimCores.Count != 1 || claimAccess[claimCores[0]].owner != "owner")
                        throw new InvalidOperationException("Ошибка сохранения сердца");
                    string json = JsonUtility.ToJson(pickups[1]);
                    pickups[1] = JsonUtility.FromJson<PickupTransaction>(json);
                    if (ResolvePlacement(request.Owner, 1, id, null, "owner", () => false) != pickups[1] ||
                        !ApplyPickup(request, 1, id, kind, 0, 0, () => true, true))
                        throw new InvalidOperationException("Ошибка повтора установки сердца");
                    string second = PlacementId(point + Vector3.right * 3, 0);
                    counts[0] = 1;
                    if (!ReserveDeposit(endpoint, second, 0, 1, () => true))
                        throw new InvalidOperationException("Ошибка второго резерва сердца");
                    request = FindPickup(endpoint);
                    bool Refund(bool save) => ApplyPickup(request, 2, second, kind, 1, 0, () => save, true);
                    if (ResolvePlacement(request.Owner, 2, second, peer, "owner", () => true)?.Count != 1 ||
                        claimCores.Count != 1 || Refund(false) || counts[0] != 0 || !Refund(true) ||
                        Refund(true) || Count(kind) != 1)
                        throw new InvalidOperationException("Ошибка возврата второго сердца");
                    CheckRemoteInstallation(claimCores[0], claim: true);
                    CheckRemoteLockState(claimCores[0], claim: true);
                    CheckRemoteUpgrade(claimCores[0], claim: true);
                });
            }
            finally
            {
                while (claimCores.Count > 0) RemoveClaim(claimCores[0]);
                pickups = journal;
            }
        }

        private void CheckClaimTransfer()
        {
            const string owner = "lan-box-v1:core", guest = "lan-box-v1:guest";
            var root = new GameObject("Проверка сердца дома");
            var journal = pickups;
            var slots = new StorageData(20);
            var access = new ClaimAccess { owner = owner, authorized = new[] { guest } };
            const ResourceKind wood = ResourceKind.Wood;
            int writes = 0;
            PickupTransaction Move(ulong sequence, string key, Vector3? position, bool put = false) =>
                ResolveBox(91, sequence, BoxId(root, 19, true), wood, 3, position,
                    () => ++writes > 1, put ? 0 : (int?)null, key, ContainerRoute.Claim);
            try
            {
                pickups = new List<PickupTransaction>();
                claimContainers.Add(root, slots);
                claimAccess.Add(root, access);
                var record = new StationRecord { kind = ResourceKind.ClaimCore, access = access, storage = slots };
                var delta = new StationDelta();
                delta.upserts.Add(record);
                var empty = Array.Empty<StationRecord>();
                string json = JsonUtility.ToJson(delta);
                var placed = new[] { record };
                if (MergeStationChanges(empty, json) != null || MergeStationChanges(placed, json) != null)
                    throw new InvalidOperationException("Разрешена установка сердца через дельту");
                slots.kinds[19] = wood;
                slots.counts[19] = 5;
                if (MergeStationChanges(empty, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Принято заполненное сердце");
                delta.upserts.Clear();
                delta.removals.Add(StationKey(record));
                if (MergeStationChanges(placed, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Разрешено удаление сердца");

                var near = Vector3.zero;
                if (Move(1, null, near) != null || writes != 0 ||
                    Move(1, owner, near) != null || slots.counts[19] != 5 || pickups.Count != 0 ||
                    Move(1, owner, near)?.Count != 3 || slots.counts[19] != 2)
                    throw new InvalidOperationException("Ошибка отката выдачи из сердца");
                var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData
                {
                    pickups = pickups, kinds = kinds, counts = counts, durability = durability
                }));
                ValidateInventory(restored);
                pickups = restored.pickups;
                if (Move(1, owner, null)?.Count != 3 || writes != 2 ||
                    Move(1, "other", near)?.Count != 0 || Move(2, owner, Vector3.right * 5)?.Count != 0 ||
                    slots.counts[19] != 2)
                    throw new InvalidOperationException("Ошибка повтора или доступа к сердцу");
                locks.Add(root, new LockData { owner = owner, locked = true });
                if (Move(1, guest, near)?.Count != 0 || Move(1, guest, near, true)?.Count != 3 ||
                    Move(3, owner, near)?.Count != 2 || slots.counts[19] != 0)
                    throw new InvalidOperationException("Ошибка проверки замка сердца");
                locks.Remove(root);
                slots.counts[19] = Limit(wood) - 1;
                slots.kinds[19] = wood;
                if (Move(2, guest, near, true)?.Count != 2 || Move(2, guest, null, true)?.Count != 2 ||
                    slots.counts[19] != Limit(wood) || Move(2, guest, near)?.Count != 3)
                    throw new InvalidOperationException("Ошибка переноса по разрешению сердца");
            }
            finally
            {
                pickups = journal;
                locks.Remove(root);
                claimAccess.Remove(root);
                claimContainers.Remove(root);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private void CheckFurnaceTransfer()
        {
            var root = new GameObject("Проверка переноса печи");
            var oven = new FurnaceState();
            var slots = oven.storage;
            var journal = pickups;
            const string identity = "lan-box-v1:oven";
            int writes = 0;
            PickupTransaction Move(ulong sequence, int slot, ResourceKind kind, Vector3? position,
                bool put = false, string key = identity) =>
                ResolveBox(99, sequence, FurnaceId(root, slot), kind, 3, position,
                    () => ++writes > 1, put ? 0 : (int?)null, key, ContainerRoute.Furnace);
            try
            {
                pickups = new List<PickupTransaction>();
                furnaceStates.Add(root, oven);
                var record = new StationRecord { kind = ResourceKind.Furnace, furnace = oven };
                var delta = new StationDelta();
                delta.upserts.Add(record);
                var empty = Array.Empty<StationRecord>();
                if (MergeStationChanges(empty, JsonUtility.ToJson(delta)) == null ||
                    MergeStationChanges(new[] { record }, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Ошибка размещения или замены печи");
                oven.running = true;
                if (MergeStationChanges(empty, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Принята печь с бесплатной партией");
                oven.running = false;
                FurnaceKinds.CopyTo(slots.kinds, 0);
                slots.counts[2] = 5;
                slots.counts[3] = 2;
                if (MergeStationChanges(empty, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Принята заполненная печь");
                delta.upserts.Clear();
                delta.removals.Add(StationKey(record));
                if (MergeStationChanges(new[] { record }, JsonUtility.ToJson(delta)) != null)
                    throw new InvalidOperationException("Разрешено удаление печи");

                const ResourceKind metal = ResourceKind.Metal;
                var near = Vector3.zero;
                if (Move(1, 2, metal, near, key: null) != null || writes != 0 ||
                    Move(1, 2, metal, near) != null || slots.counts[2] != 5 || pickups.Count != 0 ||
                    Move(1, 2, metal, near)?.Count != 3 || slots.counts[2] != 2)
                    throw new InvalidOperationException("Ошибка отката выдачи металла");
                var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData
                {
                    pickups = pickups, kinds = kinds, counts = counts, durability = durability
                }));
                ValidateInventory(restored);
                pickups = restored.pickups;
                if (Move(1, 2, metal, null)?.Count != 3 || writes != 2 || slots.counts[2] != 2 ||
                    Move(1, 2, metal, null, key: "other") != null ||
                    Move(2, 2, metal, Vector3.right * 5)?.Count != 0 ||
                    Move(3, 3, metal, near)?.Count != 0 || slots.counts[2] != 2 ||
                    Move(4, 3, ResourceKind.Charcoal, near)?.Count != 2 || slots.counts[3] != 0)
                    throw new InvalidOperationException("Ошибка повтора или проверки выхода печи");
                slots.counts[1] = Limit(ResourceKind.Wood) - 1;
                if (Move(1, 1, ResourceKind.Wood, near, true)?.Count != 2 ||
                    Move(1, 1, ResourceKind.Wood, null, true)?.Count != 2 ||
                    Move(2, 2, metal, near, true)?.Count != 3 || slots.counts[2] != 2 ||
                    Move(5, 1, ResourceKind.Wood, near)?.Count != 0 || slots.counts[1] != Limit(ResourceKind.Wood))
                    throw new InvalidOperationException("Ошибка резерва топлива или защиты входа печи");

                slots.counts[2] = 0;
                if (Move(3, 0, ResourceKind.Berries, near, true)?.Count != 3 ||
                    slots.kinds[0] != ResourceKind.Berries || slots.counts[0] != 3)
                    throw new InvalidOperationException("Печь отклонила сырые ягоды через хостовый маршрут");

                var client = new PickupTransaction(99, "furnace-client:" + identity + "/test");
                pickups.Add(client);
                string output = FurnaceId(root, 2);
                int before = Count(metal);
                bool Accept(bool save) => ApplyPickup(client, 1, output, metal, 3, 0, () => save, true);
                if (!client.Begin(1, output, metal, 3) || Accept(false) || Count(metal) != before ||
                    !Accept(true) || Accept(true) || Count(metal) != before + 3)
                    throw new InvalidOperationException("Ошибка подтверждения выдачи печи клиентом");
            }
            finally
            {
                pickups = journal;
                furnaceStates.Remove(root);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private void CheckBoxLocks(GameObject root)
        {
            int mode = SandboxNetwork.RequestedMode;
            var builder = gameObject.AddComponent<HouseBuilder>();
            try
            {
                SandboxNetwork.RequestedMode = 1;
                CheckClaimPlacement(builder);
                CheckClaimTransfer();
                CheckFurnaceTransfer();
                CheckRemoteInstallation(root);
                CheckRemoteLockState(root);
                CheckRemoteUpgrade(root);
                SandboxNetwork.RequestedMode = 0;
                Array.Clear(counts, 0, Capacity);
                for (int i = 0; i < 10; i++)
                {
                    kinds[i] = ResourceKind.Metal;
                    counts[i] = 15;
                }
                int writes = 0;
                bool Run(BoxLockAction action, bool save = true) =>
                    ChangeLocalLock(root, action, () => { writes++; return save; });
                if (Run(BoxLockAction.Install, false) || GetLock(root) != null ||
                    counts[9] != 15 || counts[8] != 15 || !Run(BoxLockAction.Install) ||
                    Count(ResourceKind.Metal) != 120 || !CanOpenLock(root) || !GetLock(root).locked)
                    throw new InvalidOperationException("Ошибка установки замка ящика");

                SandboxNetwork.RequestedMode = 2;
                if (CanOpenLock(root) || Run(BoxLockAction.Toggle) || Run(BoxLockAction.Upgrade) || writes != 2)
                    throw new InvalidOperationException("Клиент получил права владельца ящика");
                SandboxNetwork.RequestedMode = 0;
                if (Run(BoxLockAction.Toggle, false) || !GetLock(root).locked ||
                    !Run(BoxLockAction.Toggle) || GetLock(root).locked ||
                    Run(BoxLockAction.Upgrade, false) || GetLock(root).tier != 1 ||
                    Count(ResourceKind.Metal) != 120 || !Run(BoxLockAction.Upgrade) ||
                    Count(ResourceKind.Metal) != 75 || !Run(BoxLockAction.Upgrade) ||
                    Count(ResourceKind.Metal) != 0 || GetLock(root).tier != 3 || GetLock(root).locked)
                    throw new InvalidOperationException("Ошибка изменения замка ящика");

                RestoreLock(root, new LockData { owner = "other" });
                kinds[0] = ResourceKind.Lockpick;
                counts[0] = 1;
                if (Run(BoxLockAction.Toggle) || Run(BoxLockAction.BeginPicking, false) ||
                    counts[0] != 1 || !Run(BoxLockAction.BeginPicking) || counts[0] != 0 ||
                    Run(BoxLockAction.FinishPicking, false) || !GetLock(root).locked ||
                    !Run(BoxLockAction.FinishPicking) || GetLock(root).locked || writes != 11)
                    throw new InvalidOperationException("Ошибка сохранения попытки взлома ящика");
            }
            finally
            {
                SandboxNetwork.RequestedMode = mode;
                UnityEngine.Object.DestroyImmediate(builder);
            }
        }

        private void CheckBoxDeposit(StorageData storage, string id)
        {
            const string endpoint = "box-put-client:test";
            const ResourceKind wood = ResourceKind.Wood;
            int limit = Limit(wood);
            storage.counts[3] = limit - 1;
            moveFrom = 0;
            bool Reserve(bool save) => ReserveDeposit(endpoint, id, 0, 3, () => save);
            if (Reserve(false) || counts[0] != 3 || moveFrom != 0 || FindPickup(endpoint) != null ||
                !Reserve(true) || counts[0] != 0 || moveFrom != -1)
                throw new InvalidOperationException("Ошибка резерва ящика");

            void ReloadJournal()
            {
                var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData
                {
                    pickups = pickups, kinds = kinds, counts = counts, durability = durability
                }));
                ValidateInventory(data);
                pickups = data.pickups;
            }
            ReloadJournal();
            var pending = PickupToSend(endpoint);
            int writes = 0;
            PickupTransaction Put(Vector3? position) => ResolveBox(pending.Owner, pending.Sequence, id,
                pending.Kind, pending.Capacity, position, () => ++writes > 1, pending.ReservedWear);
            if (Put(Vector3.zero) != null || storage.counts[3] != limit - 1 ||
                Put(Vector3.zero)?.Count != 2 || storage.counts[3] != limit)
                throw new InvalidOperationException("Ошибка частичного внесения");
            // A retry after the host persisted its result must return the journaled
            // refund without applying the deposit to the station a second time.
            int writesAfterCommit = writes;
            if (Put(Vector3.zero)?.Count != 2 || writes != writesAfterCommit || storage.counts[3] != limit)
                throw new InvalidOperationException("Повтор внесения повторно изменил хранилище");
            ReloadJournal();
            pending = PickupToSend(endpoint);
            if (Put(null)?.Count != 2 || writes != 2 || storage.counts[3] != limit)
                throw new InvalidOperationException("Повторное внесение после загрузки");
            bool Refund(bool save) => ApplyPickup(pending, 1, id, wood, 2, 0, () => save, true);
            if (Refund(false) || counts[0] != 0 || !Refund(true) || Refund(true) || counts[0] != 2)
                throw new InvalidOperationException("Ошибка возврата остатка");

            kinds[0] = ResourceKind.StoneAxe;
            counts[0] = 1;
            durability[0] = 5;
            if (!Reserve(true)) throw new InvalidOperationException("Нет резерва инструмента");
            ReloadJournal();
            pending = PickupToSend(endpoint);
            var denied = Put(Vector3.zero);
            if (denied?.Count != 1 || denied.Durability != 5 || storage.counts[3] != limit ||
                !ApplyPickup(pending, 2, id, pending.Kind, 1, 5, () => true, true) || durability[0] != 5)
                throw new InvalidOperationException("Ошибка возврата инструмента");
            storage.counts[3] = 0;
            if (!Reserve(true)) throw new InvalidOperationException("Нет повторного резерва");
            pending = PickupToSend(endpoint);
            if (Put(Vector3.zero)?.Count != 0 || storage.counts[3] != 1 ||
                storage.kinds[3] != pending.Kind || storage.durability[3] != 5 ||
                !ApplyPickup(pending, 3, id, pending.Kind, 0, 0, () => true, true) || counts[0] != 0)
                throw new InvalidOperationException("Ошибка внесения инструмента");
            ReloadJournal();
        }

        private void CheckLocalLocks(bool allowed)
        {
            var root = new GameObject("Проверка допуска замков");
            var builder = GetComponent<HouseBuilder>();
            var temporary = builder ? null : gameObject.AddComponent<HouseBuilder>();
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            try
            {
                foreach (string target in new[] { "box", "claim", "door" })
                {
                    if (target == "claim")
                    {
                        claimContainers.Add(root, new StorageData(20));
                        claimAccess.Add(root, new ClaimAccess { owner = databasePlayer });
                    }
                    else if (target == "door") root.AddComponent<WoodDoor>();
                    else storages.Add(root, new StorageData());
                    Array.Clear(counts, 0, Capacity);
                    for (int i = 0; i < 5; i++)
                    {
                        kinds[i] = ResourceKind.Metal;
                        counts[i] = 15;
                    }
                    int writes = 0;
                    bool Run(BoxLockAction action, bool save = true) =>
                        ChangeLocalLock(root, action, () => { writes++; return save; });
                    if (Run(BoxLockAction.Install, false) || GetLock(root) != null || Count(ResourceKind.Metal) != 75)
                        throw new InvalidOperationException("Не отменена установка замка");
                    if (Run(BoxLockAction.Install) != allowed || (GetLock(root) != null) != allowed ||
                        Count(ResourceKind.Metal) != (allowed ? 45 : 75))
                        throw new InvalidOperationException("Ошибка допуска установки замка");
                    if (!allowed) RestoreLock(root, new LockData { owner = databasePlayer });
                    var original = GetLock(root);
                    if (Run(BoxLockAction.Toggle, false) || GetLock(root) != original || !original.locked ||
                        Run(BoxLockAction.Toggle) != allowed || GetLock(root).locked == allowed ||
                        Run(BoxLockAction.Upgrade, false) || GetLock(root).tier != 1 ||
                        Count(ResourceKind.Metal) != (allowed ? 45 : 75) ||
                        Run(BoxLockAction.Upgrade) != allowed || GetLock(root).tier != (allowed ? 2 : 1) ||
                        Count(ResourceKind.Metal) != (allowed ? 0 : 75) || writes != (allowed ? 6 : 0))
                        throw new InvalidOperationException("Ошибка допуска изменения замка");
                    RestoreLock(root, new LockData { owner = "other" });
                    kinds[0] = ResourceKind.Lockpick;
                    counts[0] = 1;
                    writes = 0;
                    if (Run(BoxLockAction.Toggle) || Run(BoxLockAction.BeginPicking, false) ||
                        counts[0] != 1 || Run(BoxLockAction.BeginPicking) != allowed ||
                        counts[0] != (allowed ? 0 : 1) || Run(BoxLockAction.FinishPicking, false) ||
                        !GetLock(root).locked || Run(BoxLockAction.FinishPicking) != allowed ||
                        GetLock(root).locked == allowed || writes != (allowed ? 4 : 0))
                        throw new InvalidOperationException("Ошибка допуска взлома замка");
                    ForgetLock(root);
                    storages.Remove(root);
                    claimContainers.Remove(root);
                    claimAccess.Remove(root);
                }
            }
            finally
            {
                oldKinds.CopyTo(kinds, 0);
                oldCounts.CopyTo(counts, 0);
                ForgetLock(root);
                storages.Remove(root);
                claimContainers.Remove(root);
                claimAccess.Remove(root);
                if (temporary) UnityEngine.Object.DestroyImmediate(temporary);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private void CheckManualStorage(bool allowed)
        {
            var oven = new FurnaceState();
            var slots = oven.storage;
            FurnaceKinds.CopyTo(slots.kinds, 0);
            var previous = (moveFrom, inventoryMessage);
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            try
            {
                Array.Clear(counts, 0, Capacity);
                int writes = 0;
                bool Persist() { writes++; return true; }
                ToggleFurnace(oven, Persist);
                for (int i = 0; i < 2; i++)
                {
                    moveFrom = i;
                    kinds[i] = FurnaceKinds[i];
                    counts[i] = 2;
                    durability[i] = 0;
                    TransferStorage(slots, i, true, Persist);
                    if (moveFrom != (allowed ? -1 : i) || counts[i] != (allowed ? 0 : 2) ||
                        slots.counts[i] != (allowed ? 2 : 0))
                        throw new InvalidOperationException("Ошибка допуска загрузки печи");
                }
                moveFrom = -1;
                for (int i = 2; i < 4; i++)
                {
                    slots.counts[i] = 3;
                    TransferStorage(slots, i, true, Persist);
                    int received = 0;
                    for (int j = 0; j < Capacity; j++)
                        if (kinds[j] == FurnaceKinds[i]) received += counts[j];
                    if (slots.counts[i] != (allowed ? 0 : 3) || received != (allowed ? 3 : 0))
                        throw new InvalidOperationException("Ошибка допуска выдачи из печи");
                }
                if (!allowed)
                {
                    foreach (var container in new[] { new StorageData(), new StorageData(20) })
                    {
                        moveFrom = 1;
                        TransferStorage(container, 0, false, Persist);
                        if (container.counts[0] != 0 || counts[1] != 2 || moveFrom != 1)
                            throw new InvalidOperationException("Внесение в хранилище без допуска");
                    }
                }
                if (oven.enabled == allowed || writes != (allowed ? 5 : 0))
                    throw new InvalidOperationException("Ошибка допуска ручного управления печью");
            }
            finally
            {
                (moveFrom, inventoryMessage) = previous;
                oldKinds.CopyTo(kinds, 0);
                oldCounts.CopyTo(counts, 0);
                oldWear.CopyTo(durability, 0);
            }
        }

        internal void CheckStorageSave()
        {
            var originalKinds = (ResourceKind[])kinds.Clone();
            var originalCounts = (int[])counts.Clone();
            var originalWear = (int[])durability.Clone();
            int selection = moveFrom;
            string message = inventoryMessage;
            int mode = SandboxNetwork.RequestedMode;
            bool ready = saveReady;
            try
            {
                SandboxNetwork.RequestedMode = 0;
                saveReady = true;
                var namedBox = new GameObject("Проверка — ресурсы и инструменты");
                try
                {
                    storages.Add(namedBox, new StorageData());
                    var record = Array.Find(CaptureStations(), item => item.kind == ResourceKind.WoodenStorage);
                    var roundTrip = JsonUtility.FromJson<StationWorld>(JsonUtility.ToJson(new StationWorld { stations = new[] { record } }));
                    if (roundTrip == null || roundTrip.stations.Length != 1 ||
                        NormalizeContainerName(roundTrip.stations[0].containerName, DefaultContainerName(ResourceKind.WoodenStorage)) != namedBox.name ||
                        NormalizeContainerName("  " + new string('я', 30) + "  ", "").Length > 24 ||
                        NormalizeContainerName("\n\r", "") != "")
                        throw new InvalidOperationException("Ошибка сохранения и проверки имени контейнера");
                    var boxData = storages[namedBox];
                    Array.Clear(counts, 0, Capacity);
                    kinds[0] = ResourceKind.Wood; counts[0] = 30;
                    kinds[1] = ResourceKind.Stone; counts[1] = 15;
                    if (UpgradeStorage(boxData, () => false) || boxData.counts.Length != 12 || counts[0] != 30 || counts[1] != 15)
                        throw new InvalidOperationException("Отказ улучшения ящика не откатил массивы и материалы");
                    if (!UpgradeStorage(boxData, () => true) || boxData.counts.Length != 30 || boxData.counts[0] != 0 || Count(ResourceKind.Wood) != 0 || Count(ResourceKind.Stone) != 0)
                        throw new InvalidOperationException("Не удалось атомарно улучшить ящик до 30 слотов");
                    kinds[0] = ResourceKind.Wood; counts[0] = 60;
                    kinds[1] = ResourceKind.Stone; counts[1] = 30;
                    if (!UpgradeStorage(boxData, () => true) || boxData.counts.Length != 48)
                        throw new InvalidOperationException("Не удалось улучшить ящик до 48 слотов");
                    var expandedRecord = Array.Find(CaptureStations(), item => item.kind == ResourceKind.WoodenStorage);
                    var expandedRoundTrip = JsonUtility.FromJson<StationWorld>(JsonUtility.ToJson(new StationWorld { stations = new[] { expandedRecord } }));
                    if (expandedRoundTrip?.stations == null || expandedRoundTrip.stations.Length != 1 || expandedRoundTrip.stations[0].storage.counts.Length != 48)
                        throw new InvalidOperationException("Не сохранена вместимость ящика в снимке станций");
                }
                finally { storages.Remove(namedBox); UnityEngine.Object.DestroyImmediate(namedBox); }
                Array.Clear(counts, 0, Capacity);
                int limit = Limit(ResourceKind.Wood);
                kinds[0] = ResourceKind.Wood;
                counts[0] = limit - 1;
                moveFrom = -1;
                kinds[2] = ResourceKind.Stone; counts[2] = 4;
                int[] beforeCounts = (int[])counts.Clone();
                if (MoveInventorySlots(2, 3, () => false) || counts[2] != beforeCounts[2] || counts[3] != beforeCounts[3] ||
                    kinds[2] != ResourceKind.Stone || !MoveInventorySlots(2, 3, () => true) ||
                    counts[2] != 0 || counts[3] != 4 || kinds[3] != ResourceKind.Stone)
                    throw new InvalidOperationException("Ошибка отката и повтора перемещения между слотами");
                if (SplitInventoryStack(3, 4, () => false) || counts[3] != 4 || counts[4] != 0 ||
                    !SplitInventoryStack(3, 4, () => true) || counts[3] != 2 || counts[4] != 2 ||
                    kinds[3] != ResourceKind.Stone || kinds[4] != ResourceKind.Stone)
                    throw new InvalidOperationException("Ошибка отката и повтора разделения стопки");

                // Verify partial merge rollback/retry and that swapping tools carries wear.
                Array.Clear(counts, 0, Capacity);
                kinds[5] = ResourceKind.Wood; counts[5] = Limit(ResourceKind.Wood) - 2;
                kinds[6] = ResourceKind.Wood; counts[6] = 5;
                if (MoveInventorySlots(6, 5, () => false) || counts[5] != Limit(ResourceKind.Wood) - 2 ||
                    counts[6] != 5 || kinds[5] != ResourceKind.Wood || kinds[6] != ResourceKind.Wood ||
                    !MoveInventorySlots(6, 5, () => true) || counts[5] != Limit(ResourceKind.Wood) ||
                    counts[6] != 3 || kinds[6] != ResourceKind.Wood)
                    throw new InvalidOperationException("Ошибка отката или остатка при объединении стопок");

                Array.Clear(counts, 0, Capacity);
                kinds[7] = ResourceKind.StoneAxe; counts[7] = 1; durability[7] = 17;
                kinds[8] = ResourceKind.StonePickaxe; counts[8] = 1; durability[8] = 9;
                if (MoveInventorySlots(7, 8, () => false) || kinds[7] != ResourceKind.StoneAxe ||
                    durability[7] != 17 || kinds[8] != ResourceKind.StonePickaxe || durability[8] != 9 ||
                    !MoveInventorySlots(7, 8, () => true) || kinds[7] != ResourceKind.StonePickaxe ||
                    durability[7] != 9 || kinds[8] != ResourceKind.StoneAxe || durability[8] != 17)
                    throw new InvalidOperationException("Ошибка переноса прочности инструментов при обмене");

                var box = new StorageData();
                box.kinds[0] = ResourceKind.Wood;
                box.counts[0] = 3;
                int writes = 0;
                bool Persist() => ++writes % 2 == 0;
                TransferStorage(box, 0, false, Persist);
                if (writes != 1 || counts[0] != limit - 1 || counts[1] != 0 ||
                    kinds[1] != originalKinds[1] || box.counts[0] != 3)
                    throw new InvalidOperationException("Ошибка отката выдачи из ящика");
                TransferStorage(box, 0, false, Persist);
                if (writes != 2 || counts[0] != limit || counts[1] != 2 || box.counts[0] != 0)
                    throw new InvalidOperationException("Ошибка повтора выдачи из ящика");

                Array.Clear(counts, 0, Capacity);
                var quickBox = new StorageData();
                quickBox.kinds[0] = ResourceKind.Wood;
                quickBox.counts[0] = limit - 2;
                kinds[0] = ResourceKind.Wood;
                counts[0] = 7;
                moveFrom = 0;
                int beforeQuickWrites = writes;
                if (QuickTransferToStorage(quickBox, false, () => { writes++; return false; }) ||
                    counts[0] != 7 || quickBox.counts[0] != limit - 2 || quickBox.counts[1] != 0 ||
                    !QuickTransferToStorage(quickBox, false, () => { writes++; return true; }) ||
                    writes != beforeQuickWrites + 2 || quickBox.counts[0] != limit ||
                    quickBox.counts[1] != 5 || counts[0] != 0 || moveFrom != -1)
                    throw new InvalidOperationException("Ошибка быстрого переноса, отката или частичного объединения");

                Array.Clear(counts, 0, Capacity);
                var quickFurnace = new StorageData(4);
                kinds[0] = ResourceKind.Stone;
                counts[0] = 3;
                moveFrom = 0;
                int beforeInvalidFurnace = writes;
                if (QuickTransferToStorage(quickFurnace, true, () => { writes++; return true; }) ||
                    writes != beforeInvalidFurnace || counts[0] != 3 || quickFurnace.counts[0] != 0)
                    throw new InvalidOperationException("Быстрый перенос допустил неподдерживаемый предмет в печь");
                kinds[0] = ResourceKind.Wood;
                quickFurnace.counts[1] = Limit(ResourceKind.Wood) - 1;
                moveFrom = 0;
                if (!QuickTransferToStorage(quickFurnace, true, () => { writes++; return true; }) ||
                    quickFurnace.counts[0] != 0 || quickFurnace.counts[1] != Limit(ResourceKind.Wood) ||
                    counts[0] != 2)
                    throw new InvalidOperationException("Быстрый перенос нарушил закреплённые слоты печи или остаток");

                Array.Clear(counts, 0, Capacity);
                kinds[1] = ResourceKind.Wood;
                counts[1] = 2;
                writes = 2;
                var oven = new FurnaceState();
                moveFrom = 1;
                TransferStorage(oven.storage, 2, true, Persist);
                TransferStorage(oven.storage, 0, true, Persist);
                if (writes != 2) throw new InvalidOperationException("Неверный слот печи");
                TransferStorage(oven.storage, 1, true, Persist);
                if (writes != 3 || moveFrom != 1 || counts[1] != 2 || oven.storage.counts[1] != 0)
                    throw new InvalidOperationException("Ошибка отката загрузки печи");
                TransferStorage(oven.storage, 1, true, Persist);
                if (writes != 4 || moveFrom != -1 || counts[1] != 0 || oven.storage.counts[1] != 2)
                    throw new InvalidOperationException("Ошибка повтора загрузки печи");
                ToggleFurnace(oven, Persist);
                if (!oven.enabled) throw new InvalidOperationException("Ошибка отката режима печи");
                ToggleFurnace(oven, Persist);
                if (oven.enabled || writes != 6) throw new InvalidOperationException("Ошибка повтора режима печи");

                var claim = new StorageData(20);
                claim.kinds[19] = ResourceKind.Wood;
                claim.counts[19] = 3;
                for (int i = 0; i < Capacity; i++)
                {
                    kinds[i] = ResourceKind.Wood;
                    counts[i] = limit;
                }
                TransferStorage(claim, 19, false, Persist);
                if (writes != 6 || claim.counts[19] != 3)
                    throw new InvalidOperationException("Выдача в полный инвентарь");
                counts[Capacity - 1]--;
                TransferStorage(claim, 19, false, Persist);
                if (writes != 7 || counts[Capacity - 1] != limit - 1 || claim.counts[19] != 3)
                    throw new InvalidOperationException("Ошибка отката частичной выдачи");
                TransferStorage(claim, 19, false, Persist);
                if (writes != 8 || counts[Capacity - 1] != limit || claim.counts[19] != 2)
                    throw new InvalidOperationException("Ошибка остатка в сердце дома");
            }
            finally
            {
                SandboxNetwork.RequestedMode = mode;
                saveReady = ready;
                originalKinds.CopyTo(kinds, 0);
                originalCounts.CopyTo(counts, 0);
                originalWear.CopyTo(durability, 0);
                moveFrom = selection;
                inventoryMessage = message;
            }
        }
#endif
        private Rect FurnaceToggleRect => InventoryPanel.FurnaceToggle;
        private FurnaceProgressMotion furnaceProgressMotion;

        private ArtState StorageCommandState(Rect rect, bool enabled = true, bool active = false)
        {
            bool pressed = inventoryPointer != -1 && !pointerDragged &&
                rect.Contains(pointerStart) && rect.Contains(pointerPosition);
            return IslandArt.State(enabled, active, pressed);
        }

        private void DrawStorage()
        {
            var layout = InventoryPanel;
            if (!StorageAccessible || !TryContainer(activeStorage, out var storage))
            {
                if (Event.current.type == EventType.Repaint)
                    StationArtwork.Heading(layout.Row(layout.Side, .7f, 2f), "Контейнер недоступен", "locked", CraftArtwork.Missing);
                return;
            }
            bool editableName = SandboxNetwork.RequestedMode != 2;
            if (nameDraftStorage != activeStorage)
            {
                nameDraftStorage = activeStorage;
                containerNameDraft = NormalizeContainerName(activeStorage.name, DefaultContainerName(claimContainers.ContainsKey(activeStorage) ? ResourceKind.ClaimCore : furnaceStates.ContainsKey(activeStorage) ? ResourceKind.Furnace : ResourceKind.WoodenStorage));
            }
            bool furnace = furnaceStates.TryGetValue(activeStorage, out var state);
            bool claim = claimContainers.ContainsKey(activeStorage);
            string glyph = furnace ? "furnace" : claim ? "claim" : "box";
            if (editableName) DrawContainerNameField();
            if (Event.current.type != EventType.Repaint) return;

            int occupied = 0;
            foreach (int count in storage.counts) if (count > 0) occupied++;
            Rect title = layout.Row(layout.Side, 0, .58f);
            StationArtwork.Heading(StationArtwork.Region(title, 0, 0, .73f, 1), activeStorage.name, glyph, IslandTheme.Accent);
            StationArtwork.Capacity(StationArtwork.Region(title, .75f, 0, .25f, 1), occupied, storage.counts.Length);
            if (editableName)
                StationArtwork.Command(ContainerNameSaveRect, "Сохранить", "save", StorageCommandState(ContainerNameSaveRect));
            else StationArtwork.Heading(layout.Row(layout.Side, .68f, .66f), "Имя меняет хост", "locked", IslandTheme.MutedText);

            int pages = Mathf.Max(1, (storage.counts.Length + 11) / 12);
            for (int i = activeStoragePage * 12; i < Mathf.Min(storage.counts.Length, activeStoragePage * 12 + 12); i++)
            {
                Rect rect = StorageSlotRect(i);
                bool pressed = inventoryPointer != -1 && pointerStorageSlot == i && !pointerDragged;
                bool source = pointerDragged && pointerStorageSlot == i && pointerCount > 0;
                bool hovered = pointerDragged && pointerSlot >= 0 && pointerCount > 0 && rect.Contains(pointerPosition);
                bool fits = hovered && StorageDestinationCompatible(storage, i, furnace);
                var tile = rect;
                if (furnace)
                {
                    ArtState bayState = IslandArt.State(!hovered || fits, source || fits || state.running && i < 2, pressed);
                    tile = StationArtwork.FurnaceBay(rect, i, bayState);
                    if (storage.counts[i] == 0)
                    {
                        IslandArt.DrawStill(tile, ArtSurface.InventorySlot);
                        float size = Mathf.Min(tile.width, tile.height) * .46f;
                        IslandArt.DrawStationIcon(new Rect(tile.center.x - size / 2f, tile.y + tile.height * .05f, size, size),
                            StationArtwork.RoleGlyphs[i], IslandTheme.MutedText);
                        GameplayHud.WrappedLabel(StationArtwork.Region(tile, .04f, .59f, .92f, .35f),
                            StationArtwork.RoleHints[i], layout.Cell * .21f);
                        if (hovered) InventoryArtwork.Destination(tile, fits);
                        continue;
                    }
                }
                DrawItemTile(tile, storage.kinds[i], storage.counts[i], storage.durability[i], storage.counts[i] > 0,
                    moving: source || fits, pressed: pressed && !furnace, source: source);
                if (hovered) InventoryArtwork.Destination(tile, fits);
            }
            if (furnace)
            {
                StationArtwork.Heading(layout.Row(layout.Side, 4.28f, .29f),
                    "10 сырья + 5 дерева → 5 продукта + 2 угля", "product", IslandTheme.MutedText);
                StationArtwork.Command(FurnaceToggleRect, SandboxNetwork.RequestedMode == 2 ? "Режим меняет хост" :
                    state.enabled ? "Остановить печь" : "Запустить печь", "power",
                    StorageCommandState(FurnaceToggleRect, LocalInventoryEditable, state.enabled));
                DrawFurnaceProgress(layout, state);
            }
            else
            {
                StationArtwork.Dial(StoragePageBackRect, "back", StorageCommandState(StoragePageBackRect, activeStoragePage > 0));
                StationArtwork.Dial(StoragePageNextRect, "next", StorageCommandState(StoragePageNextRect, activeStoragePage + 1 < pages));
                GameplayHud.Label(layout.Page(1), $"{activeStoragePage + 1}/{pages}", layout.Cell * .29f, IslandTheme.TextColor, emphasis: true);
                if (storages.ContainsKey(activeStorage))
                {
                    string upgrade = SandboxNetwork.RequestedMode == 2 ? "Улучшает хост" : storage.counts.Length == 12 ? "До 30: 30 дерева, 15 камня" : storage.counts.Length == 30 ? "До 48: 60 дерева, 30 камня" : "Максимальная вместимость";
                    StationArtwork.Command(StorageUpgradeRect, upgrade, "upgrade",
                        StorageCommandState(StorageUpgradeRect, LocalInventoryEditable && storage.counts.Length < 48));
                }
                else if (claim && claimHealth.TryGetValue(activeStorage, out int health))
                {
                    string reserve = "";
                    if (TryClaimReadout(activeStorage, storage, out float days))
                        reserve = float.IsPositiveInfinity(days) ? " • Содержание обеспечено" : $" • Запас: {days * 24f:F1} ч";
                    StationArtwork.Status(layout.Upgrade, $"Прочность: {health}/250" + reserve,
                        health / 250f, health <= 63, false, Time.unscaledTime);
                }
            }
            bool dragging = pointerDragged && pointerSlot >= 0;
            StationArtwork.Command(QuickStorageTransferRect, "Перенести в контейнер", "transfer",
                StorageCommandState(QuickStorageTransferRect, HasSelection || dragging,
                    dragging && QuickStorageTransferRect.Contains(pointerPosition)));
        }

        private void DrawFurnaceProgress(InventoryLayout layout, FurnaceState state)
        {
            var slots = state.storage;
            bool cooking = slots.kinds[0] == ResourceKind.Berries;
            ResourceKind product = cooking ? ResourceKind.CookedBerries : ResourceKind.Metal;
            bool productFits = (slots.counts[2] == 0 || slots.kinds[2] == product) &&
                Limit(product) - slots.counts[2] >= 5 && Limit(ResourceKind.Charcoal) - slots.counts[3] >= 2;
            string status;
            if (state.running && state.remaining > 0f)
                status = (state.enabled ? "Обработка" : "Завершение партии") + $": {Mathf.CeilToInt(state.remaining)} с";
            else if (state.running)
                status = productFits ? "Завершение обработки" : "Освободите выходные ячейки";
            else if (!state.enabled) status = "Печь выключена";
            else if (slots.counts[0] < 10) status = "Нужно 10 единиц сырья";
            else if (slots.counts[1] < 5) status = "Нужно 5 единиц дерева";
            else status = productFits ? "Ожидание запуска" : "Освободите выходные ячейки";
            float now = Time.unscaledTime;
            float fraction = furnaceProgressMotion.Sample(state, 1f - state.remaining / 30f, state.running, now);
            bool warning = !productFits || !state.running && state.enabled && (slots.counts[0] < 10 || slots.counts[1] < 5);
            StationArtwork.Status(layout.Row(layout.Side, 6.16f, .72f), status, fraction, warning,
                state.running && state.remaining > 0f && productFits, now);
        }

        private static GameObject CreateStorageVisual()
        {
            var root = new GameObject("Деревянный ящик");
            if (ItemVisuals.Attach(root.transform, ResourceKind.WoodenStorage,
                new Bounds(Vector3.up * .35f, new Vector3(1.1f, .7f, .7f)), false)) return root;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up * .35f;
            body.transform.localScale = new Vector3(1.1f,.7f,.7f);
            body.GetComponent<Collider>().enabled = false;
            body.GetComponent<Renderer>().material.color = new Color(.42f,.25f,.12f);
            return root;
        }
    }
}
