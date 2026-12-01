using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        private const int Capacity = 30, HotbarSize = 6;
        private readonly ResourceKind[] kinds = new ResourceKind[Capacity];
        private readonly int[] counts = new int[Capacity];
        private readonly int[] durability = new int[Capacity];
        private int selected;
        public static bool IsTool(ResourceKind kind) => ItemCatalog.Get(kind).Durability > 0;
        public void WearTool() { if (Equipped is ResourceKind kind && IsTool(kind) && --durability[selected] <= 0) { counts[selected] = 0; durability[selected] = 0; } }
        private bool expanded;
        private void Awake() => GrantStarterTool();
        public void GrantStarterTool() { if (Count(ResourceKind.StoneAxe) == 0) Add(ResourceKind.StoneAxe, 1); }
        public bool IsOpen => expanded;
        public ResourceKind? Equipped => counts[selected] > 0 ? kinds[selected] : (ResourceKind?)null;
        private static int Limit(ResourceKind kind) => ItemCatalog.Get(kind).StackLimit;
        public int Count(ResourceKind kind) { int total = 0; for (int i = 0; i < Capacity; i++) if (kinds[i] == kind) total += counts[i]; return total; }
        public bool SpendWood(int amount) { if (amount <= 0 || Count(ResourceKind.Wood) < amount) return false; Remove(ResourceKind.Wood, amount); return true; }
        private void Remove(ResourceKind kind, int amount) { for (int i = Capacity - 1; i >= 0 && amount > 0; i--) { if (kinds[i] != kind) continue; int n = Mathf.Min(counts[i], amount); counts[i] -= n; amount -= n; } }
        public bool Craft(ResourceKind kind)
        {
            var recipe = RecipeCatalog.Get(kind);
            if (recipe == null || recipe.Station != CraftStation.Hand || recipe.RequiresResearch) return false;
            int wood = recipe.Wood, stone = recipe.Stone;
            if (Count(ResourceKind.Wood) < wood || Count(ResourceKind.Stone) < stone || FreeFor(kind) < 1) return false;
            Remove(ResourceKind.Wood, wood); Remove(ResourceKind.Stone, stone); Add(kind, 1); return true;
        }
        private Rect CraftRect(int i) => new Rect(PanelRect.xMax + 8, PanelRect.y + i * Cell, Cell * 2.6f, Cell - 4);
        public int FreeFor(ResourceKind kind)
        {
            int free = 0;
            for (int i = 0; i < Capacity; i++)
                if (counts[i] == 0 || kinds[i] == kind) free += Limit(kind) - counts[i];
            return free;
        }
        public int Add(ResourceKind kind, int amount)
        {
            int left = Mathf.Max(0, amount);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Capacity && left > 0; i++)
                {
                    if (pass == 0 ? counts[i] == 0 || kinds[i] != kind : counts[i] != 0) continue;
                    int n = Mathf.Min(left, Limit(kind) - counts[i]);
                    kinds[i] = kind;
                    counts[i] += n;
                    if (n > 0 && IsTool(kind)) durability[i] = ItemCatalog.Get(kind).Durability;
                    left -= n;
                }
            return Mathf.Max(0, amount) - left;
        }
        public void Toggle() { expanded = !expanded; if (!Application.isMobilePlatform) { Cursor.lockState = expanded ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = expanded; } }
        public bool HandleTouch(Vector2 point)
        {
            point.y = Screen.height - point.y;
            if (ToggleRect.Contains(point)) { Toggle(); return true; }
            for (int i = 0; i < HotbarSize; i++)
                if (SlotRect(i, false).Contains(point)) { selected = i; return true; }
            if (expanded) { for (int i = HotbarSize; i < Capacity; i++) if (SlotRect(i, true).Contains(point)) { if (i < HotbarSize) selected = i; else { (kinds[i], kinds[selected]) = (kinds[selected], kinds[i]); (counts[i], counts[selected]) = (counts[selected], counts[i]); (durability[i], durability[selected]) = (durability[selected], durability[i]); } return true; } for (int i = 0; i < 2; i++) if (CraftRect(i).Contains(point)) { Craft(i == 0 ? ResourceKind.StoneAxe : ResourceKind.StonePickaxe); return true; } }
            return expanded;
        }
        private void Update()
        {
            if (!Application.isMobilePlatform && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && expanded) HandleTouch(Mouse.current.position.ReadValue());
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.tabKey.wasPressedThisFrame) Toggle();
            if (expanded && keyboard.zKey.wasPressedThisFrame) Craft(ResourceKind.StoneAxe);
            if (expanded && keyboard.xKey.wasPressedThisFrame) Craft(ResourceKind.StonePickaxe);
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
            for (int i = 0; i < HotbarSize; i++)
                if (keyboard[keys[i]].wasPressedThisFrame) selected = i;
        }
        private float Cell => Mathf.Min(Screen.height * .105f, Screen.width / 12f);
        private Rect ToggleRect => new Rect(16, 16, Cell * 2, Cell * .65f);
        private Rect PanelRect => new Rect(Screen.width / 2f - Cell * 3 - 8, Screen.height / 2f - Cell * 2 - 8, Cell * 6 + 16, Cell * 4 + 16);
        private Rect SlotRect(int i, bool grid)
        {
            int index = grid ? i - HotbarSize : i;
            float x = Screen.width / 2f - Cell * 3 + (index % 6) * Cell;
            float y = grid ? Screen.height / 2f - Cell * 2 + (index / 6) * Cell : Screen.height - Cell - 12;
            return new Rect(x, y, Cell - 3, Cell - 3);
        }
        private void OnGUI()
        {
            GUI.Box(ToggleRect, "Inventory [Tab]");
            if (expanded) { GUI.Box(PanelRect, ""); GUI.Box(CraftRect(0), "Axe [Z]\n30 Wood"); GUI.Box(CraftRect(1), "Pickaxe [X]\n20 Wood / 30 Stone"); }
            for (int i = expanded ? HotbarSize : 0; i < (expanded ? Capacity : HotbarSize); i++)
                DrawSlot(i, expanded);
            if (expanded)
                for (int i = 0; i < HotbarSize; i++) DrawSlot(i, false);
        }
        private void DrawSlot(int i, bool grid)
        {
            var old = GUI.color;
            if (i == selected) GUI.color = new Color(1f, .85f, .45f);
            GUI.Box(SlotRect(i, grid), counts[i] > 0 ? (IsTool(kinds[i]) ? $"{(kinds[i] == ResourceKind.StoneAxe ? "Axe" : "Pickaxe")}\n{durability[i]}/{ItemCatalog.Get(kinds[i]).Durability}" : $"{kinds[i]}\n{counts[i]}") : (i < HotbarSize ? (i + 1).ToString() : ""));
            GUI.color = old;
        }
    }
}
