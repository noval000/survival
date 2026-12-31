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

        internal static void Category(Rect rect, string title, string icon, ArtState state)
        {
            Rect visual = IslandMotion.Animate(rect, ArtSurface.CraftCommand, state, out float flash);
            if (state != ArtState.Normal) IslandArt.DrawStill(visual, ArtSurface.CraftCommand, state);
            Color tint = state == ArtState.Normal ? IslandTheme.MutedText : IslandArt.Foreground(ArtSurface.CraftCommand, state);
            // Keep a readable category name on compact screens. Drop only
            // the redundant icon when the caption needs the whole column.
            bool showIcon = visual.width >= 114f && visual.width >= visual.height * 2.5f;
            float pad = visual.width * .065f;
            var text = Rect.MinMaxRect(visual.x + pad, visual.y, visual.xMax - pad, visual.yMax);
            if (showIcon)
            {
                float size = Mathf.Min(visual.height * .44f, visual.width * .17f);
                IslandArt.DrawIcon(new Rect(text.x, visual.center.y - size * .5f, size, size), icon, tint);
                text.xMin += size + pad;
            }
            GameplayHud.Label(text, title, visual.height * .325f, tint,
                showIcon ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, state == ArtState.Active);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Confirm(Rect rect, string title, ArtState state)
        {
            Rect visual = IslandMotion.Animate(rect, ArtSurface.Primary, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.Primary, state);
            GameplayHud.Label(Region(visual, .04f, 0, .92f, 1f), title, visual.height * .36f,
                IslandArt.Foreground(ArtSurface.Primary, state), emphasis: true);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Command(Rect rect, string title, ArtState state, string icon = null)
        {
            Rect visual = IslandMotion.Animate(rect, ArtSurface.CraftCommand, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.CraftCommand, state);
            Color color = IslandArt.Foreground(ArtSurface.CraftCommand, state);
            Rect label = Region(visual, .04f, 0, .92f, 1f);
            if (icon != null && string.IsNullOrEmpty(title))
            {
                IslandArt.DrawIcon(IslandMotion.Scale(visual, .46f), icon, color);
                return;
            }
            if (icon != null && visual.width >= visual.height * 2.25f)
            {
                float size = Mathf.Min(visual.height * .58f, visual.width * .19f);
                float pad = Mathf.Min(visual.height * .15f, visual.width * .06f);
                IslandArt.DrawIcon(new Rect(visual.x + pad, visual.center.y - size / 2f, size, size), icon, color);
                label.xMin = visual.x + size + pad * 2f;
            }
            GameplayHud.Label(label, title, visual.height * .315f, color, emphasis: state != ArtState.Disabled);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Quantity(Rect rect, string icon, ArtState state)
        {
            Rect visual = IslandMotion.Animate(rect, ArtSurface.CraftCommand, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.CraftCommand, state);
            IslandArt.DrawIcon(IslandMotion.Scale(visual, .45f), icon, IslandArt.Foreground(ArtSurface.CraftCommand, state));
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Recipe(Rect rect, Texture2D texture, string title, string status, string glyph,
            Color statusColor, ArtState state)
            => Tile(rect, texture, null, title, status, glyph, statusColor, state);

        internal static void GearRecipe(Rect rect, string slotGlyph, string title, string status, string glyph,
            Color statusColor, ArtState state)
            => Tile(rect, null, slotGlyph, title, status, glyph, statusColor, state);

        private static void Tile(Rect rect, Texture2D texture, string gear, string title, string status,
            string glyph, Color statusColor, ArtState state)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.CraftCard, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.CraftCard, state);
            bool compact = rect.width < 133f || rect.width < rect.height * 1.77f;
            float size = Mathf.Min(rect.height * (compact ? .52f : .68f), rect.width * (compact ? .65f : .29f));
            var picture = new Rect(compact ? rect.center.x - size * .5f : rect.x + rect.width * .045f,
                compact ? rect.y + rect.height * .04f : rect.center.y - size * .5f, size, size);
            if (gear != null) IslandArt.DrawInventoryIcon(IslandMotion.Scale(picture, .8f), gear, IslandTheme.TextColor);
            else if (!DrawSupply(picture, title))
            {
                if (texture) GUI.DrawTexture(picture, texture, ScaleMode.ScaleToFit, true);
                else IslandArt.DrawCraftIcon(IslandMotion.Scale(picture, .67f), "blueprint", IslandTheme.MutedText);
            }
            Rect label = compact ? Region(rect, .025f, .55f, .95f, .41f) :
                Rect.MinMaxRect(picture.xMax + rect.width * .035f, rect.y + rect.height * .055f,
                    rect.xMax - rect.width * .045f, rect.y + rect.height * .596f);
            // The full requirement and blocking reason are in the selected item's inspector.
            string shortName = title == "Исследовательский стол" ? "Стол науки" :
                title == "Деревянный ящик" ? "Ящик" : title == "Спальный мешок" ? "Спальник" : title;
            GameplayHud.Label(label, shortName, rect.height * (compact ? .178f : .216f),
                state == ArtState.Disabled ? IslandTheme.MutedText : IslandArt.Foreground(ArtSurface.CraftCard, state),
                compact ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true);
            if (!compact)
            {
                var detail = Rect.MinMaxRect(label.xMin, rect.y + rect.height * .612f, label.xMax,
                    rect.yMax - rect.height * .073f);
                GameplayHud.Label(detail, status, rect.height * .167f, statusColor, TextAnchor.MiddleLeft);
            }
            else if (glyph != "ready" || status == "Надето")
            {
                float badge = Mathf.Min(rect.width * .15f, rect.height * .19f);
                IslandArt.DrawCraftIcon(new Rect(rect.xMax - badge * 1.3f, rect.y + badge * .22f, badge, badge),
                    glyph, statusColor);
            }
            IslandArt.FeedbackSheen(rect, flash);
        }

        internal static void Signal(Rect rect, string glyph, string title, Color color)
        {
            float size = Mathf.Min(rect.height * .77f, rect.width * .18f);
            IslandArt.DrawCraftIcon(new Rect(rect.x, rect.center.y - size / 2f, size, size), glyph, color);
            rect.xMin += size + rect.height * .12f;
            GameplayHud.Label(rect, title, rect.height * .57f, color, TextAnchor.MiddleLeft);
        }

        internal static void Requirement(Rect rect, Texture2D texture, string title, int available, int required)
        {
            if (required <= 0) return;
            bool enough = available >= required;
            IslandArt.DrawStill(rect, enough ? ArtSurface.CraftEnough : ArtSurface.CraftMissing);
            bool narrow = rect.width < 124f || rect.width < rect.height * 1.88f;
            float size = Mathf.Min(rect.width * .32f, rect.height * (narrow ? .43f : .57f));
            float pad = rect.width * .05f;
            var picture = new Rect(rect.x + pad, rect.y + (narrow ? rect.height * .055f : (rect.height - size) * .5f), size, size);
            if (!DrawSupply(picture, title) && texture) GUI.DrawTexture(picture, texture, ScaleMode.ScaleToFit, true);
            Rect content = Rect.MinMaxRect(picture.xMax + pad, rect.y, rect.xMax - pad, rect.yMax);
            GameplayHud.Label(Region(content, 0, .05f, 1f, .43f), title, rect.height * .222f,
                IslandTheme.TextColor, TextAnchor.MiddleLeft);
            Rect numbers = Region(narrow ? rect : content, .02f, .47f, .96f, .43f);
            GameplayHud.Label(numbers, $"{available} / {required}", rect.height * .26f,
                enough ? Ready : Missing, narrow ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true);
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
