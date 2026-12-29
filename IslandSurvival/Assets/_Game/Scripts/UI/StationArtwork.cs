using IslandSurvival.Player;
using UnityEngine;

namespace IslandSurvival.UI
{
    internal static class StationArtwork
    {
        internal static readonly string[] RoleNames = { "Сырьё", "Топливо", "Продукт", "Уголь" };
        internal static readonly string[] RoleGlyphs = { "ore", "fuel", "product", "charcoal" };
        internal static readonly string[] RoleHints = { "Руда или ягоды", "Дерево", "Слиток или запечённые ягоды", "Древесный уголь" };

        internal static Rect Region(Rect rect, float x, float y, float w, float h) =>
            CraftArtwork.Region(rect, x, y, w, h);

        internal static ArtState State(Rect rect, bool enabled = true, bool active = false) =>
            IslandArt.State(enabled, active, HudArtwork.PointerPressed(rect));

        internal static void Command(Rect rect, string title, string glyph, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect visual = IslandMotion.Animate(rect, ArtSurface.StationCommand, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.StationCommand, state);
            float diameter = Mathf.Min(visual.height * .59f, visual.width * .2f);
            float pad = Mathf.Min(visual.height * .17f, visual.width * .06f);
            var dial = new Rect(visual.x + pad, visual.center.y - diameter / 2f, diameter, diameter);

            Color color = IslandArt.Foreground(ArtSurface.StationCommand, state);
            bool showIcon = visual.width > visual.height * 2.6f || title.Length < 7;
            if (showIcon) IslandArt.DrawStationIcon(dial, glyph, color);
            Rect label = Rect.MinMaxRect((showIcon ? dial.xMax : visual.x) + pad, visual.y, visual.xMax - pad, visual.yMax);
            GameplayHud.Label(label, title, visual.height * .32f, color, emphasis: state != ArtState.Disabled);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Dial(Rect rect, string glyph, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            float size = Mathf.Min(rect.width, rect.height);
            Rect circle = new Rect(rect.center - Vector2.one * size / 2f, Vector2.one * size);
            circle = IslandMotion.Animate(circle, ArtSurface.StationDial, state, out float flash);
            IslandArt.DrawStill(circle, ArtSurface.StationDial, state);
            IslandArt.DrawStationIcon(IslandMotion.Scale(circle, .50f), glyph, IslandArt.Foreground(ArtSurface.StationDial, state));
            IslandArt.FeedbackSheen(circle, flash);
        }

        internal static void Heading(Rect rect, string title, string glyph, Color color)
        {
            float size = Mathf.Min(rect.height * .56f, rect.width * .14f);
            float pad = rect.height * .18f;
            var icon = new Rect(rect.x + pad, rect.center.y - size / 2f, size, size);
            IslandArt.DrawStationIcon(icon, glyph, color);
            GameplayHud.Label(Rect.MinMaxRect(icon.xMax + pad, rect.y, rect.xMax - pad, rect.yMax),
                title, rect.height * .465f, color == IslandTheme.Accent ? IslandTheme.TextColor : color, TextAnchor.MiddleLeft, true);
        }

        internal static void Capacity(Rect rect, int occupied, int capacity)
        {
            IslandArt.DrawStill(rect, ArtSurface.StationPanel);
            GameplayHud.Label(Region(rect, .04f, .02f, .92f, .55f), $"{occupied} / {capacity}",
                rect.height * .52f, occupied >= capacity ? CraftArtwork.Missing : IslandTheme.TextColor, emphasis: true);
            Progress(Region(rect, .08f, .70f, .84f, .20f), (float)occupied / Mathf.Max(1, capacity),
                occupied >= capacity, false, 0f);
        }

        internal static Rect FurnaceBay(Rect rect, int role, ArtState state)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.StationCard, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.StationCard, state);
            Rect header = Region(rect, .06f, .035f, .88f, .22f);
            float size = Mathf.Min(header.width * .18f, header.height * .88f);
            Color color = role < 2 ? IslandTheme.Accent : CraftArtwork.Ready;
            IslandArt.DrawStationIcon(new Rect(header.x, header.center.y - size * .5f, size, size), RoleGlyphs[role], color);
            header.xMin += size + header.height * .15f;
            GameplayHud.Label(header, RoleNames[role], header.height * .8f, color, emphasis: true);
            IslandArt.FeedbackSheen(rect, flash);
            return Region(rect, .07f, .28f, .86f, .68f);
        }

