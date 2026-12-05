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
            if (furnace && FurnaceToggleRect.Contains(point)) { state.enabled = !state.enabled; SaveNow(); return true; }
            for (int i = 0; i < storage.counts.Length; i++)
            {
                if (!StorageSlotRect(i).Contains(point)) continue;
                if (moveFrom >= 0 && counts[moveFrom] > 0)
                {
                    int from = moveFrom;
                    if (furnace && (i >= 2 || kinds[from] != FurnaceKinds[i])) return true;
                    if (storage.counts[i] == 0 || (storage.kinds[i] == kinds[from] && !IsTool(kinds[from])))
                    {
                        int n = Mathf.Min(counts[from], Limit(kinds[from]) - storage.counts[i]);
                        storage.kinds[i] = kinds[from];
                        storage.durability[i] = durability[from];
                        storage.counts[i] += n;
                        counts[from] -= n;
                        moveFrom = -1;
                    }
                }
                else if (storage.counts[i] > 0)
                    storage.counts[i] -= Add(storage.kinds[i], storage.counts[i], storage.durability[i]);
                SaveNow();
                return true;
            }
            return false;
        }
        private Rect FurnaceToggleRect => new Rect(PanelRect.xMax+8, PanelRect.y+Cell*2.2f, Cell*2.6f, Cell*.7f);
        private void DrawStorage()
        {
            if (!activeStorage || !TryContainer(activeStorage, out var storage)) return;
            GUI.Label(new Rect(PanelRect.xMax + 8, PanelRect.y - Cell * .5f, Cell * 3, Cell * .5f), furnaceStates.ContainsKey(activeStorage) ? "Печь" : claimContainers.ContainsKey(activeStorage) ? "Сердце: 20 слотов" : "Ящик: 12 слотов");
            if (furnaceStates.TryGetValue(activeStorage,out var state))
            {
                GUI.Box(FurnaceToggleRect, (state.enabled ? "Остановить загрузку" : "Запустить") + (state.running ? $" | {state.remaining:F0} сек." : ""));
                for (int i=0;i<4;i++) GUI.Box(StorageSlotRect(i), ItemCatalog.Get(FurnaceKinds[i]).Name + "\n" + storage.counts[i]);
                return;
            }
            for (int i = 0; i < storage.counts.Length; i++)
                GUI.Box(StorageSlotRect(i), storage.counts[i] > 0 ?
                    ItemCatalog.Get(storage.kinds[i]).Name + "\n" + (IsTool(storage.kinds[i]) ? storage.durability[i] + "/" + ItemCatalog.Get(storage.kinds[i]).Durability : storage.counts[i].ToString()) : "");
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
