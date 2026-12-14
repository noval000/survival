using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private bool researchOpen;
        private static readonly ResourceKind[] ResearchNodes={ResourceKind.BuildingHammer,ResourceKind.WoodenStorage,ResourceKind.WoodenSpear};
        private static readonly string[] ResearchBranches={"Строительство","Хозяйство","Оружие"};
        private Rect ResearchEntry => new Rect(Screen.width*.34f,Screen.height*.42f,Screen.width*.32f,Screen.height*.08f);
        private Rect ResearchNode(int i)=>new Rect(Screen.width*(.08f+i*.29f),Screen.height*.34f,Screen.width*.26f,Screen.height*.32f);
        private void OpenResearch()
        {
            if(!NearStation(researchStations))return;
            if(!expanded)Toggle();
            craftOpen=false;activeStorage=null;moveFrom=-1;researchOpen=true;
            inventoryMessage="";
        }
        private void ResearchTouch(Vector2 p)
        {
            for(int i=0;i<ResearchNodes.Length;i++)
                if(ResearchNode(i).Contains(p)) { Research(RecipeCatalog.Get(ResearchNodes[i])); return; }
        }
        private void DrawResearch()
        {
            GUI.Label(new Rect(Screen.width*.1f,Screen.height*.12f,Screen.width*.8f,Screen.height*.07f),"ДЕРЕВО ИССЛЕДОВАНИЙ",ItemText);
            GUI.Label(new Rect(Screen.width*.1f,Screen.height*.20f,Screen.width*.8f,Screen.height*.06f),$"Дерево: {Count(ResourceKind.Wood)}     Камень: {Count(ResourceKind.Stone)}",ItemText);
            for(int i=0;i<ResearchNodes.Length;i++)
            {
                var r=ResearchNode(i);
                var kind=ResearchNodes[i];
                bool learned=IsLearned(RecipeCatalog.Get(kind));
                bool affordable=Count(ResourceKind.Wood)>=50&&Count(ResourceKind.Stone)>=25;
                GUI.Label(new Rect(r.x,r.y-Screen.height*.07f,r.width,Screen.height*.06f),ResearchBranches[i],ItemText);
                Tint(r,learned?new Color(.38f,.58f,.34f):affordable?new Color(.65f,.45f,.25f):new Color(.32f,.36f,.38f));
                Tint(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(.12f,.16f,.18f));
                var art=Art(kind);
                if(art)GUI.DrawTexture(new Rect(r.x,r.y+4,r.width,r.height*.55f),art,ScaleMode.ScaleToFit,true);
                GUI.Label(new Rect(r.x,r.y+r.height*.56f,r.width,r.height*.18f),ItemCatalog.Get(kind).Name,ItemText);
                GUI.Label(new Rect(r.x,r.y+r.height*.75f,r.width,r.height*.23f),learned?"Изучено": "Изучить\n50 дерева · 25 камня",ItemText);
            }
            GUI.Label(new Rect(Screen.width*.1f,Screen.height*.72f,Screen.width*.8f,Screen.height*.1f),inventoryMessage,ItemText);
        }
        private int craftSelection;
        private Rect RecipeTile(int i)=>new Rect(Screen.width*(.06f+(i%5)*.115f),Screen.height*(.25f+(i/5)*.23f),Screen.width*.108f,Screen.height*.21f);
        private Rect CraftAction=>new Rect(Screen.width*.68f,Screen.height*.60f,Screen.width*.26f,Screen.height*.09f);
        private Rect QueueCancel=>new Rect(Screen.width*.78f,Screen.height*.82f,Screen.width*.16f,Screen.height*.08f);
        private void CraftGridTouch(Vector2 p)
        {
            for(int i=0;i<CraftCategories.Length;i++)if(CraftCategoryRect(i).Contains(p)){SelectCraftCategory(i);craftSelection=0;return;}
            for(int i=0;i<CraftItems.Length;i++)if(RecipeTile(i).Contains(p)){craftSelection=i;return;}
            if(CraftAction.Contains(p)&&CraftItems.Length>0)
            {
                var recipe=RecipeCatalog.Get(CraftItems[Mathf.Clamp(craftSelection,0,CraftItems.Length-1)]);
                inventoryMessage=!IsLearned(recipe)?"Изучите рецепт за исследовательским столом":Craft(recipe.Output)?"Добавлено в очередь":"Не хватает ресурсов, места в очереди или кузницы";
            }
            if(QueueCancel.Contains(p)&&jobs.Count>0)CancelCraft();
        }
        private void DrawCraftGrid()
        {
            for(int i=0;i<CraftCategories.Length;i++)
            {
                var tab=CraftCategoryRect(i);
                Tint(tab,i==craftCategory?new Color(.65f,.45f,.25f):new Color(.16f,.21f,.23f));
                GUI.Label(tab,CraftCategories[i],ItemText);
            }
            for(int i=0;i<CraftItems.Length;i++)
            {
                var r=RecipeTile(i);var kind=CraftItems[i];
                Tint(r,i==craftSelection?new Color(.75f,.55f,.32f):new Color(.3f,.35f,.37f));
                Tint(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(.13f,.17f,.19f));
                var art=Art(kind);
                if(art)GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.width-6,r.height*.65f),art,ScaleMode.ScaleToFit,true);
                GUI.Label(new Rect(r.x,r.y+r.height*.64f,r.width,r.height*.36f),ItemCatalog.Get(kind).Name+(IsLearned(RecipeCatalog.Get(kind))?"":" · Закрыто"),ItemText);
            }
            if(CraftItems.Length>0)
            {
                var recipe=RecipeCatalog.Get(CraftItems[Mathf.Clamp(craftSelection,0,CraftItems.Length-1)]);
                var panel=new Rect(Screen.width*.66f,Screen.height*.24f,Screen.width*.30f,Screen.height*.48f);
                Tint(panel,new Color(.13f,.17f,.19f));
                GUI.Label(new Rect(panel.x,panel.y,panel.width,panel.height*.23f),ItemCatalog.Get(recipe.Output).Name,ItemText);
                GUI.Label(new Rect(panel.x,panel.y+panel.height*.23f,panel.width,panel.height*.49f),$"Дерево: {Count(ResourceKind.Wood)} / {recipe.Wood}\nКамень: {Count(ResourceKind.Stone)} / {recipe.Stone}\nМеталл: {Count(ResourceKind.Metal)} / {recipe.Metal}\n{recipe.Seconds:F0} сек."+(recipe.Station==CraftStation.Forge?" · Кузница":""),ItemText);
                Tint(CraftAction,IsLearned(recipe)?new Color(.55f,.40f,.24f):new Color(.3f,.33f,.34f));
                GUI.Label(CraftAction,IsLearned(recipe)?"Создать":"Требуется исследование",ItemText);
            }
            GUI.Label(new Rect(Screen.width*.06f,Screen.height*.73f,Screen.width*.88f,Screen.height*.06f),inventoryMessage,ItemText);
            if(jobs.Count>0)
            {
                var r=new Rect(Screen.width*.06f,Screen.height*.82f,Screen.width*.69f,Screen.height*.08f);
                Tint(r,new Color(.13f,.17f,.19f));
                Tint(new Rect(r.x,r.y,r.width*Mathf.Clamp01(1-craftRemaining/jobs.Peek().Seconds),r.height),new Color(.30f,.44f,.29f));
                GUI.Label(r,outputBlocked?"Инвентарь заполнен":$"{ItemCatalog.Get(jobs.Peek().Output).Name} · {craftRemaining:F0} сек. · {jobs.Count}/{QueueLimit}",ItemText);
                GUI.Box(QueueCancel,"Отменить");
            }
        }
    }
}
