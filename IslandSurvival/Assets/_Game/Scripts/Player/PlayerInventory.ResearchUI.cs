using IslandSurvival.UI;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private Rect ResearchSafeArea
        {
            get
            {
                var screenSafeArea = Screen.safeArea.width > 0f && Screen.safeArea.height > 0f
                    ? Screen.safeArea : new Rect(0f, 0f, Screen.width, Screen.height);
                return MobileControls.ToGuiSafeArea(screenSafeArea, Screen.height);
            }
        }
        private Rect ResearchSafeRect(float x, float y, float width, float height)
        {
            var area = ResearchSafeArea;
            return MobileControls.FitRectToArea(new Rect(area.xMin + area.width * x,
                area.yMin + area.height * y, area.width * width, area.height * height), area);
        }
        private bool researchOpen;
        private int researchSelection=-1;
        private Rect ResearchTitle=>ResearchSafeRect(.08f,.04f,.84f,.07f);
        private Rect ResearchResources=>ResearchSafeRect(.08f,.12f,.84f,.06f);
        private Rect ResearchStatus=>ResearchSafeRect(.08f,.80f,.84f,.07f);
        private Rect ResearchConfirm=>ResearchSafeRect(.30f,.89f,.40f,.08f);
        private static readonly ResourceKind[] ResearchNodes={ResourceKind.BuildingHammer,ResourceKind.WoodenStorage,ResourceKind.WoodenSpear};
        private static readonly string[] ResearchBranches={"Строительство","Хозяйство","Оружие"};
        private Rect ResearchEntry => ResearchSafeRect(.34f,.42f,.32f,.08f);
        private Rect ResearchNode(int i)=>ResearchSafeRect(.06f+i*.30f,.34f,.27f,.32f);
        private Rect ResearchBranch(int i)
        {
            var node = ResearchNode(i);
            return MobileControls.FitRectToArea(new Rect(node.x, node.y - ResearchSafeArea.height * .075f,
                node.width, ResearchSafeArea.height * .065f), ResearchSafeArea);
        }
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
            void CheckLayout(Rect safe, System.Func<float, float, float, float, Rect> layout)
            {
                void CheckRect(Rect rect, string name)
                {
                    if (rect.width < 0f || rect.height < 0f || rect.xMin < safe.xMin - .01f || rect.yMin < safe.yMin - .01f ||
                        rect.xMax > safe.xMax + .01f || rect.yMax > safe.yMax + .01f)
                        throw new System.InvalidOperationException("Элемент интерфейса вне safe area: " + name);
                }
                Rect R(float x, float y, float width, float height) => MobileControls.FitRectToArea(
                    new Rect(safe.xMin + safe.width * x, safe.yMin + safe.height * y,
                        safe.width * width, safe.height * height), safe);
                CheckRect(layout(0f, 0f, 0f, 0f), "safe area");
                CheckRect(R(.08f,.04f,.84f,.07f), "заголовок исследований");
                CheckRect(R(.08f,.12f,.84f,.06f), "запасы исследования");
                CheckRect(R(.08f,.80f,.84f,.07f), "статус исследования");
                CheckRect(R(.30f,.89f,.40f,.08f), "подтверждение исследования");
                for (int i=0;i<ResearchNodes.Length;i++)
                {
                    var node=R(.06f+i*.30f,.34f,.27f,.32f);
                    CheckRect(node,"узел исследования "+i);
                    CheckRect(MobileControls.FitRectToArea(new Rect(node.x,node.y-safe.height*.075f,
                        node.width,safe.height*.065f),safe),"ветвь исследования "+i);
                    CheckRect(R(.06f+i*.30f,.34f,.27f,.32f),"область касания исследования "+i);
                }
                CheckRect(R(.34f,.42f,.32f,.08f), "вход в исследования");
                CheckRect(R(.06f,.195f,.52f,.055f), "поиск рецепта");
                CheckRect(R(.68f,.60f,.26f,.09f), "создание рецепта");
                CheckRect(R(.06f,.73f,.88f,.06f), "статус крафта");
                CheckRect(R(.66f,.24f,.30f,.48f), "подробности рецепта");
                CheckRect(R(.78f,.91f,.16f,.07f), "отмена задания");
                for (int i=0;i<4;i++) CheckRect(R(.68f+i*.066f,.51f,.063f,.075f), "количество рецепта "+i);
                for (int i=0;i<CraftCategories.Length;i++) CheckRect(R(.08f+i*.14f,.11f,.135f,.075f), "категория крафта "+i);
                for (int i=0;i<15;i++)
                {
                    var tile=R(.06f+(i%5)*.115f,.25f+(i/5)*.23f,.108f,.21f);
                    CheckRect(tile,"рецепт "+i);
                    var art=new Rect(tile.x+3,tile.y+3,Mathf.Max(0f,tile.width-6),tile.height*.65f);
                    CheckRect(art,"изображение рецепта "+i);
                    if (art.xMin < tile.xMin || art.yMin < tile.yMin || art.xMax > tile.xMax || art.yMax > tile.yMax)
                        throw new System.InvalidOperationException("Изображение выходит за карточку рецепта " + i);
                }
                int visibleQueue=Mathf.Max(1,Mathf.Min(QueueLimit,Mathf.FloorToInt(safe.width/Mathf.Max(1f,safe.height*.09f))));
                float gap=safe.width*.008f;
                float size=Mathf.Min(safe.height*.08f,(safe.width-gap*(visibleQueue-1))/visibleQueue);
                float total=visibleQueue*size+gap*(visibleQueue-1);
                float start=safe.center.x-total*.5f;
                for(int i=0;i<visibleQueue;i++)
                    CheckRect(MobileControls.FitRectToArea(new Rect(start+i*(size+gap),safe.yMin+safe.height*.81f,size,safe.height*.08f),safe),"задание очереди "+i);
            }
            var safe = ResearchSafeArea;
            CheckLayout(safe, (x,y,w,h) => new Rect(safe.xMin,safe.yMin,safe.width,safe.height));
            var compactScreenSafeArea = new Rect(40f, 70f, 640f, 900f);
            var compactSafe = MobileControls.ToGuiSafeArea(compactScreenSafeArea, 1080f);
            var compactTile = MobileControls.FitRectToArea(new Rect(compactSafe.xMin + compactSafe.width * .06f,
                compactSafe.yMin + compactSafe.height * .71f, compactSafe.width * .108f,
                compactSafe.height * .21f), compactSafe);
            if (compactTile.xMin < compactSafe.xMin || compactTile.yMin < compactSafe.yMin ||
                compactTile.xMax > compactSafe.xMax || compactTile.yMax > compactSafe.yMax)
                throw new System.InvalidOperationException("Компактная safe area обрезает карточку крафта");
            void CheckRect(Rect rect, string name)
            {
                if (rect.xMin < safe.xMin || rect.yMin < safe.yMin || rect.xMax > safe.xMax || rect.yMax > safe.yMax)
                    throw new System.InvalidOperationException("Элемент интерфейса вне safe area: " + name);
            }
            CheckRect(ResearchConfirm, "подтверждение исследования");
            CheckRect(ResearchTitle, "заголовок исследований");
            CheckRect(ResearchResources, "запасы исследования");
            CheckRect(ResearchStatus, "статус исследования");
            CheckRect(ToggleRect, "кнопка инвентаря");
            CheckRect(CraftToggleRect, "кнопка крафта");
            CheckRect(LockRect, "панель замка");
            CheckRect(LockUpgradeRect, "улучшение замка");
            CheckRect(PickupRect, "подбор предмета");
            CheckRect(InventoryPanel.Pack, "панель инвентаря");
            CheckRect(InventoryPanel.Side, "панель выдачи песочницы");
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
            for (int i = 0; i < ResearchNodes.Length; i++)
            {
                CheckRect(ResearchNode(i), "узел исследования " + i);
                CheckRect(ResearchBranch(i), "ветвь исследования " + i);
            }
            CheckRect(ResearchEntry, "вход в исследования");
            CheckRect(CraftSearchRect, "поиск рецепта");
            CheckRect(CraftAction, "создание рецепта");
            CheckRect(CraftStatus, "статус крафта");
            CheckRect(CraftDetailPanel, "подробности рецепта");
            CheckRect(QueueCancel, "отмена задания");
            for (int i = 0; i < 4; i++) CheckRect(QuantityRect(i), "количество рецепта " + i);
            for (int i = 0; i < CraftCategories.Length; i++) CheckRect(CraftCategoryRect(i), "категория " + i);
            for (int i = 0; i < 15; i++) CheckRect(RecipeTile(i), "рецепт " + i);
            int visibleQueue=Mathf.Max(1,Mathf.Min(QueueLimit,Mathf.FloorToInt(safe.width/Mathf.Max(1f,safe.height*.09f))));
            for (int i = 0; i < visibleQueue; i++) CheckRect(QueueJobRect(i), "задание очереди " + i);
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
            GUI.Label(ResearchTitle,"ДЕРЕВО ИССЛЕДОВАНИЙ",ItemText);
            GUI.Label(ResearchResources,$"Дерево: {Count(ResourceKind.Wood)}     Камень: {Count(ResourceKind.Stone)}",ItemText);
            for(int i=0;i<ResearchNodes.Length;i++)
            {
                var r=ResearchNode(i);
                var kind=ResearchNodes[i];
                bool learned=IsLearned(RecipeCatalog.Get(kind));
                bool affordable=Count(ResourceKind.Wood)>=50&&Count(ResourceKind.Stone)>=25;
                GUI.Label(ResearchBranch(i),ResearchBranches[i],ItemText);
                Tint(r,i==researchSelection?IslandTheme.Accent:learned?IslandTheme.Success:affordable?IslandTheme.Primary:IslandTheme.Border);
                Tint(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),IslandTheme.Surface);
                var art=Art(kind);
                if(art)GUI.DrawTexture(ScreenRect(new Rect(r.x,r.y+4,r.width,r.height*.55f)),art,ScaleMode.ScaleToFit,true);
                GUI.Label(ScreenRect(new Rect(r.x,r.y+r.height*.56f,r.width,r.height*.18f)),ItemCatalog.Get(kind).Name,ItemText);
                GUI.Label(ScreenRect(new Rect(r.x,r.y+r.height*.75f,r.width,r.height*.23f)),learned?"Изучено": "Изучить\n50 дерева · 25 камня",ItemText);
            }
            GUI.Label(ResearchStatus,inventoryMessage,ItemText);
            if(researchSelection>=0)
            {
                bool learned=IsLearned(RecipeCatalog.Get(ResearchNodes[researchSelection]));
                Tint(ResearchConfirm,learned?IslandTheme.Disabled:IslandTheme.Primary);
                GUI.Label(ResearchConfirm,learned?"Уже изучено":"Изучить выбранное",ItemText);
            }
        }
        private int craftSelection;
        private int craftQuantity=1;
        private Rect QuantityRect(int i)=>ResearchSafeRect(.68f+i*.066f,.51f,.063f,.075f);
        private Rect CraftSearchRect=>ResearchSafeRect(.06f,.195f,.52f,.055f);
        private int MaxCraft(CraftRecipe r){if(SandboxNetwork.RequestedMode!=0)return Mathf.Min(QueueLimit,FreeFor(r.Output));if(!IsLearned(r)||(r.Station==CraftStation.Forge&&!CanUseForge))return 0;int n=QueueLimit-jobs.Count;if(r.Wood>0)n=Mathf.Min(n,Count(ResourceKind.Wood)/r.Wood);if(r.Stone>0)n=Mathf.Min(n,Count(ResourceKind.Stone)/r.Stone);if(r.Metal>0)n=Mathf.Min(n,Count(ResourceKind.Metal)/r.Metal);return Mathf.Max(0,n);}
        private Rect RecipeTile(int i)=>ResearchSafeRect(.06f+(i%5)*.115f,.25f+(i/5)*.23f,.108f,.21f);
        private Rect CraftAction=>ResearchSafeRect(.68f,.60f,.26f,.09f);
        private Rect CraftStatus=>ResearchSafeRect(.06f,.73f,.88f,.06f);
        private Rect CraftDetailPanel=>ResearchSafeRect(.66f,.24f,.30f,.48f);
        private Rect QueueCancel=>ResearchSafeRect(.78f,.91f,.16f,.07f);
        private Rect QueueJobRect(int index)
        {
            var area=ResearchSafeArea;
            int visible=Mathf.Max(1,Mathf.Min(QueueLimit,Mathf.FloorToInt(area.width/Mathf.Max(1f,area.height*.09f))));
            float gap=area.width*.008f;
            float size=Mathf.Min(area.height*.08f,(area.width-gap*(visible-1))/visible);
            float total=visible*size+gap*(visible-1);
            float start=area.center.x-total*.5f;
            return MobileControls.FitRectToArea(new Rect(start+index*(size+gap),area.yMin+area.height*.81f,size,area.height*.08f),area);
        }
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
            int visibleQueue=Mathf.Max(1,Mathf.Min(QueueLimit,Mathf.FloorToInt(ResearchSafeArea.width/Mathf.Max(1f,ResearchSafeArea.height*.09f))));
            int visibleQueueJobs=Mathf.Min(visibleJobs,visibleQueue);
            if(selectedCraftJob>=visibleQueueJobs) selectedCraftJob=-1;
            for (int i = 0; i < visibleQueueJobs; i++)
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
                Tint(tab,i==craftCategory?IslandTheme.Primary:IslandTheme.Secondary);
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
                Tint(r,i==craftSelection?IslandTheme.Accent:IslandTheme.Border);
                Tint(ScreenRect(new Rect(r.x+2,r.y+2,r.width-4,r.height-4)),IslandTheme.Surface);
                var art=Art(kind);
                if(art)GUI.DrawTexture(ScreenRect(new Rect(r.x+3,r.y+3,r.width-6,r.height*.65f)),art,ScaleMode.ScaleToFit,true);
                GUI.Label(ScreenRect(new Rect(r.x,r.y+r.height*.64f,r.width,r.height*.36f)),ItemCatalog.Get(kind).Name+(IsLearned(RecipeCatalog.Get(kind))?"":" · Закрыто"),ItemText);
            }
            if(visibleRecipes.Length>0)
            {
                var recipe=RecipeCatalog.Get(visibleRecipes[Mathf.Clamp(craftSelection,0,visibleRecipes.Length-1)]);
                var panel=CraftDetailPanel;
                Tint(panel,IslandTheme.Surface);
                GUI.Label(ScreenRect(new Rect(panel.x,panel.y,panel.width,panel.height*.23f)),ItemCatalog.Get(recipe.Output).Name,ItemText);
                GUI.Label(ScreenRect(new Rect(panel.x,panel.y+panel.height*.23f,panel.width,panel.height*.32f)),$"Дерево: {Count(ResourceKind.Wood)} / {recipe.Wood*craftQuantity}\nКамень: {Count(ResourceKind.Stone)} / {recipe.Stone*craftQuantity}\nМеталл: {Count(ResourceKind.Metal)} / {recipe.Metal*craftQuantity}\n{recipe.Seconds*craftQuantity:F0} сек."+(recipe.Station==CraftStation.Forge?" · Кузница":""),ItemText);
                for(int i=0;i<4;i++){Tint(QuantityRect(i),IslandTheme.Secondary);GUI.Label(QuantityRect(i),i==0?"−":i==1?craftQuantity.ToString():i==2?"+":"Макс.",ItemText);}
                Tint(CraftAction,IsLearned(recipe)?IslandTheme.Primary:IslandTheme.Disabled);
                GUI.Label(CraftAction,IsLearned(recipe)?"Создать ×"+craftQuantity:"Требуется исследование",ItemText);
            }
            GUI.Label(CraftStatus,inventoryMessage,ItemText);
            DrawQueueStrip(true);
        }
        private void DrawMenuTab(Rect rect,string label,bool active)
        {
            Tint(rect,active?IslandTheme.Accent:IslandTheme.Border);
            Tint(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),IslandTheme.Panel);
            GUI.Label(rect,label,ItemText);
        }
        private void DrawQueueStrip(bool full)
        {
            if(jobs.Count==0)return;
            if (!full)
            {
                if (Event.current.type != EventType.Repaint) return;
                var job = jobs.Peek();
                Rect rect = GameplayHudLayout.Current.CompactVitals(MirroredHud, UsesTouchHud);
                GameplayHud.Panel(rect);
                string status = outputBlocked ? "Нет места" : Mathf.CeilToInt(craftRemaining) + " с";
                GameplayHud.Label(rect, $"Крафт: {ItemCatalog.Get(job.Output).Name} • {status} • {jobs.Count} из {QueueLimit}",
                    rect.height * .6f, IslandTheme.TextColor);
                float progress = Mathf.Clamp01(1f - craftRemaining / Mathf.Max(.01f, job.Seconds));
                GameplayHud.Fill(new Rect(rect.x, rect.yMax - rect.height * .08f, rect.width * progress, rect.height * .08f), IslandTheme.Success);
                return;
            }
            int i=0;
            foreach(var job in jobs)
            {
                if(i>=Mathf.Min(QueueLimit,Mathf.FloorToInt(ResearchSafeArea.width/Mathf.Max(1f,ResearchSafeArea.height*.09f))))break;
                var rect=QueueJobRect(i);
                float tileSize=Mathf.Min(rect.width,rect.height);
                bool selectedJob=i==selectedCraftJob;
                Tint(rect,selectedJob?IslandTheme.Accent:i==0?IslandTheme.PrimaryHighlight:IslandTheme.Border);
                Tint(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),IslandTheme.Panel);
                var art=Art(job.Output);
                if(art)GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,rect.width-6,tileSize*.62f),art,ScaleMode.ScaleToFit,true);
                else GUI.Label(new Rect(rect.x,rect.y,rect.width,tileSize*.62f),ItemCatalog.Get(job.Output).Name,ItemText);
                float progress=i==0?Mathf.Clamp01(1-craftRemaining/Mathf.Max(.01f,job.Seconds)):0;
                Tint(new Rect(rect.x+3,rect.yMax-6,rect.width-6,3),IslandTheme.Border);
                Tint(new Rect(rect.x+3,rect.yMax-6,(rect.width-6)*progress,3),IslandTheme.Success);
                GUI.Label(new Rect(rect.x,rect.y+tileSize*.62f,rect.width,tileSize*.28f),i==0?(outputBlocked?"Нет места":Mathf.CeilToInt(craftRemaining)+"с"):"Ожид.",ItemText);
                i++;
            }
            DrawMenuTab(QueueCancel,"Отменить",false);
            if(selectedCraftJob>=0&&selectedCraftJob<jobs.Count)
                GUI.Label(ScreenRect(new Rect(Screen.width*.06f,Screen.height*.91f,Screen.width*.68f,Screen.height*.07f)),"Выбрано: "+ItemCatalog.Get(jobs.ToArray()[selectedCraftJob].Output).Name,ItemText);
        }
    }
}
