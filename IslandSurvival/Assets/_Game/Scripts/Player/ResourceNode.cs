using UnityEngine;

namespace IslandSurvival.Player
{
    // Append new values: ResourceKind is serialized as an integer in existing profiles/world snapshots.
    public enum ResourceKind { Wood, Stone, StoneAxe, StonePickaxe, ResearchTable, WeaponForge, BuildingHammer, WoodenSpear, WoodenStorage, ClaimCore, Lockpick, IronOre, Metal, Charcoal, Furnace, Berries, DrinkingWater, Bandage, SleepingBag, RaidGrenade, RaidCharge, CookedBerries, Scrap, Webbing, Ferrule, Cleaver, Cudgel, Harpoon }

    public sealed class ResourceNode : MonoBehaviour
    {
        [SerializeField] private ResourceKind kind;
        [SerializeField] private int remaining = 100;
        public ResourceKind Kind => kind;
        public int Remaining => remaining;
        public long RespawnAt {get; private set;}
        // Natural-material respawn delays, shared by NewDeadline and the R23
        // contract check so the delays stay a single source of truth.
        internal static int RespawnSecondsFor(ResourceKind kind) =>
            kind == ResourceKind.Berries ? 300 :
            kind == ResourceKind.DrinkingWater ? 120 :
            kind == ResourceKind.Wood ? 900 :
            kind == ResourceKind.IronOre ? 1800 : 1200;

        public long NewDeadline()=>System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()+RespawnSecondsFor(kind);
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

#if UNITY_EDITOR
        // R23 (natural materials half): a source never yields more than it holds,
        // exhaustion deactivates it exactly once, and restore sets the respawn
        // deadline without touching the world. No scenes, assets or saves.
        internal static void CheckResourceNodeContract()
        {
            if (RespawnSecondsFor(ResourceKind.Berries) != 300 ||
                RespawnSecondsFor(ResourceKind.DrinkingWater) != 120 ||
                RespawnSecondsFor(ResourceKind.Wood) != 900 ||
                RespawnSecondsFor(ResourceKind.IronOre) != 1800 ||
                RespawnSecondsFor(ResourceKind.Stone) != 1200 ||
                RespawnSecondsFor(ResourceKind.Metal) != 1200)
                throw new System.InvalidOperationException("Некорректные сроки восстановления природных материалов");

            var root = new GameObject("Проверка природного материала");
            try
            {
                var node = root.AddComponent<ResourceNode>();
                node.Configure(ResourceKind.Stone, 60);
                if (node.Remaining != 60)
                    throw new System.InvalidOperationException("Природный материал не сохранил начальный запас");
                if (node.Harvest(10) != 10 || node.Remaining != 50)
                    throw new System.InvalidOperationException("Добыча не списала ровно запрошенное");
                if (node.Harvest(0) != 0 || node.Remaining != 50)
                    throw new System.InvalidOperationException("Нулевая добыча изменила запас");
                if (node.Harvest(1000) != 50 || node.Remaining != 0 || root.activeSelf)
                    throw new System.InvalidOperationException("Добыча сверх запаса или не отключила исчерпанный источник");
                if (node.Harvest(1) != 0)
                    throw new System.InvalidOperationException("Исчерпанный источник продолжает отдавать материал");
                node.RestoreRemaining(30, 0);
                if (node.Remaining != 30 || !root.activeSelf)
                    throw new System.InvalidOperationException("Восстановление запаса не включило источник");
                node.RestoreRemaining(0, 12345);
                if (node.Remaining != 0 || root.activeSelf || node.RespawnAt != 12345)
                    throw new System.InvalidOperationException("Исчерпание не сохранило срок восстановления");
            }
            finally { Object.DestroyImmediate(root); }
        }
#endif
    }
}
