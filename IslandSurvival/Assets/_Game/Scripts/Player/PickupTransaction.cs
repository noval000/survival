using UnityEngine;

namespace IslandSurvival.Player
{
    [System.Serializable]
    public sealed class PickupTransaction
    {
        [SerializeField] private ulong savedSequence;
        public ulong Sequence { get => savedSequence; private set => savedSequence = value; }
        [SerializeField] private string savedId;
        public string Id { get => savedId; private set => savedId = value; }
        [SerializeField] private ResourceKind savedKind;
        public ResourceKind Kind { get => savedKind; private set => savedKind = value; }
        [SerializeField] private int savedCapacity;
        public int Capacity { get => savedCapacity; private set => savedCapacity = value; }
        [SerializeField] private int savedCount;
        public int Count { get => savedCount; private set => savedCount = value; }
        [SerializeField] private int savedDurability;
        public int Durability { get => savedDurability; private set => savedDurability = value; }
        [SerializeField] private Vector3 savedPosition;
        public Vector3 Position { get => savedPosition; private set => savedPosition = value; }
        [SerializeField] private long savedExpiresAt;
        public long ExpiresAt { get => savedExpiresAt; private set => savedExpiresAt = value; }
        [SerializeField] private bool savedPending;
        public bool Pending { get => savedPending; private set => savedPending = value; }
        [SerializeField] private ulong owner;
        [SerializeField] private string endpoint;
        [SerializeField] private bool returned;
        [SerializeField] private int overflow;
        [SerializeField] private int reservedWear;
        public int ReservedWear => reservedWear;
        public ulong Owner => owner;
        public string Endpoint => endpoint;
        public int Overflow => overflow;
        public bool Settled => returned;
        public PickupTransaction() { }
        public PickupTransaction(ulong owner, string endpoint = null)
        {
            this.owner = owner;
            this.endpoint = endpoint;
        }

        public PickupTransaction Copy() => (PickupTransaction)MemberwiseClone();

        public bool Settle(ulong sequence, int amount)
        {
            if (Pending || returned || sequence == 0 || sequence != Sequence || amount < 0 || amount > Count)
                return false;
            overflow = amount;
            returned = true;
            return true;
        }

        public void RecordOverflow(int amount) => overflow = amount;

        private static bool ValidRequest(string id, ResourceKind kind, int capacity) =>
            capacity > 0 && capacity <= 1000 && System.Guid.TryParseExact(id, "N", out _) &&
            System.Enum.IsDefined(typeof(ResourceKind), kind);

        private bool HasValidFields() =>
            Owner != 0 &&
            Sequence != 0 && Sequence != ulong.MaxValue &&
            ValidRequest(Id, Kind, Capacity) && Id == Id.ToLowerInvariant() &&
            Count >= 0 && Count <= Capacity && Overflow >= 0 && Overflow <= Count;

        internal bool IsValidHostRecord() =>
            HasValidFields() && string.IsNullOrEmpty(Endpoint) && !Pending &&
            (Settled || Overflow == 0) &&
            (Count == 0 ? Durability == 0 : ExpiresAt > 0) &&
            !float.IsNaN(Position.sqrMagnitude) && !float.IsInfinity(Position.sqrMagnitude);

        internal bool IsValidClientRecord() =>
            HasValidFields() && !string.IsNullOrWhiteSpace(Endpoint) &&
            (!Pending || (!Settled && Count == 0 && Durability == 0));

        public bool Begin(ulong sequence, string id, ResourceKind kind, int capacity, int reserveWear = 0)
        {
            if (Pending || sequence == 0 || sequence <= Sequence || sequence == ulong.MaxValue ||
                !ValidRequest(id, kind, capacity))
                return false;

            Sequence = sequence;
            Id = id.ToLowerInvariant();
            Kind = kind;
            Capacity = capacity;
            reservedWear = reserveWear;
            Count = 0;
            Durability = 0;
            returned = false;
            overflow = 0;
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

        public bool TryReturn(ulong sequence, int amount) => amount > 0 && Settle(sequence, amount);
    }
}
