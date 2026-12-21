using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IslandSurvival.Player
{
    public sealed class DroppedItem : MonoBehaviour
    {
        private struct PooledObject
        {
            public GameObject Object;
            public int ReleasedFrame;
        }

        private const int PoolCapacity = 64;
        private static readonly Queue<PooledObject> Pool = new Queue<PooledObject>();
        private static bool sceneHandlerRegistered;

#if UNITY_EDITOR
        internal static int PoolCountForCheck => Pool.Count;
        internal static int PoolCapacityForCheck => PoolCapacity;
        internal static void CheckPoolLifecycle()
        {
            var originalEntries = Pool.ToArray();
            Pool.Clear();
            var created = new List<GameObject>();
            try
            {
                var first = Spawn(Vector3.zero, ResourceKind.Wood, 3, 0);
                first.ApplyWorldCount(0);
                if (Pool.Count != 1 || first.gameObject.activeSelf)
                    throw new System.InvalidOperationException("Подобранная стопка не вернулась в пул");

                var sameFrame = Spawn(Vector3.one, ResourceKind.Stone, 2, 0);
                if (sameFrame.gameObject == first.gameObject || Pool.Count != 1)
                    throw new System.InvalidOperationException("Объект повторно использован в кадре возврата");
                sameFrame.ApplyWorldCount(0);
                if (Pool.Count != 2)
                    throw new System.InvalidOperationException("В пуле потерян объект второй стопки");

                for (int i = 0; i < PoolCapacityForCheck + 1; i++)
                {
                    var item = Spawn(new Vector3(i, 0, 0), ResourceKind.Wood, 1, 0);
                    item.ApplyWorldCount(0);
                }
                if (Pool.Count != PoolCapacityForCheck)
                    throw new System.InvalidOperationException("Пул мировых стопок превысил установленную ёмкость");

                var overflow = Spawn(Vector3.zero, ResourceKind.Wood, 1, 0);
                var overflowObject = overflow.gameObject;
                overflow.ApplyWorldCount(0);
                if (Pool.Count != PoolCapacityForCheck || overflowObject != null)
                    throw new System.InvalidOperationException("Переполнение пула должно уничтожать лишнюю стопку");

                var reusable = Spawn(Vector3.zero, ResourceKind.Stone, 7, 4);
                if (!reusable || reusable.Kind != ResourceKind.Stone || reusable.Count != 7 ||
                    reusable.Durability != 4 || reusable.WorldId.Length != 32 || !reusable.gameObject.activeSelf)
                    throw new System.InvalidOperationException("Повторное использование не обновило состояние стопки");
                reusable.ApplyWorldCount(0);
            }
            finally
            {
                while (Pool.Count > 0)
                {
                    var entry = Pool.Dequeue();
                    if (entry.Object && !created.Contains(entry.Object)) created.Add(entry.Object);
                }
                foreach (var item in created) if (item) Object.DestroyImmediate(item);
                Pool.Clear();
                foreach (var entry in originalEntries) if (entry.Object) Pool.Enqueue(entry);
            }
        }
#endif

        public string WorldId { get; private set; }
        public ResourceKind Kind { get; private set; }
        public int Count { get; private set; }
        public int Durability { get; private set; }
        public long ExpiresAt { get; private set; }
        public bool Expired => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= ExpiresAt;
        private GameObject itemVisual;
        private ResourceKind visualKind;

        private void Update()
        {
            if (Expired) ReturnToPool();
        }

        public static DroppedItem Spawn(Vector3 position, ResourceKind kind, int count, int durability,
            long expiresAt = 0, string worldId = null)
        {
            EnsurePoolLifecycle();
            var obj = TakePooledObject();
            if (!obj)
            {
                obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.AddComponent<Rigidbody>();
                obj.AddComponent<DroppedItem>();
            }

            obj.name = "Dropped " + ItemCatalog.Get(kind).Id;
            obj.transform.SetPositionAndRotation(position, Quaternion.identity);
            obj.transform.localScale = Vector3.one * .25f;
            var body = obj.GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
            var item = obj.GetComponent<DroppedItem>();
            item.WorldId = string.IsNullOrEmpty(worldId) ? System.Guid.NewGuid().ToString("N") : worldId;
            item.ExpiresAt = expiresAt > 0 ? expiresAt : System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1800;
            item.Kind = kind;
            item.Count = count;
            item.Durability = durability;
            item.RefreshVisual(kind);
            obj.SetActive(true);
            return item;
        }

        private void RefreshVisual(ResourceKind kind)
        {
            if (itemVisual && visualKind == kind) return;
            ItemVisuals.Remove(itemVisual);
            visualKind = kind;
            itemVisual = ItemVisuals.Attach(transform, kind, new Bounds(Vector3.zero, Vector3.one), true);
            // The original cube still defines the physical body and pickup raycast.
            GetComponent<Renderer>().enabled = !itemVisual;
        }

#if UNITY_EDITOR
        internal void CheckVisualReuse()
        {
            var original = itemVisual;
            RefreshVisual(Kind);
            if (!original || itemVisual != original)
                throw new System.InvalidOperationException("Повторная выдача того же вида пересоздала модель");
            var replacement = Kind == ResourceKind.Wood ? ResourceKind.Stone : ResourceKind.Wood;
            RefreshVisual(replacement);
            if (!itemVisual || itemVisual == original || transform.childCount != 1 || visualKind != replacement)
                throw new System.InvalidOperationException("Пул сохранил старую модель предмета");
            RefreshVisual(Kind);
        }
#endif

        public void ApplyWorldCount(int count)
        {
            Count = Mathf.Max(0, count);
            if (Count == 0) ReturnToPool();
        }

        public bool Take(PlayerInventory inventory)
        {
            if (Expired || Count <= 0 || !inventory) return false;
            if (SandboxNetwork.RequestedMode == 2)
            {
                var network = inventory.GetComponent<SandboxNetwork>();
                return network && network.RequestPickup(this, inventory);
            }
            if (SandboxNetwork.RequestedMode == 1)
            {
                var host = inventory.GetComponent<DropPersistence>();
                return host && host.TakeLocal(this, inventory);
            }
            int taken = inventory.Add(Kind, Count, Durability);
            Count -= taken;
            if (Count == 0) ReturnToPool();
            return taken > 0;
        }

        private void ReturnToPool()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            if (!Application.isPlaying)
            {
                DestroyImmediate(gameObject);
                return;
            }

            if (Pool.Count >= PoolCapacity)
            {
                Destroy(gameObject);
                return;
            }
            Pool.Enqueue(new PooledObject { Object = gameObject, ReleasedFrame = Time.frameCount });
        }

        private static GameObject TakePooledObject()
        {
            int attempts = Pool.Count;
            while (attempts-- > 0)
            {
                var entry = Pool.Dequeue();
                if (!entry.Object) continue;
                if (entry.ReleasedFrame >= Time.frameCount)
                {
                    Pool.Enqueue(entry);
                    continue;
                }
                return entry.Object;
            }
            return null;
        }

        private static void EnsurePoolLifecycle()
        {
            if (sceneHandlerRegistered) return;
            SceneManager.activeSceneChanged += ClearForSceneChange;
            sceneHandlerRegistered = true;
        }

        private static void ClearForSceneChange(Scene previous, Scene next)
        {
            while (Pool.Count > 0)
            {
                var entry = Pool.Dequeue();
                if (entry.Object) Destroy(entry.Object);
            }
        }
    }
}
