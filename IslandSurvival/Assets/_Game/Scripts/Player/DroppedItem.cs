using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed class DroppedItem : MonoBehaviour
    {
        public ResourceKind Kind { get; private set; }
        public int Count { get; private set; }
        public int Durability { get; private set; }
        public static DroppedItem Spawn(Vector3 position, ResourceKind kind, int count, int durability)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "Dropped " + ItemCatalog.Get(kind).Id;
            obj.transform.position = position;
            obj.transform.localScale = Vector3.one * .25f;
            obj.AddComponent<Rigidbody>();
            var item = obj.AddComponent<DroppedItem>();
            item.Kind = kind; item.Count = count; item.Durability = durability;
            return item;
        }
        public bool Take(PlayerInventory inventory)
        {
            if (Count <= 0 || !inventory) return false;
            int taken = inventory.Add(Kind, Count, Durability);
            Count -= taken;
            if (Count == 0) { gameObject.SetActive(false); Destroy(gameObject); }
            return taken > 0;
        }
    }
}
