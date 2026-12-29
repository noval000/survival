using IslandSurvival.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        // One coordinate system for the inventory, both pointer types and all container pages.
        internal readonly struct InventoryLayout
        {
            internal readonly Rect Safe, Equipment, Pack, Side, Footer;
            internal readonly float Cell, Gap;

            internal InventoryLayout(GameplayHudLayout hud, bool storage = true)
            {
                Safe = hud.Safe;
                float top = hud.Tab(HudTab.Inventory).yMax + hud.Gap;
                float available = Safe.yMax - hud.Gap - top;
                float outfit = storage ? 2.6f : 4.1f;
                const float gutter = .48f;
                float columns = outfit + gutter + 6f + (storage ? 4f + gutter : 0f);
                Cell = Mathf.Min(Safe.width * (storage ? .94f : .84f) / (columns + .4f), available / 8.22f);
                Gap = Cell * .077f;
                float x = Safe.center.x - columns * Cell * .5f;
                float y = top + (available - 7.9f * Cell) * .5f;
                Equipment = new Rect(x, y, outfit * Cell, 7f * Cell);
                Pack = new Rect(Equipment.xMax + gutter * Cell, y, 6f * Cell, 7f * Cell);
                Side = storage ? new Rect(Pack.xMax + gutter * Cell, y, 4f * Cell, 7f * Cell) : Equipment;
                Footer = new Rect(x, y + 7.22f * Cell, columns * Cell, .68f * Cell);
            }

            internal Rect Backing(Rect content)
            {
                float margin = Cell * .15f;
                return Rect.MinMaxRect(content.xMin - margin, content.yMin - margin,
                    content.xMax + margin, content.yMax + margin);
            }

            internal Rect Row(Rect panel, float y, float height, int column = 0, int columns = 1)
            {
                float width = panel.width / columns;
                return new Rect(panel.x + column * width + Gap * .5f, panel.y + y * Cell,
                    width - Gap, height * Cell);
            }

            internal Rect InventorySlot(int index) => index < HotbarSize
                ? Row(Pack, 5.12f, .92f, index, 6)
                : Row(Pack, .65f + (index - HotbarSize) / 6, .92f, (index - HotbarSize) % 6, 6);
            internal Rect EquipmentSlot(int index) => new Rect(Equipment.x + Gap, Equipment.y + (.65f + index * .93f) * Cell, .87f * Cell, .87f * Cell);
            internal Rect Action(int index) => Row(Pack, 6.18f, .78f, index, 4);
            internal Rect StorageSlot(int local, bool furnace) => furnace
                ? Row(Side, 1.48f + local / 2 * 1.42f, 1.31f, local % 2, 2)
                : Row(Side, 1.48f + local / 4, .92f, local % 4, 4);
            internal Rect Name => Row(Side, .68f, .66f, 0, 3);
            internal Rect NameField => new Rect(Name.x, Name.y, Side.width * 2f / 3f - Gap, Name.height);
            internal Rect NameSave => Row(Side, .68f, .66f, 2, 3);
            internal Rect Page(int index) => Row(Side, 4.6f, .66f, index, 3);
            internal Rect Transfer => Row(Side, 5.36f, .72f);
            internal Rect Upgrade => Row(Side, 6.16f, .72f);
            internal Rect FurnaceToggle => Row(Side, 4.6f, .66f);
            internal Rect GrantToggle => Action(3);
            internal Rect GrantQuantity(int index) => Row(Side, .68f, .62f, index, 4);
            internal Rect GrantItem(int index) => Row(Side, 1.5f + index * .78f, .7f);
            internal Rect GrantPage(int index) => Row(Side, 5.55f, .72f, index, 3);
        }

        private InventoryLayout InventoryPanel => new InventoryLayout(GameplayHudLayout.Current, activeStorage || GrantVisible);
        internal bool InventoryPanelOpen => expanded && !craftOpen && !researchOpen;
        private bool CanShowGrant
        {
            get
            {
                if (!SandboxNetwork.CreativeMode || !saveReady) return false;
                if (SandboxNetwork.RequestedMode != 2) return true;
                var network = GetComponent<SandboxNetwork>();
                return network && network.InitialSyncReady;
            }
        }
        private bool GrantVisible => grantOpen && CanShowGrant;
        private static readonly int[] GrantQuantities = { 1, 10, 100, 1000 };
        private static readonly ResourceKind[] GrantKinds = (ResourceKind[])System.Enum.GetValues(typeof(ResourceKind));
        private const int GrantPageSize = 5;
        private int grantPage;
        private TouchScreenKeyboard containerKeyboard;
        private GUIStyle containerFieldStyle;
        private bool containerNameFocused;

        private void CloseInventoryKeyboard()
        {
            CloseCraftSearch();
            containerNameFocused = false;
            if (containerKeyboard == null) return;
            containerKeyboard.active = false;
            containerKeyboard = null;
        }

        private void UpdateInventoryKeyboard()
        {
            if (!InventoryPanelOpen || !StorageAccessible || GrantVisible) containerNameFocused = false;
            if (containerKeyboard == null) return;
            if (!InventoryPanelOpen || !StorageAccessible || nameDraftStorage != activeStorage || GamePause.Paused || GrantVisible)
            {
                CloseInventoryKeyboard();
                return;
            }
            if (containerKeyboard.status == TouchScreenKeyboard.Status.Visible) return;
            if (containerKeyboard.status == TouchScreenKeyboard.Status.Done)
                containerNameDraft = containerKeyboard.text;
            CloseInventoryKeyboard();
        }

        private void DrawContainerNameField()
        {
            Rect rect = InventoryPanel.NameField;
            if (Application.isMobilePlatform)
            {
                InventoryButton(rect, string.IsNullOrEmpty(containerNameDraft) ? "Имя контейнера" : containerNameDraft, true, surface: ArtSurface.Field);
                return;
            }
            if (containerFieldStyle == null) containerFieldStyle = new GUIStyle(GUI.skin.textField);
            containerFieldStyle.fontSize = Mathf.Max(1, Mathf.FloorToInt(rect.height * .45f));
            if (Event.current.type == EventType.MouseDown && !rect.Contains(Event.current.mousePosition))
                GUI.FocusControl(null);
            GUI.SetNextControlName("InventoryContainerName");
            containerNameDraft = GUI.TextField(rect, containerNameDraft ?? "", 24, containerFieldStyle);
            containerNameFocused = GUI.GetNameOfFocusedControl() == "InventoryContainerName";
        }

        private bool HasSelection => moveFrom >= 0 && counts[moveFrom] > 0;
        private bool LocalInventoryEditable => SandboxNetwork.RequestedMode != 2 && LocalWorldReady;
        private bool StorageAccessible => activeStorage && TryContainer(activeStorage, out _) && CanOpenLock(activeStorage) &&
            (!claimContainers.ContainsKey(activeStorage) || CanAccessClaim(activeStorage));

        private void InventoryButton(Rect rect, string title, bool enabled, bool active = false, ArtSurface surface = ArtSurface.Secondary, string icon = null)
        {
            bool pressed = inventoryPointer != -1 && !pointerDragged &&
                rect.Contains(pointerStart) && rect.Contains(pointerPosition);
            ArtState state = IslandArt.State(enabled, active, pressed);
            if (Event.current.type != EventType.Repaint) return;
            if (icon != null)
            {
                InventoryArtwork.Action(rect, icon, title, state);
                return;
            }
            Rect visual = IslandMotion.Animate(rect, surface, state, out float flash);
            IslandArt.DrawStill(visual, surface, state);
            IslandArt.FeedbackSheen(visual, flash);
            GameplayHud.Label(visual, title, visual.height * .43f, IslandArt.Foreground(surface, state),
                emphasis: enabled);
        }

        private bool HandleInventoryPanelTap(Vector2 point)
        {
            if (containerKeyboard != null) return true;
            if (!ContainerNameRect.Contains(point)) containerNameFocused = false;
            var layout = InventoryPanel;
            if (CanShowGrant && layout.GrantToggle.Contains(point))
            {
                grantOpen = !GrantVisible;
                moveFrom = -1;
                return true;
            }
            if (GrantVisible && layout.Side.Contains(point))
            {
                for (int i = 0; i < GrantQuantities.Length; i++)
                    if (layout.GrantQuantity(i).Contains(point)) grantQuantity = GrantQuantities[i];
                if (layout.GrantPage(0).Contains(point)) grantPage = Mathf.Max(0, grantPage - 1);
                if (layout.GrantPage(2).Contains(point)) grantPage = Mathf.Min((GrantKinds.Length - 1) / GrantPageSize, grantPage + 1);
                for (int i = 0; i < GrantPageSize && grantPage * GrantPageSize + i < GrantKinds.Length; i++)
                    if (layout.GrantItem(i).Contains(point))
                    {
                        var kind = GrantKinds[grantPage * GrantPageSize + i];
                        TryGrantSandboxItem(kind, Mathf.Min(grantQuantity, Limit(kind)));
                    }
                return true;
            }
            if (StorageAccessible && !GrantVisible && StorageTouch(point)) return true;
            if (layout.Equipment.Contains(point))
            {
                for (int i = 0; i < EquipmentNames.Length; i++)
                    if (EquipmentRect(i).Contains(point)) { if (equippedGear[i].HasValue) UnequipGear((EquipSlot)i); return true; }
                return true;
            }
            if (HasSelection && counts[moveFrom] > 1 && LocalInventoryEditable && SplitRect.Contains(point))
            {
                if (HasSelection && counts[moveFrom] > 1 && LocalInventoryEditable) SplitSelected();
                return true;
            }
            if (HasSelection && CanSpawnInventoryDrop() && DropRect.Contains(point))
            {
                if (HasSelection && CanSpawnInventoryDrop()) DropSelected();
                return true;
            }
            if (!activeStorage && LocalInventoryEditable && SortRect.Contains(point))
            {
                if (!activeStorage && LocalInventoryEditable)
                {
                    bool sorted = SortInventory(SaveNow);
                    if (sorted) moveFrom = -1;
                    inventoryMessage = sorted ? "Инвентарь отсортирован" : "Не удалось сохранить сортировку";
                }
                return true;
            }
            int slot = InventorySlotAt(point);
            if (slot >= 0)
            {
                inventoryMessage = "";
                SelectSlot(slot);
            }
            return true;
        }

        private int InventorySlotAt(Vector2 point)
        {
            var layout = InventoryPanel;
            for (int i = 0; i < Capacity; i++)
                if (layout.InventorySlot(i).Contains(point)) return i;
            return -1;
        }

        private int StorageSlotAt(Vector2 point)
        {
            if (GrantVisible || !StorageAccessible || !TryContainer(activeStorage, out var storage)) return -1;
            var layout = InventoryPanel;
            bool furnace = furnaceStates.ContainsKey(activeStorage);
            for (int i = activeStoragePage * 12; i < Mathf.Min(storage.counts.Length, activeStoragePage * 12 + 12); i++)
                if (layout.StorageSlot(i - activeStoragePage * 12, furnace).Contains(point)) return i;
            return -1;
        }

        private const int MousePointer = -2;
        private int inventoryPointer = -1;
        private int pointerSlot = -1, pointerStorageSlot = -1, pointerPage;
        private int pointerCount, pointerWear, pointerSelection;
        private ResourceKind pointerKind;
        private GameObject pointerContainer;
        private StorageData pointerStorage;
        private Rect pointerSafe;
        private Vector2 pointerStart, pointerPosition;
        private bool pointerDragged, pointerGrant;
        internal int InventoryPointerId => inventoryPointer;

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelInventoryPointer();
        }

        private void OnDisable()
        {
            CancelInventoryPointer();
            CloseInventoryKeyboard();
        }

        internal void CancelInventoryPointer()
        {
            inventoryPointer = -1;
            pointerSlot = pointerStorageSlot = -1;
            pointerCount = 0;
            pointerDragged = false;
            pointerStorage = null;
            pointerContainer = null;
        }

        private bool PointerContextMatches()
        {
            if (!InventoryPanelOpen || GamePause.Paused || !Application.isFocused || containerKeyboard != null ||
                pointerSafe != InventoryPanel.Safe || pointerContainer != activeStorage || pointerPage != activeStoragePage ||
                pointerGrant != GrantVisible || pointerSelection != moveFrom) return false;
            if (pointerSlot >= 0)
                return counts[pointerSlot] == pointerCount && (pointerCount == 0 ||
                    kinds[pointerSlot] == pointerKind && durability[pointerSlot] == pointerWear);
            if (pointerStorageSlot >= 0)
                return StorageAccessible && TryContainer(activeStorage, out var storage) && storage == pointerStorage &&
                    pointerStorageSlot < storage.counts.Length && storage.counts[pointerStorageSlot] == pointerCount &&
                    (pointerCount == 0 || storage.kinds[pointerStorageSlot] == pointerKind && storage.durability[pointerStorageSlot] == pointerWear);
            return true;
        }

        internal void HandleInventoryPointer(int id, Vector2 screenPoint, TouchPhase phase)
        {
            Vector2 point = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
            if (phase == TouchPhase.Began)
            {
                if (inventoryPointer != -1 || !InventoryPanelOpen || containerKeyboard != null || !InventoryPanel.Safe.Contains(point)) return;
                inventoryPointer = id;
                pointerSafe = InventoryPanel.Safe;
                pointerStart = pointerPosition = point;
                pointerContainer = activeStorage;
                pointerPage = activeStoragePage;
                pointerGrant = GrantVisible;
                pointerSelection = moveFrom;
                pointerSlot = InventorySlotAt(point);
                pointerStorageSlot = StorageSlotAt(point);
                if (pointerSlot >= 0)
                    (pointerKind, pointerCount, pointerWear) = (kinds[pointerSlot], counts[pointerSlot], durability[pointerSlot]);
                else if (pointerStorageSlot >= 0 && TryContainer(activeStorage, out pointerStorage))
                    (pointerKind, pointerCount, pointerWear) = (pointerStorage.kinds[pointerStorageSlot], pointerStorage.counts[pointerStorageSlot], pointerStorage.durability[pointerStorageSlot]);
                return;
            }
            if (inventoryPointer != id || id == -1) return;
            if (phase == TouchPhase.Canceled || !PointerContextMatches()) { CancelInventoryPointer(); return; }
            pointerPosition = point;
            pointerDragged |= IsInventoryDrag(pointerStart, point, InventoryPanel.Cell);
            if (phase != TouchPhase.Ended) return;
            if (!pointerDragged)
            {
                Vector2 start = pointerStart;
                CancelInventoryPointer();
                HandleTouch(new Vector2(start.x, Screen.height - start.y));
                return;
            }
            CompleteInventoryDrag(point);
            CancelInventoryPointer();
        }

        private static bool IsInventoryDrag(Vector2 start, Vector2 point, float cell) =>
            (point - start).sqrMagnitude >= cell * cell * .18f * .18f;

        private void CompleteInventoryDrag(Vector2 point)
        {
            if (pointerCount <= 0) return;
            int inventoryTarget = InventorySlotAt(point);
            int storageTarget = StorageSlotAt(point);
            if (pointerSlot >= 0)
            {
                if (inventoryTarget >= 0 && inventoryTarget != pointerSlot)
                {
                    inventoryMessage = "";
                    moveFrom = pointerSlot;
                    SelectSlot(inventoryTarget);
                }
                else if (storageTarget >= 0 || (StorageAccessible && !GrantVisible && QuickStorageTransferRect.Contains(point)))
                {
                    moveFrom = pointerSlot;
                    StorageTouch(point);
                }
            }
            else if (pointerStorageSlot >= 0 && inventoryTarget >= 0)
            {
                // The existing container withdrawal chooses space in the inventory itself.
                moveFrom = -1;
                StorageTouch(StorageSlotRect(pointerStorageSlot).center);
            }
        }

        private void UpdateInventoryMouse()
        {
            if (MobileControls.TouchInput || !InventoryPanelOpen || !Application.isFocused)
            {
                if (inventoryPointer == MousePointer) CancelInventoryPointer();
                return;
            }
            if (inventoryPointer >= 0) return;
            var mouse = Mouse.current;
            if (mouse == null) { CancelInventoryPointer(); return; }
            Vector2 position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) HandleInventoryPointer(MousePointer, position, TouchPhase.Began);
            if (mouse.leftButton.wasReleasedThisFrame) HandleInventoryPointer(MousePointer, position, TouchPhase.Ended);
            else if (mouse.leftButton.isPressed) HandleInventoryPointer(MousePointer, position, TouchPhase.Moved);
            else CancelInventoryPointer();
        }

        // A preview of the existing slot rules. The actual command is still
        // evaluated by SelectSlot/StorageTouch when the pointer is released.
        private bool InventoryDestinationCompatible(int slot)
        {
            if (pointerSlot >= 0)
                return LocalInventoryEditable && (counts[slot] == 0 || kinds[slot] != pointerKind ||
                    IsTool(pointerKind) || counts[slot] < Limit(pointerKind));
            if (pointerStorageSlot < 0 || !StorageAccessible || FreeFor(pointerKind) <= 0) return false;
            if (SandboxNetwork.RequestedMode != 2) return LocalInventoryEditable;
            bool furnace = furnaceStates.ContainsKey(activeStorage);
            return RemoteStoragePreviewAvailable(furnace) && (!furnace || pointerStorageSlot >= 2);
        }

        private bool RemoteStoragePreviewAvailable(bool furnace)
        {
            var network = GetComponent<SandboxNetwork>();
            return network && (!claimContainers.ContainsKey(activeStorage) || HostSupportsClaimTransfer) &&
                (!furnace || HostSupportsFurnaceTransfer && network.VerifiedBoxOwner != null);
        }

        private bool StorageDestinationCompatible(StorageData storage, int slot, bool furnace)
        {
            if (storage.counts[slot] >= Limit(pointerKind) ||
                storage.counts[slot] > 0 && (storage.kinds[slot] != pointerKind || IsTool(pointerKind)) ||
                furnace && (slot >= 2 || !FurnaceKindFits(slot, pointerKind))) return false;
            if (SandboxNetwork.RequestedMode == 2) return HostSupportsDeposits && RemoteStoragePreviewAvailable(furnace);
            return LocalInventoryEditable && (!furnace || slot != 0 || storage.counts[2] == 0 ||
                (pointerKind == ResourceKind.Berries ? storage.kinds[2] == ResourceKind.CookedBerries : storage.kinds[2] == ResourceKind.Metal));
        }

        private bool dragVisual;
        private float dragVisualAt;

        private void DrawInventoryPanel()
        {
            if (Event.current.type == EventType.Repaint)
            {
                if (pointerDragged && !dragVisual) dragVisualAt = Time.unscaledTime;
                dragVisual = pointerDragged;
            }
            var layout = InventoryPanel;
            IslandArt.DrawStill(layout.Backing(layout.Equipment), ArtSurface.InventoryPanel);
            IslandArt.DrawStill(layout.Backing(layout.Pack), ArtSurface.InventoryPanel);
            bool inspect = !activeStorage && !GrantVisible && HasSelection;
            if (activeStorage || GrantVisible) IslandArt.DrawStill(layout.Backing(layout.Side),
                activeStorage && !GrantVisible ? ArtSurface.StationPanel : ArtSurface.InventoryPanel);
            if (!inspect)
            {
                GameplayHud.Heading(layout.Row(layout.Equipment, .04f, .54f), "Экипировка", "equipment", IslandTheme.Accent);
                for (int i = 0; i < EquipmentNames.Length; i++)
                {
                    Rect rect = EquipmentRect(i);
                    bool worn = equippedGear[i].HasValue;
                    InventoryArtwork.Equipment(rect, i, worn ? GearCatalog.Get(equippedGear[i].Value).Name : EquipmentNames[i],
                        worn ? ArtState.Normal : ArtState.Disabled);
                    if (pointerDragged && pointerCount > 0 && rect.Contains(pointerPosition))
                        InventoryArtwork.Destination(rect, false);
                }
                float portraitWidth = Mathf.Min(layout.Equipment.width - layout.Cell * 1.14f, 2.42f * layout.Cell);
                Rect portrait = new Rect(layout.Equipment.x + layout.Cell + (layout.Equipment.width - layout.Cell - portraitWidth) * .5f,
                    layout.Equipment.y + 3.78f * layout.Cell - portraitWidth * 1.25f, portraitWidth, portraitWidth * 2.5f);
                int equippedCount = 0;
                for (int i = 0; i < EquipmentNames.Length; ++i) if (equippedGear[i].HasValue) equippedCount++;
                InventoryArtwork.Survivor(portrait);
                GameplayHud.Label(new Rect(layout.Equipment.x, layout.Equipment.y + layout.Cell * 5.41f,
                    layout.Cell, layout.Cell * .43f), $"{equippedCount} / {EquipmentNames.Length}",
                    layout.Cell * .205f, IslandTheme.MutedText);
            }
            if (CanShowGrant) InventoryButton(layout.GrantToggle, GrantVisible ? "Закрыть" : "Каталог",
                true, GrantVisible, icon: GrantVisible ? "close" : "plus");
            int occupied = 0;
            for (int i = HotbarSize; i < Capacity; i++) if (counts[i] > 0) occupied++;
            GameplayHud.Heading(layout.Row(layout.Pack, .04f, .54f), "Инвентарь", "bag", IslandTheme.Accent,
                $"{occupied} / {Capacity - HotbarSize}");
            var belt = layout.Row(layout.Pack, 4.65f, .4f);
            GameplayHud.Label(belt, "ПОЯС", layout.Cell * .19f, IslandTheme.MutedText, TextAnchor.MiddleLeft, true);
            belt.xMin += layout.Cell * 1.35f;
            GameplayHud.Label(belt, Equipped.HasValue ? ItemCatalog.Get(Equipped.Value).Name : "Пустые руки",
                layout.Cell * .21f, IslandTheme.TextColor, TextAnchor.MiddleRight);
            for (int i = 0; i < Capacity; i++) DrawSlot(i, i >= HotbarSize);
            if (HasSelection && counts[moveFrom] > 1 && LocalInventoryEditable) InventoryButton(SplitRect, "Разделить", true, icon: "split");
            if (HasSelection && CanSpawnInventoryDrop()) InventoryButton(DropRect, "Выбросить", true, icon: "drop");
            if (!activeStorage && LocalInventoryEditable) InventoryButton(SortRect, "Порядок", true, icon: "sort");
            if (GrantVisible) DrawSandboxGrant();
            else if (activeStorage) DrawStorage();
            else if (inspect) DrawInventoryDetails(layout);
            string hint = InventoryHint();
            if (profileConflict || !string.IsNullOrEmpty(inventoryMessage) || pointerDragged || HasSelection || activeStorage)
                SystemArtwork.Notice(layout.Footer, hint, profileConflict ? NoticeTone.Error : NoticeTone.Info,
                    layout.Cell * .24f, messageFeedback.Sample(inventoryMessage));
            if (Event.current.type == EventType.Repaint && pointerDragged && pointerCount > 0)
            {
                float size = layout.Cell * 1.19f;
                Rect preview = MobileControls.FitRectToArea(new Rect(pointerPosition.x - size * .5f,
                    pointerPosition.y - size - layout.Gap, size, size), layout.Safe);
                float lift = IslandMotion.Ease((Time.unscaledTime - dragVisualAt) / IslandMotion.ReleaseDuration);
                using var fade = new IslandMotion.AlphaScope(Mathf.Lerp(.70f, 1f, lift));
                DrawItemTile(IslandMotion.Scale(preview, Mathf.Lerp(.86f, 1f, lift)),
                    pointerKind, pointerCount, pointerWear, true, lifted: true);
            }
        }

        private string InventoryHint()
        {
            if (pointerDragged && pointerCount > 0)
            {
                if (pointerStorageSlot >= 0) return "Отпустите над инвентарём — предметы займут свободные слоты";
                if (SandboxNetwork.RequestedMode == 2) return "Перетащите в контейнер — перенос подтверждает хост";
                return "Отпустите над ячейкой для переноса";
            }
            if (profileConflict) return stationRecoveryMessage ?? "Конфликт сохранений. Перезайдите в игру";
            if (!string.IsNullOrEmpty(inventoryMessage)) return inventoryMessage;
            if (HasSelection && SandboxNetwork.RequestedMode == 2)
                return activeStorage ? "Выберите ячейку контейнера — перенос подтверждает хост" : "Перемещение между ячейками гостю недоступно";
            if (HasSelection) return "Выберите ячейку назначения или коснитесь выделенной для отмены";
            if (activeStorage && !GrantVisible) return "Коснитесь предмета в контейнере, чтобы забрать его, или перетащите в инвентарь";
            return "Коснитесь предмета или перетащите его в нужную ячейку";
        }

        private void DrawInventoryDetails(InventoryLayout layout)
        {
            if (Event.current.type != EventType.Repaint) return;
            GameplayHud.Heading(layout.Row(layout.Side, .04f, .54f), "Предмет", "bag", IslandTheme.Accent);
            var definition = ItemCatalog.Get(kinds[moveFrom]);
            GameplayHud.WrappedLabel(layout.Row(layout.Side, .7f, .9f), definition.Name, layout.Cell * .33f);
            Rect preview = layout.Row(layout.Side, 1.75f, 1.88f);
            if (!InventoryArtwork.Supply(preview, definition.Id))
                InventoryArtwork.DetailPicture(preview, Art(kinds[moveFrom]), definition.Name);
            if (IsTool(kinds[moveFrom]))
            {
                Rect meter = layout.Row(layout.Side, 3.72f, .12f);
                float wear = Mathf.Clamp01((float)durability[moveFrom] / definition.Durability);
                HudArtwork.Progress(meter, wear, wear <= .25f ? ArtSurface.HudHealth : ArtSurface.HudEnergy);
            }
            string detail = IsTool(kinds[moveFrom]) ? $"Прочность: {durability[moveFrom]} / {definition.Durability}" :
                $"Количество: {counts[moveFrom]}\nВ стопке до {definition.StackLimit}";
            GameplayHud.WrappedLabel(layout.Row(layout.Side, 3.9f, 1.1f), detail, layout.Cell * .29f);
            GameplayHud.WrappedLabel(layout.Row(layout.Side, 5.10f, CanShowGrant ? .96f : 1.65f), ItemDescription(kinds[moveFrom]), layout.Cell * .27f);
        }

        private static string ItemDescription(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.Wood: return "Материал для изготовления предметов, построек и топливо для печи.";
                case ResourceKind.Stone: return "Материал для инструментов и строительства.";
                case ResourceKind.StoneAxe: return "Инструмент для добычи дерева.";
                case ResourceKind.StonePickaxe: return "Инструмент для добычи камня и руды.";
                case ResourceKind.ResearchTable: return "Станция для изучения рецептов.";
                case ResourceKind.WeaponForge: return "Станция для изготовления оружия.";
                case ResourceKind.BuildingHammer: return "Инструмент для улучшения построек.";
                case ResourceKind.Scrap: return "Запчасти из ящиков и обломков. Нужны для тесака.";
                case ResourceKind.Webbing: return "Прочная лента для рукояти дубинки.";
                case ResourceKind.Ferrule: return "Деталь для сборки гарпуна.";
                case ResourceKind.Cleaver: return "Оружие ближнего боя. Урон 34.";
                case ResourceKind.Cudgel: return "Оружие ближнего боя. Урон 22.";
                case ResourceKind.Harpoon: return "Тяжёлое колющее оружие. Урон 42.";
                case ResourceKind.WoodenSpear: return "Оружие ближнего боя.";
                case ResourceKind.WoodenStorage: return "Контейнер для хранения предметов.";
                case ResourceKind.ClaimCore: return "Обозначает территорию дома и хранит ресурсы на его содержание.";
                case ResourceKind.Lockpick: return "Инструмент для взлома замков.";
                case ResourceKind.IronOre: return "Сырьё для переплавки в печи.";
                case ResourceKind.Metal: return "Материал для изготовления предметов и улучшений.";
                case ResourceKind.Charcoal: return "Продукт работы печи.";
                case ResourceKind.Furnace: return "Переплавляет руду и запекает ягоды, расходуя дерево.";
                case ResourceKind.Berries: return "Пища. Можно запечь в печи.";
                case ResourceKind.DrinkingWater: return "Утоляет жажду.";
                case ResourceKind.Bandage: return "Средство для лечения.";
                case ResourceKind.SleepingBag: return "Место для возрождения персонажа.";
                case ResourceKind.RaidGrenade: return "Взрывчатка для разрушения построек.";
                case ResourceKind.RaidCharge: return "Взрывной заряд для разрушения построек.";
                case ResourceKind.CookedBerries: return "Готовая пища после обработки в печи.";
                default: return "Предмет инвентаря.";
            }
        }

        private void DrawSandboxGrant()
        {
            var layout = InventoryPanel;
            GameplayHud.Label(layout.Row(layout.Side, 0, .58f), "Выдача предметов", layout.Cell * .265f, IslandTheme.TextColor, emphasis: false);
            for (int i = 0; i < GrantQuantities.Length; i++)
                InventoryButton(layout.GrantQuantity(i), GrantQuantities[i].ToString(), true, grantQuantity == GrantQuantities[i]);
            for (int i = 0; i < GrantPageSize && grantPage * GrantPageSize + i < GrantKinds.Length; i++)
            {
                ResourceKind kind = GrantKinds[grantPage * GrantPageSize + i];
                Rect rect = layout.GrantItem(i);
                GameplayHud.Panel(rect);
                GameplayHud.Label(DrawInlineItemArt(rect, kind), ItemCatalog.Get(kind).Name + "  +" + Mathf.Min(grantQuantity, Limit(kind)),
                    rect.height * .43f, IslandTheme.TextColor, emphasis: true);
            }
            int pages = (GrantKinds.Length + GrantPageSize - 1) / GrantPageSize;
            InventoryButton(layout.GrantPage(0), "‹", grantPage > 0);
            InventoryButton(layout.GrantPage(2), "›", grantPage + 1 < pages);
            GameplayHud.Label(layout.GrantPage(1), $"{grantPage + 1}/{pages}", layout.Cell * .29f, IslandTheme.TextColor);
        }
