using IslandSurvival.UI;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private readonly GuiWindowMotion inventoryWindow = new GuiWindowMotion();
        private readonly GuiWindowMotion mapWindow = new GuiWindowMotion();
        private readonly GuiFeedbackMotion messageFeedback = new GuiFeedbackMotion();
        private readonly GuiFeedbackMotion errorFeedback = new GuiFeedbackMotion();
        private readonly GuiFeedbackMotion lockFeedback = new GuiFeedbackMotion();
        private CraftProgressMotion craftMeter;
        private static readonly ResourceKind[] FeedbackKinds = (ResourceKind[])System.Enum.GetValues(typeof(ResourceKind));
        private readonly int[] observedAmounts = new int[FeedbackKinds.Length];
        private readonly float[] gainedAt = new float[FeedbackKinds.Length];
        private bool observedInventory;
        private string gainNotice;
        private float gainNoticeAt = float.NegativeInfinity;

        // Sample stable, visible inventory state after Update. Failed operations
        // which restore their arrays never produce a gain animation.
        private void ObserveInventoryFeedback()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!LocalWorldReady || profileConflict)
            {
                observedInventory = false;
                gainNotice = null;
                return;
            }
            int total = 0, distinct = 0;
            ResourceKind latestKind = default;
            float now = Time.unscaledTime;
            for (int i = 0; i < FeedbackKinds.Length; i++)
            {
                int amount = Count(FeedbackKinds[i]);
                int gained = amount - observedAmounts[i];
                observedAmounts[i] = amount;
                if (!observedInventory) gainedAt[i] = float.NegativeInfinity;
                else if (gained > 0)
                {
                    total += gained;
                    distinct++;
                    latestKind = FeedbackKinds[i];
                    gainedAt[i] = now;
                }
            }
            observedInventory = true;
            if (total <= 0) return;
            gainNotice = distinct == 1 ? "+" + total + "  " + ItemCatalog.Get(latestKind).Name :
                "+" + total + "  предметов";
            gainNoticeAt = now;
        }

        private void DrawGainNotice()
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(gainNotice)) return;
            float age = Time.unscaledTime - gainNoticeAt;
            if (age >= 1.65f) return;
            float opacity = Mathf.Min(IslandMotion.Ease(age / IslandMotion.EnterDuration),
                1f - IslandMotion.Ease((age - 1.35f) / .30f));
            var hud = GameplayHudLayout.Current;
            float left = hud.Vitals.xMax + hud.Gap;
            float right = hud.Network.xMin - hud.Gap;
            var rect = new Rect(left, hud.Vitals.y, right - left, hud.Unit * .09f);
            if (rect.width <= 0f) return;
            using var fade = new IslandMotion.AlphaScope(opacity);
            IslandArt.Draw(rect, ArtSurface.Success);
            IslandArt.DrawIcon(new Rect(rect.x + rect.height * .16f, rect.y + rect.height * .19f,
                rect.height * .62f, rect.height * .62f), "check", IslandTheme.TextColor);
            GameplayHud.Label(new Rect(rect.x + rect.height, rect.y, Mathf.Max(0, rect.width - rect.height), rect.height),
                gainNotice, rect.height * .42f, IslandTheme.TextColor, emphasis: true);
        }

        private void DrawGainSheen(Rect rect, ResourceKind kind)
        {
            if (!observedInventory) return;
            int index = System.Array.IndexOf(FeedbackKinds, kind);
            if (index >= 0) IslandArt.FeedbackSheen(rect, IslandMotion.Pulse(Time.unscaledTime - gainedAt[index]));
        }

        private readonly Dictionary<ResourceKind,Texture2D> itemArt = new Dictionary<ResourceKind,Texture2D>();
        private GUIStyle itemText;
        private Texture2D Art(ResourceKind kind)
        {
            if (!itemArt.TryGetValue(kind,out var texture))
            {
                texture=Resources.Load<Texture2D>("IslandUI/Items/"+ItemCatalog.Get(kind).Id);
                itemArt[kind]=texture;
            }
            return texture;
        }
        private Rect DrawInlineItemArt(Rect rect, ResourceKind kind)
        {
            var art = Art(kind);
            if (!art) return rect;
            float width = Mathf.Min(rect.height, rect.width * .28f);
            float pad = width * .06f;
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(rect.x + pad, rect.y + pad, width - 2f * pad, rect.height - 2f * pad),
                    art, ScaleMode.ScaleToFit, true);
            return new Rect(rect.x + width, rect.y, rect.width - width, rect.height);
        }
        private static void Tint(Rect rect,Color color)
        {
            var old=GUI.color; GUI.color=old*color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=old;
        }
        private GUIStyle ItemText
        {
            get
            {
                if(itemText==null) itemText=IslandTheme.CenteredLabel(true);
                itemText.fontSize=Mathf.Max(11,Mathf.RoundToInt(Cell*.16f));
                return itemText;
            }
        }
        private void DrawItemTile(Rect rect, ResourceKind kind, int count, int condition, bool occupied,
            bool highlighted = false, bool moving = false, bool pressed = false, bool gainFeedback = false,
            bool quick = false, bool source = false, bool lifted = false, int number = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            var state = IslandArt.State(true, highlighted || moving, pressed);
            var surface = lifted ? ArtSurface.InventoryLift : quick ? ArtSurface.HudSlot : ArtSurface.InventorySlot;
            float flash = 0f;
            if (!lifted) rect = IslandMotion.Animate(rect, surface, state, out flash);
            IslandArt.DrawStill(rect, surface, state);
            IslandArt.FeedbackSheen(rect, flash);
            if (number > 0)
                GameplayHud.Label(new Rect(rect.x + rect.width * .06f, rect.y + rect.height * .025f,
                    rect.width * .25f, rect.height * .18f), number.ToString(), rect.height * .17f,
                    highlighted ? IslandTheme.Accent : IslandTheme.MutedText, emphasis: true);
            if (!occupied)
            {
                InventoryArtwork.Empty(rect);
                return;
            }
            if (gainFeedback && !source) DrawGainSheen(rect, kind);
            using var shade = new IslandMotion.AlphaScope(source ? .45f : 1f);
            InventoryArtwork.ItemContent(rect, Art(kind), ItemCatalog.Get(kind), count, condition);
        }
        private void DrawGameplayHotbar()
        {
            if (Event.current.type != EventType.Repaint) return;
            var layout = GameplayHudLayout.Current;
            bool mirrored = MirroredHud;
            bool mobile = UsesTouchHud;
            var equipped = layout.EquippedLabel(mirrored, mobile);
            IslandArt.DrawStill(equipped, ArtSurface.HudHint);
            GameplayHud.Label(equipped, Equipped.HasValue ? ItemCatalog.Get(Equipped.Value).Name : "Пустые руки",
                equipped.height * .63f, IslandTheme.TextColor, emphasis: true);
            for (int i = 0; i < HotbarSize; i++)
            {
                Rect rect = layout.QuickSlot(i, mirrored, mobile);
                bool active = i == selected;
                rect = HudArtwork.Slot(rect, IslandArt.State(true, active, mobile && active && HudArtwork.PointerPressed(rect)));
                float pad = rect.height * .075f;
                var number = new Rect(rect.x + pad, rect.y + pad, rect.width - pad * 2f, rect.height * .15f);
                if (!mobile) GameplayHud.Label(number, (i + 1).ToString(), rect.height * .17f,
                    active ? IslandTheme.Accent : IslandTheme.MutedText, TextAnchor.MiddleLeft, true);
                float pictureTop = mobile ? rect.y + pad : number.yMax;
                var picture = new Rect(rect.x + pad, pictureTop, rect.width - pad * 2f, rect.y + rect.height * .745f - pictureTop);
                if (counts[i] <= 0)
                {
                    InventoryArtwork.Empty(rect);
                    continue;
                }
                DrawGainSheen(rect, kinds[i]);
                var definition = ItemCatalog.Get(kinds[i]);
                var art = Art(kinds[i]);
                if (art) GUI.DrawTexture(picture, art, ScaleMode.ScaleToFit, true);
                else GameplayHud.WrappedLabel(picture, definition.Name, rect.height * .19f);
                var amount = new Rect(rect.x + pad, picture.yMax, rect.width - pad * 2f, rect.height * .17f);
                bool tool = IsTool(kinds[i]);
                InventoryArtwork.Amount(new Rect(amount.x + amount.width * .25f, amount.y, amount.width * .75f, amount.height),
                    tool ? durability[i] + "/" + definition.Durability : "×" + counts[i], rect.height * .18f);
                if (tool)
                {
                    var wear = new Rect(rect.x + pad, rect.yMax - pad, rect.width - pad * 2f, rect.height * .04f);
                    float fraction = Mathf.Clamp01((float)durability[i] / definition.Durability);
                    HudArtwork.Progress(wear, fraction, fraction <= .25f ? ArtSurface.HudHealth : ArtSurface.HudEnergy);
                }
            }
        }
    }
}
