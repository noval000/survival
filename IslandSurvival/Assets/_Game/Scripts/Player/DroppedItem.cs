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

        public string WorldId { get; private set; }
        public ResourceKind Kind { get; private set; }
        public int Count { get; private set; }
        public int Durability { get; private set; }
        public long ExpiresAt { get; private set; }
        public bool Expired => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= ExpiresAt;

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
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
            var item = obj.GetComponent<DroppedItem>();
            item.WorldId = string.IsNullOrEmpty(worldId) ? System.Guid.NewGuid().ToString("N") : worldId;
            item.ExpiresAt = expiresAt > 0 ? expiresAt : System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1800;
            item.Kind = kind;
            item.Count = count;
            item.Durability = durability;
            obj.SetActive(true);
            return item;
        }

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
