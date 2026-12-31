using UnityEngine;
using IslandSurvival.Player;

namespace IslandSurvival.UI
{
    internal static class InventoryArtwork
    {
        internal static readonly string[] EquipmentGlyphs =
            { "head", "body", "legs", "feet", "pack" };

        private static Texture2D gear, supplies;
        private static readonly string[] Ids = {
            "wood", "stone", "metal", "charcoal", "stone_axe", "stone_pickaxe", "wooden_spear", "building_hammer",
            "sleeping_bag", "wooden_storage", "furnace", null, "berries", null, "drinking_water", "bandage"
        };

        internal static void Survivor(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!gear) gear = Resources.Load<Texture2D>("IslandUI/CoastGear");
            if (gear) GUI.DrawTextureWithTexCoords(rect, gear, new Rect(.769f, .006f, .128f, .488f));
        }

        internal static bool Supply(Rect area, string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            int i = System.Array.IndexOf(Ids, key);
            if (i < 0) return false;
            if (!supplies) supplies = Resources.Load<Texture2D>("IslandUI/CoastItems");
            if (!supplies) return false;
            float size = Mathf.Min(area.width, area.height);
            GUI.DrawTextureWithTexCoords(new Rect(area.center - Vector2.one * size * .5f, Vector2.one * size),
                supplies, new Rect((i % 4) * .25f + .002f, (3 - i / 4) * .25f + .002f, .246f, .246f));
            return true;
        }

        internal static void Equipment(Rect rect, int index, string title, ArtState state)
        {
            IslandArt.DrawStill(rect, ArtSurface.InventoryEquipment, state);
            if (Event.current.type != EventType.Repaint) return;
            if (state == ArtState.Disabled)
            {
                IslandArt.DrawInventoryIcon(IslandMotion.Scale(rect, .46f), EquipmentGlyphs[index],
                    new Color32(101, 114, 125, 255));
                return;
            }
            if (!gear) gear = Resources.Load<Texture2D>("IslandUI/CoastGear");
            if (gear)
            {
                GUI.DrawTextureWithTexCoords(IslandMotion.Scale(rect, .91f), gear,
                    new Rect((index % 3) / 3f + .004f, (1 - index / 3) * .5f + .006f, .325f, .488f));
                return;
            }
            Color color = IslandArt.Foreground(ArtSurface.InventoryEquipment, state);
            float size = rect.height * .58f;
            IslandArt.DrawInventoryIcon(new Rect(rect.center.x - size * .5f, rect.y + rect.height * .05f, size, size),
                EquipmentGlyphs[index], color);
            GameplayHud.Label(new Rect(rect.x + rect.width * .06f, rect.y + rect.height * .66f, rect.width * .88f, rect.height * .24f),
                title, rect.height * .23f, color, emphasis: true);
        }

        internal static void Empty(Rect rect)
        {
            // The slot frame alone denotes free space.
        }

        internal static void Amount(Rect rect, string value, float size)
        {
            // Reserve enough width for full stack limits and durability ratios.

            GameplayHud.Label(rect, value, size, IslandTheme.TextColor, TextAnchor.MiddleRight, true);
        }

        internal static void ItemContent(Rect rect, Texture2D texture, ItemDefinition definition, int count, int condition)
        {
            if (Event.current.type != EventType.Repaint) return;
            float pad = rect.height * .075f;
            bool tool = definition.Durability > 0;
            bool stack = !tool && count > 1;
            var picture = new Rect(rect.x + pad, rect.y + rect.height * .07f,
                rect.width - 2f * pad, rect.height * (stack ? .65f : tool ? .755f : .86f));
            if (!Supply(picture, definition.Id))
            {
                if (texture) GUI.DrawTexture(picture, texture, ScaleMode.ScaleToFit, true);
                else GameplayHud.WrappedLabel(picture, definition.Name, rect.height * .21f);
            }
            if (stack)
            {
                var amount = new Rect(rect.x + pad, rect.y + rect.height * .675f,
                    rect.width - pad * 1.45f, rect.height * .27f);
                amount.xMin = Mathf.Max(amount.xMin, amount.xMax - rect.height * .79f);
                GameplayHud.Fill(amount, new Color32(6, 11, 15, 194));
                Amount(amount, count.ToString(), rect.height * .218f);
            }
            if (tool)
            {
                var wear = new Rect(rect.x + pad, rect.y + rect.height * .86f, rect.width - 2f * pad, rect.height * .045f);
                float fraction = Mathf.Clamp01((float)condition / definition.Durability);
                HudArtwork.Progress(wear, fraction, fraction <= .25f ? ArtSurface.HudHealth : ArtSurface.HudEnergy);
            }
        }

        internal static void Action(Rect rect, string icon, string title, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect visual = IslandMotion.Animate(rect, ArtSurface.InventoryAction, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.InventoryAction, state);
            Color color = IslandArt.Foreground(ArtSurface.InventoryAction, state);
            bool withIcon = visual.width > visual.height * 2.8f || title.Length <= 6;
            float size = withIcon ? Mathf.Min(visual.height * .44f, visual.width * .20f) : 0f;
            float pad = visual.height * .11f;
            if (withIcon) IslandArt.DrawIcon(new Rect(visual.x + pad, visual.center.y - size * .5f, size, size), icon, color);
            GameplayHud.Label(new Rect(visual.x + size + pad, visual.y,
                Mathf.Max(0f, visual.width - size - pad * 2f), visual.height), title, visual.height * .316f,
                color, emphasis: state != ArtState.Disabled);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Destination(Rect rect, bool compatible)
        {
            IslandArt.DrawStill(rect, compatible ? ArtSurface.InventoryTarget : ArtSurface.InventoryBlocked);
            float size = Mathf.Min(rect.width, rect.height) * .24f;
            IslandArt.DrawIcon(new Rect(rect.xMax - size - rect.height * .08f, rect.y + rect.height * .08f, size, size),
                compatible ? "check" : "close", compatible ? IslandTheme.Success : IslandTheme.Health);
        }

        internal static void DetailPicture(Rect rect, Texture2D texture, string fallback)
        {
            if (Event.current.type != EventType.Repaint) return;
            IslandArt.DrawStill(rect, ArtSurface.InventoryDetail);
            var picture = IslandMotion.Scale(rect, .87f);
            if (texture) GUI.DrawTexture(picture, texture, ScaleMode.ScaleToFit, true);
            else GameplayHud.WrappedLabel(picture, fallback, rect.height * .16f);
        }
    }
}
