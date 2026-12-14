using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed class DroppedItem : MonoBehaviour
    {
        public string WorldId { get; private set; }
        public ResourceKind Kind { get; private set; }
        public int Count { get; private set; }
        public int Durability { get; private set; }
        public long ExpiresAt {get; private set;}
        public bool Expired=>System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()>=ExpiresAt;
        private void Update(){if(Expired){gameObject.SetActive(false);Destroy(gameObject);}}
        public static DroppedItem Spawn(Vector3 position, ResourceKind kind, int count, int durability,long expiresAt=0,string worldId=null)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "Dropped " + ItemCatalog.Get(kind).Id;
            obj.transform.position = position;
            obj.transform.localScale = Vector3.one * .25f;
            obj.AddComponent<Rigidbody>();
            var item = obj.AddComponent<DroppedItem>();
            item.WorldId=string.IsNullOrEmpty(worldId)?System.Guid.NewGuid().ToString("N"):worldId;
            item.ExpiresAt=expiresAt>0?expiresAt:System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()+1800;
            item.Kind = kind; item.Count = count; item.Durability = durability;
            return item;
        }
        public void ApplyWorldCount(int count)
        {
            Count=Mathf.Max(0,count);
            if (Count != 0) return;
            gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
        public bool Take(PlayerInventory inventory)
        {
            if (Expired || Count <= 0 || !inventory) return false;
            if(SandboxNetwork.RequestedMode==2)
            {
                var network=inventory.GetComponent<SandboxNetwork>();
                return network&&network.RequestPickup(this,inventory);
            }
            if (SandboxNetwork.RequestedMode == 1)
            {
                var host = inventory.GetComponent<DropPersistence>();
                return host && host.TakeLocal(this, inventory);
            }
            int taken = inventory.Add(Kind, Count, Durability);
            Count -= taken;
            if (Count == 0) { gameObject.SetActive(false); Destroy(gameObject); }
            return taken > 0;
        }
    }
}
