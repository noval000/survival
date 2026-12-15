using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private bool researchOpen;
        private int researchSelection=-1;
        private Rect ResearchConfirm=>ScreenRect(new Rect(Screen.width*.35f,Screen.height*.78f,Screen.width*.30f,Screen.height*.09f));
        private static readonly ResourceKind[] ResearchNodes={ResourceKind.BuildingHammer,ResourceKind.WoodenStorage,ResourceKind.WoodenSpear};
        private static readonly string[] ResearchBranches={"Строительство","Хозяйство","Оружие"};
        private Rect ResearchEntry => ScreenRect(new Rect(Screen.width*.34f,Screen.height*.42f,Screen.width*.32f,Screen.height*.08f));
        private Rect ResearchNode(int i)=>ScreenRect(new Rect(Screen.width*(.08f+i*.29f),Screen.height*.34f,Screen.width*.26f,Screen.height*.32f));
        private void OpenResearch()
        {
            if(!NearStation(researchStations))return;
            if(!expanded)Toggle();
            craftOpen=false;activeStorage=null;moveFrom=-1;researchOpen=true;
            inventoryMessage="";researchSelection=-1;
        }
#if UNITY_EDITOR
        internal void CheckResearchUiSafeArea()
        {
            Rect safe = MobileControls.ToGuiSafeArea(
                Screen.safeArea.width > 0f && Screen.safeArea.height > 0f
                    ? Screen.safeArea : new Rect(0f, 0f, Screen.width, Screen.height), Screen.height);
            void CheckRect(Rect rect, string name)
            {
                if (rect.xMin < safe.xMin || rect.yMin < safe.yMin ||
                    rect.xMax > safe.xMax || rect.yMax > safe.yMax)
                    throw new System.InvalidOperationException("Элемент интерфейса вне safe area: " + name);
            }
            CheckRect(ResearchConfirm, "подтверждение исследования");
            CheckRect(ToggleRect, "кнопка инвентаря");
            CheckRect(CraftToggleRect, "кнопка крафта");
            CheckRect(LockRect, "панель замка");
            CheckRect(LockUpgradeRect, "улучшение замка");
            CheckRect(PickupRect, "подбор предмета");
            CheckRect(PanelRect, "панель инвентаря");
            CheckRect(GrantRect, "панель выдачи песочницы");
            CheckRect(SplitRect, "разделение стека");
            CheckRect(DropRect, "выброс предмета");
            CheckRect(SortRect, "сортировка инвентаря");
            for (int i = 0; i < EquipmentNames.Length; i++) CheckRect(EquipmentRect(i), "экипировка " + i);
            for (int i = 0; i < Capacity; i++) CheckRect(SlotRect(i, i >= HotbarSize), "слот инвентаря " + i);
            CheckRect(QuickStorageTransferRect, "быстрый перенос хранилища");
            CheckRect(StorageUpgradeRect, "улучшение хранилища");
            CheckRect(StoragePageBackRect, "предыдущая страница хранилища");
            CheckRect(StoragePageNextRect, "следующая страница хранилища");
            CheckRect(ContainerNameRect, "имя хранилища");
            CheckRect(ContainerNameSaveRect, "сохранение имени хранилища");
            CheckRect(FurnaceToggleRect, "управление печью");
            for (int i = 0; i < 12; i++) CheckRect(StorageSlotRect(i), "слот хранилища " + i);
            for (int i = 0; i < ResearchNodes.Length; i++) CheckRect(ResearchNode(i), "узел исследования " + i);
            CheckRect(ResearchEntry, "вход в исследования");
            CheckRect(CraftSearchRect, "поиск рецепта");
            CheckRect(CraftAction, "создание рецепта");
            CheckRect(QueueCancel, "отмена задания");
            for (int i = 0; i < 4; i++) CheckRect(QuantityRect(i), "количество рецепта " + i);
            for (int i = 0; i < CraftCategories.Length; i++) CheckRect(CraftCategoryRect(i), "категория " + i);
            for (int i = 0; i < 15; i++) CheckRect(RecipeTile(i), "рецепт " + i);
            for (int i = 0; i < QueueLimit; i++) CheckRect(QueueJobRect(i), "задание очереди " + i);
        }
