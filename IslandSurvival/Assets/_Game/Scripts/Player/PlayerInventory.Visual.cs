using IslandSurvival.UI;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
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
            var old=GUI.color; GUI.color=color;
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
        private void DrawItemTile(Rect rect, ResourceKind kind, int count, int condition, bool occupied, bool highlighted = false, bool moving = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            GameplayHud.Panel(rect, highlighted || moving);
            float pad = rect.height * .065f;
            if (!occupied)
            {
                GameplayHud.Label(rect, "—", rect.height * .23f, IslandTheme.MutedText);
                return;
            }
            var definition = ItemCatalog.Get(kind);
            var art = Art(kind);
            var picture = new Rect(rect.x + pad, rect.y + rect.height * .055f, rect.width - 2f * pad, rect.height * .65f);
            if (art) GUI.DrawTexture(picture, art, ScaleMode.ScaleToFit, true);
            else GameplayHud.WrappedLabel(picture, definition.Name, rect.height * .21f);
            bool tool = IsTool(kind);
            var amount = new Rect(rect.x + pad, rect.y + rect.height * .72f, rect.width - 2f * pad, rect.height * .21f);
            GameplayHud.Label(amount, tool ? condition + "/" + definition.Durability : "×" + count,
                rect.height * .21f, IslandTheme.TextColor, TextAnchor.MiddleRight, emphasis: true);
            if (tool)
            {
                var wear = new Rect(amount.x, rect.yMax - pad, amount.width, rect.height * .045f);
                float fraction = Mathf.Clamp01((float)condition / definition.Durability);
                GameplayHud.Fill(wear, IslandTheme.SecondaryPressed);
                wear.width *= fraction;
                GameplayHud.Fill(wear, fraction <= .25f ? IslandTheme.Health : IslandTheme.Success);
            }
            if (moving) GameplayHud.Fill(new Rect(rect.x, rect.y, rect.width, Mathf.Max(1f, rect.height * .045f)), IslandTheme.Success);
        }
        private void DrawGameplayHotbar()
        {
            if (Event.current.type != EventType.Repaint) return;
            var layout = GameplayHudLayout.Current;
            bool mirrored = MirroredHud;
            bool mobile = UsesTouchHud;
            var equipped = layout.EquippedLabel(mirrored, mobile);
            GameplayHud.Panel(equipped);
            GameplayHud.Label(equipped, Equipped.HasValue ? ItemCatalog.Get(Equipped.Value).Name : "Пустые руки",
                equipped.height * .63f, IslandTheme.TextColor, emphasis: true);
            for (int i = 0; i < HotbarSize; i++)
            {
                Rect rect = layout.QuickSlot(i, mirrored, mobile);
                bool active = i == selected;
                GameplayHud.Panel(rect, active);
                float pad = rect.height * .075f;
                var number = new Rect(rect.x + pad, rect.y + pad, rect.width - pad * 2f, rect.height * .15f);
                if (!mobile) GameplayHud.Label(number, (i + 1).ToString(), rect.height * .17f,
                    active ? IslandTheme.Accent : IslandTheme.MutedText, TextAnchor.MiddleLeft, true);
                float pictureTop = mobile ? rect.y + pad : number.yMax;
                var picture = new Rect(rect.x + pad, pictureTop, rect.width - pad * 2f, rect.y + rect.height * .745f - pictureTop);
                if (counts[i] <= 0)
                {
                    GameplayHud.Label(picture, "—", rect.height * .26f, IslandTheme.MutedText);
                    continue;
                }
                var definition = ItemCatalog.Get(kinds[i]);
                var art = Art(kinds[i]);
                if (art) GUI.DrawTexture(picture, art, ScaleMode.ScaleToFit, true);
                else GameplayHud.WrappedLabel(picture, definition.Name, rect.height * .19f);
                var amount = new Rect(rect.x + pad, picture.yMax, rect.width - pad * 2f, rect.height * .17f);
                bool tool = IsTool(kinds[i]);
                GameplayHud.Label(amount, tool ? durability[i] + "/" + definition.Durability : "×" + counts[i],
                    rect.height * .18f, IslandTheme.TextColor, TextAnchor.MiddleRight, true);
                if (tool)
                {
                    var wear = new Rect(rect.x + pad, rect.yMax - pad, rect.width - pad * 2f, rect.height * .04f);
                    float fraction = Mathf.Clamp01((float)durability[i] / definition.Durability);
                    GameplayHud.Fill(wear, IslandTheme.SecondaryPressed);
                    wear.width *= fraction;
                    GameplayHud.Fill(wear, fraction <= .25f ? IslandTheme.Health : IslandTheme.Success);
                }
            }
        }
    }
}
