using IslandSurvival.Player;
using UnityEngine;

namespace IslandSurvival.UI
{
    internal static class CraftArtwork
    {
        internal static readonly Color Ready = new Color32(190, 215, 164, 255);
        internal static readonly Color Missing = new Color32(245, 169, 147, 255);

        internal static Rect Region(Rect rect, float x, float y, float w, float h) =>
            new Rect(rect.x + rect.width * x, rect.y + rect.height * y, rect.width * w, rect.height * h);

        private static bool DrawSupply(Rect rect, string title)
        {
            switch (title)
            {
                case "Спальный мешок": return InventoryArtwork.Supply(rect, "sleeping_bag");
                case "Ягоды": return InventoryArtwork.Supply(rect, "berries");
                case "Питьевая вода": return InventoryArtwork.Supply(rect, "drinking_water");
                case "Бинт": return InventoryArtwork.Supply(rect, "bandage");
                case "Металлический слиток": return InventoryArtwork.Supply(rect, "metal");
                case "Древесный уголь": return InventoryArtwork.Supply(rect, "charcoal");
                case "Печь": return InventoryArtwork.Supply(rect, "furnace");
                case "Молоток": return InventoryArtwork.Supply(rect, "building_hammer");
                case "Копьё": return InventoryArtwork.Supply(rect, "wooden_spear");
                case "Деревянный ящик": return InventoryArtwork.Supply(rect, "wooden_storage");
                case "Дерево": return InventoryArtwork.Supply(rect, "wood");
                case "Камень": return InventoryArtwork.Supply(rect, "stone");
                case "Топор": return InventoryArtwork.Supply(rect, "stone_axe");
                case "Кирка": return InventoryArtwork.Supply(rect, "stone_pickaxe");
                default: return false;
            }
        }

        internal static void Picture(Rect rect, Texture2D texture, string title = null)
        {
            IslandArt.DrawStill(rect, ArtSurface.CraftPicture);
            if (DrawSupply(IslandMotion.Scale(rect, .85f), title)) return;
            if (texture) GUI.DrawTexture(IslandMotion.Scale(rect, .85f), texture, ScaleMode.ScaleToFit, true);
            else IslandArt.DrawCraftIcon(IslandMotion.Scale(rect, .55f), "blueprint", IslandTheme.MutedText);
        }

        internal static void Command(Rect rect, string title, ArtState state, string icon = null)
        {
            Rect visual = IslandMotion.Animate(rect, ArtSurface.CraftCommand, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.CraftCommand, state);
            Color color = IslandArt.Foreground(ArtSurface.CraftCommand, state);
            Rect label = Region(visual, .04f, 0, .92f, 1f);
            if (icon != null)
            {
                float size = Mathf.Min(visual.height * .58f, visual.width * .19f);
                float pad = Mathf.Min(visual.height * .15f, visual.width * .06f);
                IslandArt.DrawIcon(new Rect(visual.x + pad, visual.center.y - size / 2f, size, size), icon, color);
                label.xMin = visual.x + size + pad * 2f;
            }
            GameplayHud.Label(label, title, visual.height * .43f, color, emphasis: state != ArtState.Disabled);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Quantity(Rect rect, string icon, ArtState state)
        {
            float diameter = Mathf.Min(rect.width, rect.height);
            var circle = new Rect(rect.center - Vector2.one * diameter / 2f, Vector2.one * diameter);
            circle = IslandMotion.Animate(circle, ArtSurface.CraftDial, state, out float flash);
            IslandArt.DrawStill(circle, ArtSurface.CraftDial, state);
            IslandArt.DrawIcon(IslandMotion.Scale(circle, .47f), icon, IslandArt.Foreground(ArtSurface.CraftDial, state));
            IslandArt.FeedbackSheen(circle, flash);
        }

        internal static void Recipe(Rect rect, Texture2D texture, string title, string status, string glyph,
            Color statusColor, ArtState state)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.CraftCard, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.CraftCard, state);
            float size = Mathf.Min(rect.height * .84f, rect.width * .27f);
            float pad = rect.height * .08f;
            Picture(new Rect(rect.x + pad, rect.y + pad, size, size), texture, title);
            Rect content = Rect.MinMaxRect(rect.x + pad * 2f + size, rect.y, rect.xMax - Mathf.Max(pad, rect.width * .035f), rect.yMax);
            GameplayHud.Label(Region(content, 0, .09f, 1f, .43f), title, rect.height * .34f,
                IslandTheme.TextColor, TextAnchor.MiddleLeft, true);
            Signal(Region(content, 0, .53f, 1f, .38f), glyph, status, statusColor);
            IslandArt.FeedbackSheen(rect, flash);
        }

