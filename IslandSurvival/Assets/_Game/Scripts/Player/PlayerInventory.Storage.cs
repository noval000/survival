using System;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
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
        private Rect StorageOpenRect => new Rect(Screen.width * .68f, Screen.height * .35f, Cell * 2.6f, Cell * .6f);
        private bool TryContainer(GameObject root, out StorageData storage)
        {
            if (storages.TryGetValue(root,out storage) || claimContainers.TryGetValue(root,out storage)) return true;
            if (furnaceStates.TryGetValue(root,out var furnace)) { storage=furnace.storage; return true; }
            return false;
        }
        private Rect StorageSlotRect(int i)
        {
            bool claim = activeStorage && claimContainers.ContainsKey(activeStorage);
            int columns = claim ? 4 : 3;
            float size = Mathf.Min(Cell, (Screen.width - PanelRect.xMax - 12) / columns);
            return new Rect(PanelRect.xMax + 8 + (i % columns) * size, PanelRect.y + (i / columns) * size, size - 3, size - 3);
        }
        private void OpenStorage(GameObject root)
        {
            if (!root || !TryContainer(root, out _)) return;
            if (claimContainers.ContainsKey(root) && !CanAccessClaim(root)) { inventoryMessage = "Нет доступа к сердцу"; return; }
            if (!CanOpenLock(root)) { inventoryMessage = "Заперто"; return; }
            if (!expanded) Toggle();
            activeStorage = root;
        }
        private bool StorageTouch(Vector2 point)
        {
            if (!activeStorage || !TryContainer(activeStorage, out var storage)) return false;
            if (claimContainers.ContainsKey(activeStorage) && !CanAccessClaim(activeStorage)) return false;
            if (!CanOpenLock(activeStorage)) return false;
            bool furnace = furnaceStates.TryGetValue(activeStorage, out var state);
            if (furnace && FurnaceToggleRect.Contains(point))
            {
                ToggleFurnace(state, SaveNow);
                return true;
            }
            for (int i = 0; i < storage.counts.Length; i++)
            {
                if (!StorageSlotRect(i).Contains(point)) continue;
                TransferStorage(storage, i, furnace, SaveNow);
                return true;
            }
            return false;
        }

        private void ToggleFurnace(FurnaceState state, Func<bool> persist)
        {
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
            int from = moveFrom;
            bool deposit = from >= 0 && counts[from] > 0;
            int amount = storage.counts[slot];
            if (deposit)
            {
                var kind = kinds[from];
                if (furnace && (slot >= 2 || kind != FurnaceKinds[slot])) return;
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

#if UNITY_EDITOR
        internal void CheckStorageSave()
        {
            var originalKinds = (ResourceKind[])kinds.Clone();
            var originalCounts = (int[])counts.Clone();
            var originalWear = (int[])durability.Clone();
            int selection = moveFrom;
            string message = inventoryMessage;
            try
            {
                Array.Clear(counts, 0, Capacity);
                int limit = Limit(ResourceKind.Wood);
                kinds[0] = ResourceKind.Wood;
                counts[0] = limit - 1;
                moveFrom = -1;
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
                originalKinds.CopyTo(kinds, 0);
                originalCounts.CopyTo(counts, 0);
                originalWear.CopyTo(durability, 0);
                moveFrom = selection;
                inventoryMessage = message;
            }
        }
#endif
        private Rect FurnaceToggleRect => new Rect(PanelRect.xMax+8, PanelRect.y+Cell*2.2f, Cell*2.6f, Cell*.7f);
        private void DrawStorage()
        {
            if (!activeStorage || !TryContainer(activeStorage, out var storage)) return;
            GUI.Label(new Rect(PanelRect.xMax + 8, PanelRect.y - Cell * .5f, Cell * 3, Cell * .5f), furnaceStates.ContainsKey(activeStorage) ? "Печь" : claimContainers.ContainsKey(activeStorage) ? "Сердце: 20 слотов" : "Ящик: 12 слотов");
            if (furnaceStates.TryGetValue(activeStorage,out var state))
            {
                GUI.Box(FurnaceToggleRect, (state.enabled ? "Остановить загрузку" : "Запустить") + (state.running ? $" | {state.remaining:F0} сек." : ""));
                for (int i=0;i<4;i++) DrawItemTile(StorageSlotRect(i),FurnaceKinds[i],storage.counts[i],0,true);
                return;
            }
            for (int i = 0; i < storage.counts.Length; i++)
                DrawItemTile(StorageSlotRect(i),storage.kinds[i],storage.counts[i],storage.durability[i],storage.counts[i]>0);
        }
        private static GameObject CreateStorageVisual()
        {
            var root = new GameObject("Деревянный ящик");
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
