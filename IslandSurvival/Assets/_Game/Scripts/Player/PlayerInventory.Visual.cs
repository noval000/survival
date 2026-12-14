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
                if(itemText==null) itemText=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,normal={textColor=new Color(.95f,.93f,.88f)}};
                itemText.fontSize=Mathf.Max(11,Mathf.RoundToInt(Cell*.16f));
                return itemText;
            }
        }
        private void DrawItemTile(Rect rect,ResourceKind kind,int count,int condition,bool occupied,bool highlighted=false,bool moving=false)
        {
            Tint(rect,moving?new Color(.38f,.66f,.42f):highlighted?new Color(.83f,.59f,.30f)*highlightPulse:new Color(.27f,.32f,.34f));
            var inner=new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4);
            Tint(inner,new Color(.145f,.18f,.19f,.98f));
            Tint(new Rect(inner.x,inner.y,inner.width,2),new Color(.35f,.40f,.41f,.65f));
            Tint(new Rect(inner.x,inner.yMax-2,inner.width,2),new Color(.04f,.06f,.07f));
            if(!occupied)return;
            Tint(new Rect(inner.x+2,inner.y+inner.height*.68f,inner.width-4,inner.height*.30f),new Color(.07f,.09f,.10f,.85f));
            var art=Art(kind);
            var definition=ItemCatalog.Get(kind);
            if(art) GUI.DrawTexture(new Rect(inner.x+3,inner.y+3,inner.width-6,inner.height*.67f),art,ScaleMode.ScaleToFit,true);
            else GUI.Label(new Rect(inner.x,inner.y,inner.width,inner.height*.65f),definition.Name,ItemText);
            GUI.Label(new Rect(inner.x,inner.y+inner.height*.68f,inner.width,inner.height*.28f),IsTool(kind)?condition+"/"+definition.Durability:count.ToString(),ItemText);
            if(IsTool(kind))
            {
                Tint(new Rect(inner.x+3,inner.yMax-4,inner.width-6,3),new Color(.25f,.25f,.25f));
                Tint(new Rect(inner.x+3,inner.yMax-4,(inner.width-6)*Mathf.Clamp01((float)condition/definition.Durability),3),new Color(.48f,.72f,.38f));
            }
        }
        private void DrawCraftTile(int row)
        {
            int index=craftPage*2+row;
            var rect=CraftRect(row);
            Tint(rect,new Color(.12f,.15f,.16f,.96f));
            if(index>=CraftItems.Length)return;
            var art=Art(CraftItems[index]);
            float width=art?rect.height*.8f:0;
            if(art) GUI.DrawTexture(new Rect(rect.x+4,rect.y+4,width,rect.height-8),art,ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(rect.x+width+6,rect.y,rect.width-width-10,rect.height),CraftLabel(row),ItemText);
        }
    }
}