#if UNITY_EDITOR
        internal static void CheckItemLocalization()
        {
            foreach (ResourceKind kind in System.Enum.GetValues(typeof(ResourceKind)))
            {
                string description = ItemDescription(kind);
                if (description == "Предмет инвентаря.")
                    throw new System.InvalidOperationException("Отсутствует описание предмета: " + kind);
                foreach (string value in new[] { ItemCatalog.Get(kind).Name, description })
                {
                    if (string.IsNullOrWhiteSpace(value))
                        throw new System.InvalidOperationException("Отсутствует текст предмета: " + kind);
                    foreach (char symbol in value)
                    {
                        if ((char.IsLetter(symbol) && (symbol < 'А' || symbol > 'я') && symbol != 'Ё' && symbol != 'ё') ||
                            !IslandTheme.RegularFont.HasCharacter(symbol) || !IslandTheme.BoldFont.HasCharacter(symbol))
                            throw new System.InvalidOperationException("Неверный символ в тексте предмета: " + value);
                    }
                }
            }
        }

        internal static void CheckInventoryPanelLayout()
        {
            foreach (Rect safe in new[]
            {
                new Rect(0, 0, 480, 240), new Rect(0, 0, 568, 320),
                new Rect(40, 12, 844, 366), new Rect(80, 40, 2300, 1060),
                new Rect(80, 20, 1120, 700), new Rect(160, 40, 1780, 850),
                new Rect(0, 0, 1024, 768), new Rect(48, 24, 320, 568)
            })
            {
                var hud = new GameplayHudLayout(safe);
                var layout = new InventoryLayout(hud);
                void CheckGroup(Rect area, System.Collections.Generic.List<Rect> rectangles)
                {
                    const float epsilon = .01f;
                    for (int i = 0; i < rectangles.Count; i++)
                    {
                        Rect rect = rectangles[i];
                        if (rect.width <= 0f || rect.height <= 0f || rect.xMin < area.xMin - epsilon ||
                            rect.yMin < area.yMin - epsilon || rect.xMax > area.xMax + epsilon || rect.yMax > area.yMax + epsilon)
                            throw new System.InvalidOperationException("Элемент инвентаря выходит за пределы панели");
                        for (int j = 0; j < i; j++)
                            if (rect.Overlaps(rectangles[j])) throw new System.InvalidOperationException("Перекрытие элементов инвентаря");
                    }
                }
                var panels = new System.Collections.Generic.List<Rect> { layout.Equipment, layout.Pack, layout.Side, layout.Footer };
                for (int i = 0; i < 6; i++) panels.Add(hud.Tab((HudTab)i));
                CheckGroup(safe, panels);
                var pack = new System.Collections.Generic.List<Rect> { layout.Row(layout.Pack, 0, .58f), layout.Row(layout.Pack, 4.65f, .4f) };
                for (int i = 0; i < Capacity; i++) pack.Add(layout.InventorySlot(i));
                for (int i = 0; i < 4; i++) pack.Add(layout.Action(i));
                CheckGroup(layout.Pack, pack);
                var equipment = new System.Collections.Generic.List<Rect> { layout.Row(layout.Equipment, 0, .58f), layout.Row(layout.Equipment, 5.32f, .76f) };
                for (int i = 0; i < EquipmentNames.Length; i++) equipment.Add(layout.EquipmentSlot(i));
                CheckGroup(layout.Equipment, equipment);
                foreach (int capacity in new[] { 4, 12, 20, 30, 48 })
                for (int page = 0; page < (capacity + 11) / 12; page++)
                {
                    bool furnace = capacity == 4;
                    var side = new System.Collections.Generic.List<Rect> { layout.Row(layout.Side, 0, .58f), layout.NameField, layout.NameSave, layout.Transfer, layout.Upgrade };
                    for (int i = page * 12; i < Mathf.Min(capacity, page * 12 + 12); i++) side.Add(layout.StorageSlot(i - page * 12, furnace));
                    if (furnace) side.Add(layout.FurnaceToggle);
                    else for (int i = 0; i < 3; i++) side.Add(layout.Page(i));
                    CheckGroup(layout.Side, side);
                }
                var grant = new System.Collections.Generic.List<Rect> { layout.Row(layout.Side, 0, .58f) };
                for (int i = 0; i < GrantQuantities.Length; i++) grant.Add(layout.GrantQuantity(i));
                for (int i = 0; i < GrantPageSize; i++) grant.Add(layout.GrantItem(i));
                for (int i = 0; i < 3; i++) grant.Add(layout.GrantPage(i));
                CheckGroup(layout.Side, grant);
                CheckGroup(safe, new System.Collections.Generic.List<Rect> { StorageOpenButton(hud), hud.Vitals, hud.Network });
            }
            if (IsInventoryDrag(Vector2.zero, Vector2.right * 17f, 100f) ||
                !IsInventoryDrag(Vector2.zero, Vector2.right * 19f, 100f) ||
                !IsInventoryDrag(Vector2.zero, Vector2.up * 38f, 200f))
                throw new System.InvalidOperationException("Неверный порог перетаскивания");
        }

        // Invoked on an inactive, temporary component. No persistence or world operation is needed.
        internal void CheckInventoryPointerCancellation()
        {
            expanded = true;
            kinds[HotbarSize] = ResourceKind.Wood;
            counts[HotbarSize] = 7;
            try
            {
                var layout = InventoryPanel;
                Vector2 start = layout.InventorySlot(HotbarSize).center;
                var screen = new Vector2(start.x, Screen.height - start.y);
                HandleInventoryPointer(1, screen, TouchPhase.Began);
                HandleInventoryPointer(2, screen, TouchPhase.Began);
                HandleInventoryPointer(2, screen, TouchPhase.Ended);
                if (InventoryPointerId != 1 || pointerSlot != HotbarSize || pointerCount != 7)
                    throw new System.InvalidOperationException("Второе касание перехватило предмет");
                CompleteInventoryDrag(layout.EquipmentSlot(0).center);
                CompleteInventoryDrag(layout.Action(1).center);
                CompleteInventoryDrag(layout.InventorySlot(HotbarSize).center);
                CompleteInventoryDrag(layout.Safe.min - Vector2.one);
                if (counts[HotbarSize] != 7 || moveFrom != -1)
                    throw new System.InvalidOperationException("Недопустимая область переноса изменила предмет");
                HandleInventoryPointer(1, screen, TouchPhase.Canceled);
                HandleInventoryPointer(1, screen, TouchPhase.Ended);
                if (InventoryPointerId != -1 || counts[HotbarSize] != 7 || moveFrom != -1)
                    throw new System.InvalidOperationException("Отмена касания изменила инвентарь");
            }
            finally
            {
                CancelInventoryPointer();
                counts[HotbarSize] = 0;
                expanded = false;
            }
        }
#endif
    }
}
