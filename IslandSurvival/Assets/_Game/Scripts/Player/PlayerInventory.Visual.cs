using IslandSurvival.UI;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private readonly Dictionary<ResourceKind,Texture2D> itemArt = new Dictionary<ResourceKind,Texture2D>();
        private GUIStyle itemText;
        private float highlightPulse => .85f + .15f * Mathf.Sin(Time.unscaledTime * 5f);
        private Texture2D Art(ResourceKind kind)
        {
            if (!itemArt.TryGetValue(kind,out var texture))
            {
                texture=Resources.Load<Texture2D>("IslandUI/Items/"+ItemCatalog.Get(kind).Id);
                itemArt[kind]=texture;
            }
            return texture;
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
        private void DrawItemTile(Rect rect,ResourceKind kind,int count,int condition,bool occupied,bool highlighted=false,bool moving=false)
        {
            Tint(rect,moving?IslandTheme.Success:highlighted?IslandTheme.Accent*highlightPulse:IslandTheme.Border);
            var inner=new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4);
            Tint(inner,IslandTheme.Surface);
            Tint(new Rect(inner.x,inner.y,inner.width,2),IslandTheme.WithAlpha(IslandTheme.Border,.65f));
            Tint(new Rect(inner.x,inner.yMax-2,inner.width,2),IslandTheme.Overlay);
            if(!occupied)return;
            Tint(new Rect(inner.x+2,inner.y+inner.height*.68f,inner.width-4,inner.height*.30f),IslandTheme.Panel);
            var art=Art(kind);
            var definition=ItemCatalog.Get(kind);
            if(art) GUI.DrawTexture(new Rect(inner.x+3,inner.y+3,inner.width-6,inner.height*.67f),art,ScaleMode.ScaleToFit,true);
            else GUI.Label(new Rect(inner.x,inner.y,inner.width,inner.height*.65f),definition.Name,ItemText);
            GUI.Label(new Rect(inner.x,inner.y+inner.height*.68f,inner.width,inner.height*.28f),IsTool(kind)?condition+"/"+definition.Durability:count.ToString(),ItemText);
            if(IsTool(kind))
            {
                Tint(new Rect(inner.x+3,inner.yMax-4,inner.width-6,3),IslandTheme.SecondaryPressed);
                Tint(new Rect(inner.x+3,inner.yMax-4,(inner.width-6)*Mathf.Clamp01((float)condition/definition.Durability),3),IslandTheme.Success);
            }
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
                var number = new Rect(rect.x + pad, rect.y + pad, rect.width - pad * 2f, rect.height * .19f);
                GameplayHud.Label(number, (i + 1).ToString(), rect.height * .17f,
                    active ? IslandTheme.Accent : IslandTheme.MutedText, TextAnchor.MiddleLeft, true);
                var picture = new Rect(rect.x + pad, number.yMax, rect.width - pad * 2f, rect.height * .48f);
                if (counts[i] <= 0)
                {
                    GameplayHud.Label(picture, "—", rect.height * .26f, IslandTheme.MutedText);
                    continue;
                }
                var definition = ItemCatalog.Get(kinds[i]);
                var art = Art(kinds[i]);
                if (art) GUI.DrawTexture(picture, art, ScaleMode.ScaleToFit, true);
                else GameplayHud.WrappedLabel(picture, definition.Name, rect.height * .19f);
                var amount = new Rect(rect.x + pad, picture.yMax, rect.width - pad * 2f, rect.height * .20f);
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
        private void DrawCraftTile(int row)
        {
            int index=craftPage*2+row;
            var rect=CraftRect(row);
            Tint(rect,IslandTheme.Panel);
            if(index>=CraftItems.Length)return;
            var art=Art(CraftItems[index]);
            float width=art?rect.height*.8f:0;
            if(art) GUI.DrawTexture(new Rect(rect.x+4,rect.y+4,width,rect.height-8),art,ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(rect.x+width+6,rect.y,rect.width-width-10,rect.height),CraftLabel(row),ItemText);
        }
    }
}