        internal static void ResearchCard(Rect rect, Texture2D texture, string branch, string title,
            string description, string status, bool learned, bool available, ArtState state)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.StationCard, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.StationCard, state);
            bool wide=rect.width>rect.height*1.52f;
            Rect header=wide ? Region(rect,.32f,.06f,.65f,.20f) : Region(rect,.05f,.045f,.90f,.13f);
            GameplayHud.Label(header, branch, header.height*.80f, IslandTheme.Accent, emphasis:true);
            Rect picture = wide ? Region(rect,.025f,.115f,.28f,.77f) : Region(rect,.16f,.20f,.68f,.44f);
            if (texture) GUI.DrawTexture(picture, texture, ScaleMode.ScaleToFit, true);
            else GameplayHud.WrappedLabel(picture, description, rect.height * .09f);
            Rect text=wide ? Region(rect,.31f,.276f,.67f,.315f) : Region(rect,.04f,.65f,.92f,.15f);
            GameplayHud.WrappedLabel(text,title,text.height*.67f);
            Rect badge=wide ? Region(rect,.32f,.65f,.647f,.27f) : Region(rect,.06f,.83f,.88f,.125f);
            IslandArt.DrawStill(badge, learned || available ? ArtSurface.CraftEnough : ArtSurface.CraftMissing);
            float size = Mathf.Min(badge.height * .72f, badge.width * .16f);
            Color color = learned || available ? CraftArtwork.Ready : CraftArtwork.Missing;
            IslandArt.DrawStationIcon(new Rect(badge.x + size * .28f, badge.center.y - size * .5f, size, size),
                learned ? "learned" : available ? "research" : "locked", color);
            GameplayHud.Label(Rect.MinMaxRect(badge.x + size * 1.55f, badge.y, badge.xMax - size * .2f, badge.yMax),
                status, badge.height * .52f, color, emphasis: true);
            IslandArt.FeedbackSheen(rect, flash);
        }

        internal static void Progress(Rect rect, float fraction, bool blocked, bool flowing, float now)
        {
            IslandArt.DrawStill(rect, ArtSurface.StationTrack);
            Rect fill = Region(rect, .018f, .13f, .964f * Mathf.Clamp01(fraction), .74f);
            if (fill.width <= 0f) return;
            IslandArt.DrawStill(fill, blocked ? ArtSurface.StationBlockedFill : ArtSurface.StationFill);
            if (!flowing || blocked || fraction >= 1f) return;
            var sheen = IslandArt.FeedbackSprite();
            if (!sheen) return;
            float phase = Mathf.Repeat(now / 1.35f, 1f);
            float width = Mathf.Min(fill.width, fill.height * 7f);
            using var fade = new IslandMotion.AlphaScope(.65f * Mathf.Sin(phase * Mathf.PI));
            GUI.DrawTexture(new Rect(fill.x + (fill.width - width) * phase, fill.y, width, fill.height),
                sheen.texture, ScaleMode.StretchToFill, true);
        }

        internal static void Status(Rect rect, string title, float fraction, bool warning, bool flowing, float now)
        {
            IslandArt.DrawStill(rect, ArtSurface.StationPanel);
            GameplayHud.Label(Region(rect, .04f, .03f, .92f, .60f), title, rect.height * .35f,
                warning ? CraftArtwork.Missing : IslandTheme.TextColor, emphasis: true);
            Progress(Region(rect, .04f, .72f, .92f, .19f), fraction, warning, flowing, now);
        }
    }

    // Visual interpolation is tied to the selected furnace and batch.
    internal struct FurnaceProgressMotion
    {
        private object previous;
        private float previousTarget;
        private IslandMotion.Meter meter;

        internal float Sample(object furnace, float target, bool running, float now)
        {
            target = running ? Mathf.Clamp01(target) : 0f;
            if (!object.ReferenceEquals(previous, furnace) || !running || target < previousTarget)
                meter = default;
            previous = furnace;
            previousTarget = target;
            return meter.Sample(target, now, true);
        }
    }
}
