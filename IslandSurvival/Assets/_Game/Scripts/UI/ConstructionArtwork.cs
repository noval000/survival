using UnityEngine;

namespace IslandSurvival.UI
{
    // Field-construction artwork is drawn inside the existing hit rectangles.
    internal static class ConstructionArtwork
    {
        private static readonly string[] Pieces = { "piece_foundation", "piece_wall", "piece_doorway", "piece_door", "piece_roof" };
        private static readonly string[] Materials = { "material_twig", "material_timber", "material_stone", "material_steel", "material_concrete" };
        internal static readonly Color Ready = CraftArtwork.Ready;
        internal static readonly Color Missing = CraftArtwork.Missing;
        internal static string Material(int tier) => Materials[tier];
        internal static string Piece(int kind) => Pieces[kind];

        internal static void Panel(Rect rect) => IslandArt.DrawStill(rect, ArtSurface.BuildPanel);

        internal static ArtState State(Rect rect, bool enabled = true, bool active = false) =>
            IslandArt.State(enabled, active, HudArtwork.PointerPressed(rect));

        internal static Rect Region(Rect rect, float x, float y, float width, float height) =>
            CraftArtwork.Region(rect, x, y, width, height);

        internal static void Choice(Rect rect, string title, int wood, string icon, ArtState state, Color costColor)
        {
            Row(rect, title, "", icon, state, ArtSurface.BuildCard, costColor, null, false, wood);
        }

        internal static void Card(Rect rect, string title, string detail, string icon, ArtState state = ArtState.Normal,
            Color? detailColor = null, float? meter = null, bool meterWarning = false)
        {
            Row(rect, title, detail, icon, state, ArtSurface.BuildCard, detailColor, meter, meterWarning);
        }

        internal static void Command(Rect rect, string title, string detail, string icon, ArtState state,
            Color? detailColor = null, float? meter = null, bool meterWarning = false)
        {
            Row(rect, title, detail, icon, state, ArtSurface.BuildCommand, detailColor, meter, meterWarning);
        }

        private static void Row(Rect rect, string title, string detail, string icon, ArtState state,
            ArtSurface surface, Color? detailColor, float? meter, bool meterWarning, int woodCost = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            rect = IslandMotion.Animate(rect, surface, state, out float flash);
            bool place = icon == "tool_place" && state == ArtState.Active;
            if (place) surface = ArtSurface.Primary;
            IslandArt.DrawStill(rect, surface, state);
            float size = Mathf.Min(rect.height * .78f, rect.width * .225f);
            float pad = Mathf.Min(rect.height * .14f, rect.width * .043f);
            var picture = new Rect(rect.x + pad, rect.center.y - size / 2f, size, size);
            bool command = surface == ArtSurface.BuildCommand || place;
            Color foreground = IslandArt.Foreground(surface, state);
            if (command) picture = IslandMotion.Scale(picture, .73f);
            bool tool = icon.StartsWith("tool_", System.StringComparison.Ordinal);
            Color iconColor = tool ? (command ? foreground : detailColor ?? foreground) : Color.white;
            if (state == ArtState.Disabled && !tool)
                iconColor = new Color(.76f, .76f, .76f, 1f);
            IslandArt.DrawBuildIcon(picture, icon, iconColor);
            Rect content = Rect.MinMaxRect(rect.x + size + pad * 2f, rect.y, rect.xMax - pad, rect.yMax);
            if (woodCost == 0 && string.IsNullOrEmpty(detail) && !meter.HasValue)
            {
                GameplayHud.Label(content, title, rect.height * .32f, foreground, TextAnchor.MiddleLeft);
                IslandArt.FeedbackSheen(rect, flash);
                return;
            }
            if (woodCost > 0)
            {
                // In the chooser one aligned resource column replaces five repeated captions.
                float costWidth = content.width * .33f;
                var cost = new Rect(content.xMax - costWidth, content.y, costWidth, content.height);
                content.xMax = cost.x;
                GameplayHud.Label(content, title, rect.height * .325f, foreground, TextAnchor.MiddleLeft, true);
                float wood = Mathf.Min(cost.height * .41f, cost.width * .39f);
                InventoryArtwork.Supply(new Rect(cost.xMax - wood, cost.center.y - wood * .5f, wood, wood), "wood");
                cost.xMax -= wood;
                GameplayHud.Label(cost, woodCost.ToString(), rect.height * .29f,
                    detailColor ?? IslandTheme.MutedText, TextAnchor.MiddleRight, true);
                IslandArt.FeedbackSheen(rect, flash);
                return;
            }
            GameplayHud.Label(Region(content, 0, .055f, 1, .425f), title, rect.height * .31f, foreground,
                TextAnchor.MiddleLeft, true);
            GameplayHud.Label(Region(content, 0, .49f, 1, meter.HasValue ? .27f : .425f), detail, rect.height * (meter.HasValue ? .23f : .263f),
                place ? foreground : detailColor ?? IslandTheme.MutedText, TextAnchor.MiddleLeft);
            if (meter.HasValue) Progress(Region(content, 0, .80f, .98f, .10f), meter.Value, meterWarning);
            IslandArt.FeedbackSheen(rect, flash);
        }

        internal static void Progress(Rect rect, float fraction, bool warning)
        {
            IslandArt.DrawStill(rect, ArtSurface.BuildTrack);
            if (fraction <= 0f) return;
            IslandArt.DrawStill(Region(rect, .015f, .10f, .97f * Mathf.Clamp01(fraction), .80f),
                warning ? ArtSurface.BuildRiskFill : ArtSurface.BuildSafeFill);
        }

        // The visual zone uses the same normalized phase and interval as PickAction.
        internal static Rect PickBar(Rect row) => Region(row, .04f, .18f, .92f, .64f);
        internal static Rect PickZone(Rect bar, float center, float width) => Region(bar, center - width * .5f, 0, width, 1);
        internal static Rect PickMarker(Rect bar, float phase)
        {
            float width = Mathf.Min(bar.width, Mathf.Max(2f, bar.width * .027f));
            return new Rect(Mathf.Clamp(bar.x + Mathf.Clamp01(phase) * bar.width - width * .5f, bar.x, bar.xMax - width),
                bar.y - bar.height * .12f, width, bar.height * 1.24f);
        }

        internal static void Picking(Rect row, float center, float width, float phase)
        {
            IslandArt.DrawStill(row, ArtSurface.BuildCard);
            Rect bar = PickBar(row);
            IslandArt.DrawStill(bar, ArtSurface.BuildTrack);
            var zone = IslandArt.BuildGlyph("pick_zone");
            var marker = IslandArt.BuildGlyph("pick_marker");
            if (zone) GUI.DrawTexture(PickZone(bar, center, width), zone.texture, ScaleMode.StretchToFill, true);
            if (marker) GUI.DrawTexture(PickMarker(bar, phase), marker.texture, ScaleMode.StretchToFill, true);
        }
    }

    // Prevent durability from animating across unrelated structures or material tiers.
    internal struct ConstructionConditionMotion
    {
        private object target;
        private int tier;
        private IslandMotion.Meter meter;

        internal float Sample(object next, int nextTier, float fraction, float now)
        {
            if (!object.ReferenceEquals(target, next) || tier != nextTier) meter = default;
            target = next;
            tier = nextTier;
            return meter.Sample(fraction, now);
        }
    }
}
