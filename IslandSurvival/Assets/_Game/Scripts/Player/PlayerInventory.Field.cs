using System.Collections.Generic;
using IslandSurvival.UI;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        private List<FieldRecord> fieldRecords = new List<FieldRecord>();
        private readonly Collider[] dropHits = new Collider[48];
        private float fieldFeedbackUntil;
        private string fieldFeedback;
        private Camera fieldCamera;
        private Transform Eye
        {
            get
            {
                if (!fieldCamera) fieldCamera = GetComponentInChildren<Camera>();
                return fieldCamera ? fieldCamera.transform : transform;
            }
        }

        internal FieldRecord RecordFor(string id)
        {
            foreach (var record in fieldRecords)
                if (record != null && record.id == id) return record;
            var fresh = new FieldRecord { id = id };
            fieldRecords.Add(fresh);
            return fresh;
        }

        internal bool SaveField(params LootEntry[] entries)
        {
            if (SandboxNetwork.RequestedMode != 0 || !LocalWorldReady) return false;
            var oldKinds = (ResourceKind[])kinds.Clone();
            var oldCounts = (int[])counts.Clone();
            var oldWear = (int[])durability.Clone();
            bool saved = false;
            string result = "";
            try
            {
                foreach (var entry in entries)
                {
                    if (Add(entry.Kind, entry.Count) != entry.Count)
                    {
                        result = "Недостаточно места в рюкзаке";
                        return false;
                    }
                    if (result.Length > 0) result += "  •  ";
                    result += ItemCatalog.Get(entry.Kind).Name + " ×" + entry.Count;
                }
                saved = PersistInventory();
                if (!saved) result = "Не удалось сохранить добычу";
                return saved;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                result = "Не удалось сохранить добычу";
                return false;
            }
            finally
            {
                if (!saved)
                {
                    oldKinds.CopyTo(kinds,0); oldCounts.CopyTo(counts,0); oldWear.CopyTo(durability,0);
                }
                if (result.Length > 0)
                {
                    fieldFeedback = result;
                    fieldFeedbackUntil = Time.unscaledTime+2.6f;
                }
            }
        }

        // Targeted stack first. Ground stacks can also be taken without aiming at a 25 cm collider.
        private DroppedItem FindDropped()
        {
            var eye = Eye;
            if (Physics.Raycast(eye.position,eye.forward,out var hit,3.2f,~0,QueryTriggerInteraction.Ignore))
            {
                var direct = hit.collider.GetComponentInParent<DroppedItem>();
                if (direct && !direct.Expired && direct.Count>0) return direct;
            }
            int n = Physics.OverlapSphereNonAlloc(transform.position,2.65f,dropHits,~0,QueryTriggerInteraction.Ignore);
            DroppedItem nearest = null;
            float best = 3.35f*3.35f;
            for (int i=0; i<n; i++)
            {
                if (!dropHits[i].TryGetComponent<DroppedItem>(out var item) || item.Expired || item.Count<=0) continue;
                var d = item.transform.position - eye.position;
                if (d.sqrMagnitude >= best || Vector3.Dot(d.normalized,eye.forward)<-.25f) continue;
                if (Physics.Raycast(eye.position,d.normalized,out var obstruction,d.magnitude,~0,
                    QueryTriggerInteraction.Ignore) && obstruction.collider != dropHits[i]) continue;
                best = d.sqrMagnitude; nearest = item;
            }
            return nearest;
        }

        private Rect FieldAction(int slot)
        {
            Rect r = GameplayHudLayout.Current.Safe;
            var builder = GetComponent<HouseBuilder>();
            bool lockVisible = pickingTarget || Time.unscaledTime < lockNoticeUntil ||
                (builder && !builder.Active && AccessTarget(builder,out _,out _));
            if (!lockVisible)
            {
                // Compact the stack around a fixed thumb target. The interaction
                // handlers and repaint both use these same safe-area coordinates.
                bool station = slot == 0 && (NearStation(researchStations) || NearStation(forgeStations));
                int row = slot == 0 && !station ? 1 : slot;
                float y = row < 0 ? .216f : .303f + row * .096f;
                return new Rect(r.x + r.width * .79f, r.y + r.height * y,
                    r.width * .198f, r.height * (row < 0 ? .078f : .09f));
            }
            // Preserve a clear sight line while a lock panel is open. Leave room for
            // the storage shortcut in the bottom row and for placement controls above.
            Rect Row(float y, float x=.61f, float w=.174f) =>
                new Rect(r.x+r.width*x, r.y+r.height*y, r.width*w, r.height*.069f);
            if (slot < 0) return Row(.609f);
            if (slot == 0) return Row(.438f);
            if (slot == 1) return Row(.365f);
            return Row(.519f,.697f,.087f);
        }

        internal bool FieldKeyHasPriority =>
            !expanded && !GameplayMapOpen && (FindDropped() || FieldSite.Nearby(Eye,out _));

        private Rect PickupRect => FieldAction(0);
        private bool TryFieldInteraction()
        {
            var item = FindDropped();
            if (item)
            {
                if (!item.Take(this))
                {
                    fieldFeedback=FreeFor(item.Kind)==0 ? "Рюкзак заполнен" : "Подбор пока недоступен";
                    fieldFeedbackUntil=Time.unscaledTime+2.6f;
                }
                return true;
            }
            var site = FieldSite.Nearby(Eye,out int index);
            if (!site) return false;
            site.Search(index);
            return true;
        }

