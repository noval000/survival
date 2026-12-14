using UnityEngine;

namespace IslandSurvival.Player
{
    public enum ResourceKind { Wood, Stone, StoneAxe, StonePickaxe, ResearchTable, WeaponForge, BuildingHammer, WoodenSpear, WoodenStorage, ClaimCore, Lockpick, IronOre, Metal, Charcoal, Furnace }

    public sealed class ResourceNode : MonoBehaviour
    {
        [SerializeField] private ResourceKind kind;
        [SerializeField] private int remaining = 100;
        public ResourceKind Kind => kind;
        public int Remaining => remaining;
        public void Configure(ResourceKind type, int amount)
        {
            kind = type;
            remaining = Mathf.Max(0, amount);
        }
        public void RestoreRemaining(int amount)
        {
            remaining=Mathf.Clamp(amount,0,remaining);
            gameObject.SetActive(remaining>0);
        }
        public int Harvest(int amount)
        {
            int taken = Mathf.Clamp(amount, 0, remaining);
            remaining -= taken;
            if (remaining == 0) gameObject.SetActive(false);
            return taken;
        }
    }
}