#endif
        private void ResearchTouch(Vector2 p)
        {
            for(int i=0;i<ResearchNodes.Length;i++)
                if(ResearchNode(i).Contains(p)) { researchSelection=i; return; }
            if(researchSelection>=0 && ResearchConfirm.Contains(p)) Research(RecipeCatalog.Get(ResearchNodes[researchSelection]));
        }
        private void DrawResearch()
        {
            GUI.Label(ScreenRect(new Rect(Screen.width*.1f,Screen.height*.12f,Screen.width*.8f,Screen.height*.07f)),"ДЕРЕВО ИССЛЕДОВАНИЙ",ItemText);
            GUI.Label(ScreenRect(new Rect(Screen.width*.1f,Screen.height*.20f,Screen.width*.8f,Screen.height*.06f)),$"Дерево: {Count(ResourceKind.Wood)}     Камень: {Count(ResourceKind.Stone)}",ItemText);
            for(int i=0;i<ResearchNodes.Length;i++)
            {
                var r=ResearchNode(i);
                var kind=ResearchNodes[i];
                bool learned=IsLearned(RecipeCatalog.Get(kind));
                bool affordable=Count(ResourceKind.Wood)>=50&&Count(ResourceKind.Stone)>=25;
                GUI.Label(ScreenRect(new Rect(r.x,r.y-Screen.height*.07f,r.width,Screen.height*.06f)),ResearchBranches[i],ItemText);
                Tint(r,i==researchSelection?new Color(.85f,.65f,.35f):learned?new Color(.38f,.58f,.34f):affordable?new Color(.65f,.45f,.25f):new Color(.32f,.36f,.38f));
                Tint(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(.12f,.16f,.18f));
                var art=Art(kind);
                if(art)GUI.DrawTexture(ScreenRect(new Rect(r.x,r.y+4,r.width,r.height*.55f)),art,ScaleMode.ScaleToFit,true);
                GUI.Label(ScreenRect(new Rect(r.x,r.y+r.height*.56f,r.width,r.height*.18f)),ItemCatalog.Get(kind).Name,ItemText);
                GUI.Label(ScreenRect(new Rect(r.x,r.y+r.height*.75f,r.width,r.height*.23f)),learned?"Изучено": "Изучить\n50 дерева · 25 камня",ItemText);
            }
            GUI.Label(ScreenRect(new Rect(Screen.width*.1f,Screen.height*.68f,Screen.width*.8f,Screen.height*.08f)),inventoryMessage,ItemText);
            if(researchSelection>=0){Tint(ResearchConfirm,new Color(.55f,.40f,.24f));GUI.Label(ResearchConfirm,IsLearned(RecipeCatalog.Get(ResearchNodes[researchSelection]))?"Уже изучено":"Изучить выбранное",ItemText);}
        }
        private int craftSelection;
        private int craftQuantity=1;
        private Rect QuantityRect(int i)=>ScreenRect(new Rect(Screen.width*(.68f+i*.066f),Screen.height*.51f,Screen.width*.063f,Screen.height*.075f));
        private Rect CraftSearchRect=>ScreenRect(new Rect(Screen.width*.06f,Screen.height*.195f,Screen.width*.52f,Screen.height*.045f));
        private int MaxCraft(CraftRecipe r){if(SandboxNetwork.RequestedMode!=0)return Mathf.Min(QueueLimit,FreeFor(r.Output));if(!IsLearned(r)||(r.Station==CraftStation.Forge&&!CanUseForge))return 0;int n=QueueLimit-jobs.Count;if(r.Wood>0)n=Mathf.Min(n,Count(ResourceKind.Wood)/r.Wood);if(r.Stone>0)n=Mathf.Min(n,Count(ResourceKind.Stone)/r.Stone);if(r.Metal>0)n=Mathf.Min(n,Count(ResourceKind.Metal)/r.Metal);return Mathf.Max(0,n);}
        private Rect RecipeTile(int i)=>ScreenRect(new Rect(Screen.width*(.06f+(i%5)*.115f),Screen.height*(.25f+(i/5)*.23f),Screen.width*.108f,Screen.height*.21f));
        private Rect CraftAction=>ScreenRect(new Rect(Screen.width*.68f,Screen.height*.60f,Screen.width*.26f,Screen.height*.09f));
        private Rect QueueCancel=>ScreenRect(new Rect(Screen.width*.78f,Screen.height*.91f,Screen.width*.16f,Screen.height*.07f));
        private Rect QueueJobRect(int index)=>ScreenRect(new Rect(Screen.width*(.06f+index*.13f),Screen.height*.81f,Screen.width*.115f,Screen.height*.08f));
        private void CraftGridTouch(Vector2 p)
        {
            int visibleJobs = Mathf.Min(QueueLimit, jobs.Count);
            if (selectedCraftRecipe != null)
            {
                selectedCraftJob = -1;
                int current = 0;
                foreach (var queued in jobs)
                {
                    if (ReferenceEquals(queued, selectedCraftRecipe)) { selectedCraftJob = current; break; }
                    current++;
                }
                if (selectedCraftJob < 0) selectedCraftRecipe = null;
            }
            if (selectedCraftRecipe == null && selectedCraftJob >= jobs.Count) selectedCraftJob = -1;
            for (int i = 0; i < visibleJobs; i++)
                if (QueueJobRect(i).Contains(p)) { selectedCraftJob = i; selectedCraftRecipe = jobs.ToArray()[i]; return; }
            for(int i=0;i<CraftCategories.Length;i++)if(CraftCategoryRect(i).Contains(p)){SelectCraftCategory(i);craftSelection=0;craftQuantity=1;return;}
            for(int i=0;i<CraftItems.Length;i++)if(RecipeTile(i).Contains(p)){craftSelection=i;craftQuantity=1;return;}
            if(CraftItems.Length>0){var r=RecipeCatalog.Get(CraftItems[Mathf.Clamp(craftSelection,0,CraftItems.Length-1)]);for(int i=0;i<4;i++)if(QuantityRect(i).Contains(p)){craftQuantity=i==0?Mathf.Max(1,craftQuantity-1):i==2?Mathf.Min(QueueLimit,craftQuantity+1):i==3?Mathf.Max(1,MaxCraft(r)):craftQuantity;return;}}
            if(CraftAction.Contains(p)&&CraftItems.Length>0)
            {
                var recipe=RecipeCatalog.Get(CraftItems[Mathf.Clamp(craftSelection,0,CraftItems.Length-1)]);
                if(!IsLearned(recipe)){inventoryMessage="Изучите рецепт за исследовательским столом";return;}
                if(MaxCraft(recipe)<craftQuantity){inventoryMessage="Не хватает ресурсов, места в очереди или кузницы";return;}
                int added=0;for(int i=0;i<craftQuantity;i++)if(Craft(recipe.Output))added++;inventoryMessage=(SandboxNetwork.RequestedMode!=0?"Создано: ":"Добавлено в очередь: ")+added;
            }
            if(QueueCancel.Contains(p)&&jobs.Count>0)
            {
                bool canceled = selectedCraftJob >= 0 && CancelCraftAt(selectedCraftJob);
                inventoryMessage = canceled ? "Задание отменено" : "Не удалось отменить задание";
                if (canceled) selectedCraftRecipe = null;
            }
        }
        private void DrawCraftGrid()
        {
            for(int i=0;i<CraftCategories.Length;i++)
            {
                var tab=CraftCategoryRect(i);
                Tint(tab,i==craftCategory?new Color(.65f,.45f,.25f):new Color(.16f,.21f,.23f));
                GUI.Label(tab,CraftCategories[i],ItemText);
            }
            GUI.SetNextControlName("CraftRecipeSearch");
            craftSearch=GUI.TextField(CraftSearchRect,craftSearch??"");
            var visibleRecipes=CraftItems;
            if(visibleRecipes.Length==0)
                GUI.Label(ScreenRect(new Rect(Screen.width*.06f,Screen.height*.27f,Screen.width*.52f,Screen.height*.10f)),"Рецепты не найдены",ItemText);
            for(int i=0;i<visibleRecipes.Length;i++)
            {
                var r=RecipeTile(i);var kind=visibleRecipes[i];
                Tint(r,i==craftSelection?new Color(.75f,.55f,.32f):new Color(.3f,.35f,.37f));
                Tint(ScreenRect(new Rect(r.x+2,r.y+2,r.width-4,r.height-4)),new Color(.13f,.17f,.19f));
                var art=Art(kind);
                if(art)GUI.DrawTexture(ScreenRect(new Rect(r.x+3,r.y+3,r.width-6,r.height*.65f)),art,ScaleMode.ScaleToFit,true);
                GUI.Label(ScreenRect(new Rect(r.x,r.y+r.height*.64f,r.width,r.height*.36f)),ItemCatalog.Get(kind).Name+(IsLearned(RecipeCatalog.Get(kind))?"":" · Закрыто"),ItemText);
            }
            if(visibleRecipes.Length>0)
            {
                var recipe=RecipeCatalog.Get(visibleRecipes[Mathf.Clamp(craftSelection,0,visibleRecipes.Length-1)]);
                var panel=ScreenRect(new Rect(Screen.width*.66f,Screen.height*.24f,Screen.width*.30f,Screen.height*.48f));
                Tint(panel,new Color(.13f,.17f,.19f));
                GUI.Label(ScreenRect(new Rect(panel.x,panel.y,panel.width,panel.height*.23f)),ItemCatalog.Get(recipe.Output).Name,ItemText);
                GUI.Label(ScreenRect(new Rect(panel.x,panel.y+panel.height*.23f,panel.width,panel.height*.32f)),$"Дерево: {Count(ResourceKind.Wood)} / {recipe.Wood*craftQuantity}\nКамень: {Count(ResourceKind.Stone)} / {recipe.Stone*craftQuantity}\nМеталл: {Count(ResourceKind.Metal)} / {recipe.Metal*craftQuantity}\n{recipe.Seconds*craftQuantity:F0} сек."+(recipe.Station==CraftStation.Forge?" · Кузница":""),ItemText);
                for(int i=0;i<4;i++){Tint(QuantityRect(i),new Color(.25f,.30f,.32f));GUI.Label(QuantityRect(i),i==0?"−":i==1?craftQuantity.ToString():i==2?"+":"Макс.",ItemText);}
                Tint(CraftAction,IsLearned(recipe)?new Color(.55f,.40f,.24f):new Color(.3f,.33f,.34f));
                GUI.Label(CraftAction,IsLearned(recipe)?"Создать ×"+craftQuantity:"Требуется исследование",ItemText);
            }
            GUI.Label(ScreenRect(new Rect(Screen.width*.06f,Screen.height*.73f,Screen.width*.88f,Screen.height*.06f)),inventoryMessage,ItemText);
            DrawQueueStrip(true);
        }
        private void DrawMenuTab(Rect rect,string label,bool active)
        {
            Tint(rect,active?new Color(.72f,.52f,.30f):new Color(.34f,.39f,.41f));
            Tint(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),new Color(.10f,.14f,.16f,.96f));
            GUI.Label(rect,label,ItemText);
        }
        private void DrawQueueStrip(bool full)
        {
            if(jobs.Count==0)return;
            float w=Screen.width,h=Screen.height;
            float x=full?w*.06f:16f;
            float y=full?h*.81f:ToggleRect.yMax+8;
            float size=full?Mathf.Min(w*.115f,h*.15f):Mathf.Min(w*.05f,h*.085f);
            int i=0;
            foreach(var job in jobs)
            {
                var rect=full?QueueJobRect(i):ScreenRect(new Rect(x+i*(size+4),y,size,size));
                float tileSize=full?Mathf.Min(rect.width,rect.height):size;
                bool selectedJob=full&&i==selectedCraftJob;
                Tint(rect,selectedJob?new Color(.82f,.62f,.34f):i==0?new Color(.72f,.52f,.30f):new Color(.30f,.35f,.37f));
                Tint(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),new Color(.10f,.14f,.16f,.96f));
                var art=Art(job.Output);
                if(art)GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,rect.width-6,tileSize*.62f),art,ScaleMode.ScaleToFit,true);
                else GUI.Label(new Rect(rect.x,rect.y,rect.width,tileSize*.62f),ItemCatalog.Get(job.Output).Name,ItemText);
                float progress=i==0?Mathf.Clamp01(1-craftRemaining/Mathf.Max(.01f,job.Seconds)):0;
                Tint(new Rect(rect.x+3,rect.yMax-6,rect.width-6,3),new Color(.30f,.35f,.37f));
                Tint(new Rect(rect.x+3,rect.yMax-6,(rect.width-6)*progress,3),new Color(.48f,.72f,.38f));
                GUI.Label(new Rect(rect.x,rect.y+tileSize*.62f,rect.width,tileSize*.28f),i==0?(outputBlocked?"Нет места":Mathf.CeilToInt(craftRemaining)+"с"):"Ожид.",ItemText);
                i++;
            }
            if(full)
            {
                DrawMenuTab(QueueCancel,"Отменить",false);
                if(selectedCraftJob>=0&&selectedCraftJob<jobs.Count)
                    GUI.Label(ScreenRect(new Rect(Screen.width*.06f,Screen.height*.91f,Screen.width*.68f,Screen.height*.07f)),"Выбрано: "+ItemCatalog.Get(jobs.ToArray()[selectedCraftJob].Output).Name,ItemText);
            }
        }
    }
}