#if UNITY_EDITOR
        internal static void CheckFieldContent()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Сначала выйдите из режима игры");
            int mode = SandboxNetwork.RequestedMode;
            bool offline = SandboxNetwork.OfflineSandbox;
            var root = new GameObject("Проверка экспедиций");
            root.SetActive(false);
            try
            {
                SandboxNetwork.RequestedMode = 0;
                var profile = root.AddComponent<PlayerInventory>();
                profile.saveReady = true;
                profile.craftSaveOverride = () => true;
                profile.researchSaveOverride = () => true;
                var club = RecipeCatalog.Get(ResourceKind.Cudgel);
                profile.Add(ResourceKind.Wood, 105);
                profile.Add(ResourceKind.Stone, 35);
                if (profile.Craft(club.Output))
                    throw new System.InvalidOperationException("Рецепт доступен до изучения");
                profile.researchOpen = true;
                profile.researchStations.Add(root);
                if (!profile.Research(club) || profile.Craft(club.Output))
                    throw new System.InvalidOperationException("Исследование или проверка стропы не сработали");
                profile.Add(ResourceKind.Webbing, 2);
                profile.craftSaveOverride = () => false;
                if (profile.Craft(club.Output) || profile.Count(ResourceKind.Webbing) != 2 || profile.jobs.Count != 0 ||
                    profile.SaveField(new LootEntry(ResourceKind.Scrap, 4)) || profile.Count(ResourceKind.Scrap) != 0)
                    throw new System.InvalidOperationException("При отказе записи изменились материалы или добыча");
                profile.craftSaveOverride = () => true;
                if (!profile.Craft(club.Output) || profile.Count(ResourceKind.Webbing) != 0 ||
                    !profile.CancelCraft() || profile.Count(ResourceKind.Webbing) != 2 ||
                    profile.Count(ResourceKind.Wood) != 55 || profile.Count(ResourceKind.Stone) != 10)
                    throw new System.InvalidOperationException("Отмена не вернула материалы");
                SandboxNetwork.OfflineSandbox = true;
                if (!profile.Craft(ResourceKind.Harpoon) || profile.Count(ResourceKind.Harpoon) != 1 ||
                    profile.Count(ResourceKind.Wood) != 55 || profile.jobs.Count != 0)
                    throw new System.InvalidOperationException("Крафт песочницы должен быть бесплатным");
                foreach (ResourceKind kind in System.Enum.GetValues(typeof(ResourceKind)))
                {
                    var item = ItemVisuals.Model(kind);
                    if (!item || !item.GetComponentInChildren<MeshFilter>(true))
                        throw new System.InvalidOperationException("Не найдена модель предмета " + ItemCatalog.Get(kind).Name);
                }
                foreach (LocationKind location in System.Enum.GetValues(typeof(LocationKind)))
                    if (!FieldModels.Template(LocationCatalog.Get(location).Id))
                        throw new System.InvalidOperationException("Нет модели локации " + location);
                foreach (var id in new[] {"raider", "traveller", "survivor"})
                {
                    var actor = FieldModels.Template(id);
                    if (!actor || actor.GetComponentsInChildren<MeshFilter>(true).Length != 7)
                        throw new System.InvalidOperationException("Неполная модель персонажа " + id);
                }
            }
            finally
            {
                SandboxNetwork.RequestedMode = mode;
                SandboxNetwork.OfflineSandbox = offline;
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
#endif
    }
}
