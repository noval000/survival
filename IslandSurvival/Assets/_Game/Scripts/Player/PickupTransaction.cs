using UnityEngine;

namespace IslandSurvival.Player
{
    // One outstanding request per connection. Keep the last result for reliable retries.
    public sealed class PickupTransaction
    {
        public ulong Sequence { get; private set; }
        public string Id { get; private set; }
        public ResourceKind Kind { get; private set; }
        public int Capacity { get; private set; }
        public int Count { get; private set; }
        public int Durability { get; private set; }
        public Vector3 Position { get; private set; }
        public long ExpiresAt { get; private set; }
        public bool Pending { get; private set; }
        private bool returned;

        public bool Begin(ulong sequence, string id, ResourceKind kind, int capacity)
        {
            if (Pending || sequence == 0 || sequence <= Sequence || capacity <= 0 || capacity > 1000 ||
                !System.Guid.TryParseExact(id, "N", out _) || !System.Enum.IsDefined(typeof(ResourceKind), kind))
                return false;

            Sequence = sequence;
            Id = id.ToLowerInvariant();
            Kind = kind;
            Capacity = capacity;
            Count = 0;
            Durability = 0;
            returned = false;
            Pending = true;
            return true;
        }

        public bool Matches(ulong sequence, string id, ResourceKind kind, int capacity) =>
            sequence == Sequence && id == Id && kind == Kind && capacity == Capacity;

        public bool Complete(ulong sequence, string id, ResourceKind kind, int count, int durability)
        {
            if (!Pending || sequence != Sequence || id != Id || kind != Kind || count < 0 || count > Capacity)
                return false;
            Count = count;
            Durability = durability;
            Pending = false;
            return true;
        }

        public void Resolve(DroppedItem item)
        {
            if (!Pending) return;
            if (!item || !string.Equals(item.WorldId, Id, System.StringComparison.OrdinalIgnoreCase) || item.Kind != Kind || item.Expired || item.Count <= 0)
            {
                Complete(Sequence, Id, Kind, 0, 0);
                return;
            }
            Position = item.transform.position;
            ExpiresAt = item.ExpiresAt;
            Complete(Sequence, Id, Kind, Mathf.Min(Capacity, item.Count), item.Durability);
            item.ApplyWorldCount(item.Count - Count);
        }

        public bool TryReturn(ulong sequence, int amount)
        {
            if (Pending || returned || sequence != Sequence || amount <= 0 || amount > Count) return false;
            returned = true;
            return true;
        }
    }
}