        // Worn gear has no item icon; its card shows the equipment-slot glyph.
        internal static void GearRecipe(Rect rect, string slotGlyph, string title, string status, string glyph,
            Color statusColor, ArtState state)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.CraftCard, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.CraftCard, state);
            float size = Mathf.Min(rect.height * .84f, rect.width * .27f);
            float pad = rect.height * .08f;
            var picture = new Rect(rect.x + pad, rect.y + pad, size, size);
            IslandArt.DrawStill(picture, ArtSurface.CraftPicture);
            IslandArt.DrawInventoryIcon(IslandMotion.Scale(picture, .58f), slotGlyph, IslandTheme.TextColor);
            Rect content = Rect.MinMaxRect(rect.x + pad * 2f + size, rect.y, rect.xMax - Mathf.Max(pad, rect.width * .035f), rect.yMax);
            GameplayHud.Label(Region(content, 0, .09f, 1f, .43f), title, rect.height * .34f,
                IslandTheme.TextColor, TextAnchor.MiddleLeft, true);
            Signal(Region(content, 0, .53f, 1f, .38f), glyph, status, statusColor);
            IslandArt.FeedbackSheen(rect, flash);
        }

        internal static void Signal(Rect rect, string glyph, string title, Color color)
        {
            float size = Mathf.Min(rect.height * .77f, rect.width * .18f);
            IslandArt.DrawCraftIcon(new Rect(rect.x, rect.center.y - size / 2f, size, size), glyph, color);
            rect.xMin += size + rect.height * .12f;
            GameplayHud.Label(rect, title, rect.height * .78f, color, TextAnchor.MiddleLeft);
        }

        internal static void Requirement(Rect rect, Texture2D texture, string title, int available, int required)
        {
            bool enough = available >= required;
            IslandArt.DrawStill(rect, required == 0 ? ArtSurface.CraftUnused :
                enough ? ArtSurface.CraftEnough : ArtSurface.CraftMissing);
            float size = Mathf.Min(rect.width * .29f, rect.height * .66f);
            float pad = rect.width * .055f;
            var picture = new Rect(rect.x + pad, rect.y + rect.height * .11f, size, size);
            if (!DrawSupply(picture, title) && texture) GUI.DrawTexture(picture, texture, ScaleMode.ScaleToFit, true);
            Rect content = Rect.MinMaxRect(picture.xMax + pad * .4f, rect.y, rect.xMax - pad, rect.yMax);
            GameplayHud.Label(Region(content, 0, .06f, 1f, .38f), title, rect.height * .28f,
                IslandTheme.MutedText, TextAnchor.MiddleLeft);
            GameplayHud.Label(Region(content, 0, .46f, 1f, .42f), required == 0 ? "—" : $"{available} / {required}",
                rect.height * .32f, required == 0 ? IslandTheme.MutedText : enough ? Ready : Missing,
                TextAnchor.MiddleLeft, true);
        }

        internal static void Progress(Rect rect, float fraction, bool blocked, bool flowing, float now)
        {
            IslandArt.DrawStill(rect, ArtSurface.CraftTrack);
            Rect fill = Region(rect, .018f, .13f, .964f * Mathf.Clamp01(fraction), .74f);
            if (fill.width <= 0f) return;
            IslandArt.DrawStill(fill, blocked ? ArtSurface.CraftBlockedFill : ArtSurface.CraftFill);
            if (!flowing || blocked || fraction >= 1f) return;
            var sheen = IslandArt.FeedbackSprite();
            if (!sheen) return;
            float phase = Mathf.Repeat(now / 1.15f, 1f);
            float width = Mathf.Min(fill.width, fill.height * 7f);
            using var alpha = new IslandMotion.AlphaScope(.65f * Mathf.Sin(phase * Mathf.PI));
            GUI.DrawTexture(new Rect(fill.x + (fill.width - width) * phase, fill.y, width, fill.height),
                sheen.texture, ScaleMode.StretchToFill, true);
        }

        internal static void Job(Rect rect, Texture2D texture, string title, string status, float fraction,
            bool running, bool blocked, ArtState state, float now)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.CraftCard, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.CraftCard, state);
            float size = Mathf.Min(rect.width * .3f, rect.height * .46f);
            Picture(new Rect(rect.x + rect.width * .05f, rect.y + rect.height * .06f, size, size), texture, title);
            var label = Rect.MinMaxRect(rect.x + rect.width * .08f + size, rect.y + rect.height * .06f,
                rect.xMax - rect.width * .045f, rect.y + rect.height * .53f);
            GameplayHud.WrappedLabel(label, title, rect.height * .26f);
            Signal(Region(rect, .07f, .53f, .86f, .23f), blocked ? "shortage" : running ? "work" : "waiting",
                status, blocked ? Missing : running ? IslandTheme.Accent : IslandTheme.MutedText);
            Progress(Region(rect, .055f, .79f, .89f, .11f), fraction, blocked, running, now);
            IslandArt.FeedbackSheen(rect, flash);
        }

        internal static void Empty(Rect rect, string title)
        {
            IslandArt.DrawStill(rect, ArtSurface.CraftEmpty);
            float size = Mathf.Min(rect.width * .25f, rect.height * .43f);
            IslandArt.DrawCraftIcon(new Rect(rect.center.x - size / 2f, rect.y + rect.height * .10f, size, size),
                "blueprint", IslandTheme.MutedText);
            GameplayHud.Label(Region(rect, .04f, .57f, .92f, .29f), title, rect.height * .22f, IslandTheme.MutedText);
        }
    }

    // Only the presentation samples the authoritative timer. A timer reset or
    // change of recipe clears the previous animation even if the jobs look alike.
    internal struct CraftProgressMotion
    {
        private IslandMotion.Meter meter;
        private CraftRecipe previousJob;
        private float previousTarget;

        internal float Sample(CraftRecipe job, float target, float now)
        {
            target = Mathf.Clamp01(target);
            if (!object.ReferenceEquals(job, previousJob) || target < previousTarget || job == null)
                meter = default;
            previousJob = job;
            previousTarget = target;
            return meter.Sample(target, now, true);
        }
    }
}
