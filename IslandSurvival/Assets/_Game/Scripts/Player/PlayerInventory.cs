using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        private const int Capacity = 24, StackLimit = 100, HotbarSize = 6;
        private readonly ResourceKind[] kinds = new ResourceKind[Capacity];
        private readonly int[] counts = new int[Capacity];
        private int selected;
        private bool expanded;
        public int FreeFor(ResourceKind kind)
        {
            int free = 0;
            for (int i = 0; i < Capacity; i++)
                if (counts[i] == 0 || kinds[i] == kind) free += StackLimit - counts[i];
            return free;
        }
        public int Add(ResourceKind kind, int amount)
        {
            int left = Mathf.Max(0, amount);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Capacity && left > 0; i++)
                {
                    if (pass == 0 ? counts[i] == 0 || kinds[i] != kind : counts[i] != 0) continue;
                    int n = Mathf.Min(left, StackLimit - counts[i]);
                    kinds[i] = kind;
                    counts[i] += n;
                    left -= n;
                }
            return Mathf.Max(0, amount) - left;
        }
        public void Toggle() => expanded = !expanded;
        public bool HandleTouch(Vector2 point)
        {
            point.y = Screen.height - point.y;
            if (ToggleRect.Contains(point)) { Toggle(); return true; }
            for (int i = 0; i < HotbarSize; i++)
                if (SlotRect(i, false).Contains(point)) { selected = i; return true; }
            return expanded && PanelRect.Contains(point);
        }
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.tabKey.wasPressedThisFrame) Toggle();
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
            for (int i = 0; i < HotbarSize; i++)
                if (keyboard[keys[i]].wasPressedThisFrame) selected = i;
        }
        private float Cell => Mathf.Min(Screen.height * .105f, Screen.width / 12f);
        private Rect ToggleRect => new Rect(16, 16, Cell * 2, Cell * .65f);
        private Rect PanelRect => new Rect(Screen.width / 2f - Cell * 3 - 8, Screen.height / 2f - Cell * 2 - 8, Cell * 6 + 16, Cell * 4 + 16);
        private Rect SlotRect(int i, bool grid)
        {
            float x = Screen.width / 2f - Cell * 3 + (i % 6) * Cell;
            float y = grid ? Screen.height / 2f - Cell * 2 + (i / 6) * Cell : Screen.height - Cell - 12;
            return new Rect(x, y, Cell - 3, Cell - 3);
        }
        private void OnGUI()
        {
            GUI.Box(ToggleRect, "Inventory [Tab]");
            if (expanded) GUI.Box(PanelRect, "");
            for (int i = 0; i < (expanded ? Capacity : HotbarSize); i++)
                DrawSlot(i, expanded);
            if (expanded)
                for (int i = 0; i < HotbarSize; i++) DrawSlot(i, false);
        }
        private void DrawSlot(int i, bool grid)
        {
            var old = GUI.color;
            if (i == selected) GUI.color = new Color(1f, .85f, .45f);
            GUI.Box(SlotRect(i, grid), counts[i] > 0 ? $"{kinds[i]}\n{counts[i]}" : (i < HotbarSize ? (i + 1).ToString() : ""));
            GUI.color = old;
        }
    }
}
