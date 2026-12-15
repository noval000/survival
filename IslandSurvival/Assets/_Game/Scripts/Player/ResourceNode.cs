using UnityEngine;

namespace IslandSurvival.Player
{
    // Append new values: ResourceKind is serialized as an integer in existing profiles/world snapshots.
    public enum ResourceKind { Wood, Stone, StoneAxe, StonePickaxe, ResearchTable, WeaponForge, BuildingHammer, WoodenSpear, WoodenStorage, ClaimCore, Lockpick, IronOre, Metal, Charcoal, Furnace, Berries, DrinkingWater, Bandage, SleepingBag, RaidGrenade, RaidCharge, CookedBerries }

    public sealed class ResourceNode : MonoBehaviour
    {
        [SerializeField] private ResourceKind kind;
        [SerializeField] private int remaining = 100;
        public ResourceKind Kind => kind;
        public int Remaining => remaining;
        public long RespawnAt {get; private set;}
        public long NewDeadline()=>System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()+(kind==ResourceKind.Berries?300:kind==ResourceKind.DrinkingWater?120:kind==ResourceKind.Wood?900:kind==ResourceKind.IronOre?1800:1200);
        public void Configure(ResourceKind type, int amount)
        {
            kind = type;
            remaining = Mathf.Max(0, amount);
        }
        public void RestoreRemaining(int amount,long deadline=0)
        {
            remaining=Mathf.Max(0,amount);
            RespawnAt=remaining==0?(deadline>0?deadline:NewDeadline()):0;
            gameObject.SetActive(remaining>0);
        }
        public int Harvest(int amount)
        {
            int taken = Mathf.Clamp(amount, 0, remaining);
            remaining -= taken;
            if (remaining == 0) {if(taken>0)RespawnAt=NewDeadline();gameObject.SetActive(false);}
            return taken;
        }
    }
}
