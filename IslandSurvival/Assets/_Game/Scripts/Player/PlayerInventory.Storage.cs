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
                return storages.ContainsKey(hit.collider.gameObject) ? hit.collider.gameObject : null;
            }
            return null;
        }
        private Rect StorageOpenRect => new Rect(Screen.width * .68f, Screen.height * .35f, Cell * 2.6f, Cell * .6f);
        private Rect StorageSlotRect(int i) => new Rect(PanelRect.xMax + 8 + (i % 3) * Cell, PanelRect.y + (i / 3) * Cell, Cell - 3, Cell - 3);
        private void OpenStorage(GameObject root)
        {
            if (!root || !storages.ContainsKey(root)) return;
            if (!expanded) Toggle();
            activeStorage = root;
        }
        private bool StorageTouch(Vector2 point)
        {
            if (!activeStorage || !storages.TryGetValue(activeStorage, out var storage)) return false;
            for (int i = 0; i < 12; i++)
            {
                if (!StorageSlotRect(i).Contains(point)) continue;
                if (moveFrom >= 0 && counts[moveFrom] > 0)
                {
                    int from = moveFrom;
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
        private void DrawStorage()
        {
            if (!activeStorage || !storages.TryGetValue(activeStorage, out var storage)) return;
            GUI.Label(new Rect(PanelRect.xMax + 8, PanelRect.y - Cell * .5f, Cell * 3, Cell * .5f), "Ящик: 12 слотов");
            for (int i = 0; i < 12; i++)
                GUI.Box(StorageSlotRect(i), storage.counts[i] > 0 ?
                    ItemCatalog.Get(storage.kinds[i]).Name + "\n" + storage.counts[i] : "");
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
