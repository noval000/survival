using System.Collections.Generic;
using System.Globalization;
using IslandSurvival.Player;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IslandSurvival.UI
{
    public sealed partial class MainMenu
    {
        private RectTransform safe, loadingFill;
        private CanvasScaler scaler;
        private Image menuMist;
        private GameObject home, settings, lan, servers, auth, passwordScreen, loadingPanel;
        private Text loadingStatus, serverDetails, authDescription, authTitle;
        private ConnectionNotice homeNotice, lanNotice;
        private Image loadingCompass, loadingRing;
        private GameObject authSessionState;
        private InputField lanAddress, username, password, currentPassword, newPassword;
        private IslandButton refreshServersButton;
        private Button connectToIslandButton, loginButton, registerButton, logoutButton, accountNetworkButton,
            changePasswordButton, changePasswordEntryButton;
        private readonly List<Button> accountActions = new List<Button>();
        private readonly List<Button> serverActions = new List<Button>();
        private readonly List<Button> passwordActions = new List<Button>();
        private readonly List<MenuElement> elements = new List<MenuElement>();
        private Rect lastSafe;
        private Vector2Int lastScreenSize;
        private bool launchBusy, requestBusy;
        private float loadingTarget;
        private IslandMotion.Meter loadingMeter;

        private bool AuthBusy
        {
            get => requestBusy;
            set
            {
                requestBusy = value;
                RefreshActionAvailability();
            }
        }

        // All interactive elements use the same normalized Safe Area rectangles.
        // On wide screens the explanatory text and controls occupy separate columns.
        private sealed class MenuElement
        {
            public RectTransform Transform;
            public Rect Wide, Narrow;
            public bool TouchTarget, LayoutContent;
        }

        private static Rect R(float left, float bottom, float right, float top) =>
            Rect.MinMaxRect(left, bottom, right, top);

        private void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioListener.volume = GamePause.NormalizeVolume(PlayerPrefs.GetFloat("menu.volume", 1f));
            var root = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            BuildMenuBackdrop(root.transform);
            safe = Panel(root.transform, "Safe area", Color.clear).rectTransform;
            safe.GetComponent<Image>().raycastTarget = false;
            BuildScreens();
            if (!FindFirstObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UpdateLayout();
        }

        private void BuildScreens()
        {
            BuildHome();
            BuildLan();
            BuildServers();
            BuildAuth();
            BuildPassword();
            BuildSettings();
            BuildLoading();
            foreach (var screen in new[] { home, settings, lan, servers, auth, passwordScreen, loadingPanel })
                screen.AddComponent<IslandScreenMotion>().Initialize();
            foreach (var notice in new[] { homeNotice, lanNotice })
                notice.Label.gameObject.AddComponent<IslandStatusMotion>();
        }

        private static void SetScreen(GameObject screen, bool visible)
        {
            if (Application.isPlaying && screen.TryGetComponent<IslandScreenMotion>(out var motion))
                motion.Show(visible);
            else screen.SetActive(visible);
        }

        // A fading-out panel is still active, but must not receive Enter or Back.
        private static bool IsInteractive(GameObject screen) =>
            screen && screen.activeInHierarchy && screen.TryGetComponent<CanvasGroup>(out var group) && group.interactable;

        private GameObject ScreenPanel(string name)
        {
            var panel = Panel(safe, name, Color.clear);
            panel.raycastTarget = false;
            return panel.gameObject;
        }

        private void Backplates(Transform parent, float narrowSplit, ArtSurface surface = ArtSurface.Panel)
        {
            var info = Panel(parent, "Information background", IslandTheme.Panel);
            info.raycastTarget = false;
            IslandArt.StyleImage(info, surface);
            Place(info.rectTransform, R(.025f, .025f, .475f, .975f), R(.025f, narrowSplit, .975f, .985f));
            var actions = Panel(parent, "Controls background", IslandTheme.Panel);
            actions.raycastTarget = false;
            IslandArt.StyleImage(actions, surface);
            Place(actions.rectTransform, R(.485f, .025f, .975f, .975f), R(.025f, .005f, .975f, narrowSplit - .008f));
        }

        private static Sprite MenuSprite(string name) =>
            name.StartsWith("icon_", System.StringComparison.Ordinal)
                ? IslandArt.NavigationGlyph(name.Substring(5))
                : Resources.Load<Sprite>("IslandUI/Menu/" + name);

        private void BuildMenuBackdrop(Transform parent)
        {
            var panorama = MenuSprite("panorama");
            if (!panorama) panorama = background ? background : Resources.Load<Sprite>("IslandUI/Art/Brand/menu_coast");
            var bg = Panel(parent, "Background", panorama ? Color.white : IslandTheme.Panel);
            bg.sprite = panorama;
            bg.color = panorama ? Color.white : IslandTheme.Panel;
            bg.type = Image.Type.Simple;
            bg.raycastTarget = false;
            if (panorama)
            {
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = panorama.rect.width / panorama.rect.height;
            }
            var haze = MenuSprite("mist");
            if (haze)
            {
                menuMist = Panel(parent, "Coastal mist", Color.white);
                menuMist.sprite = haze;
                menuMist.raycastTarget = false;
                SetRect(menuMist.rectTransform, R(-.08f, .36f, 1.08f, .65f));
                menuMist.gameObject.AddComponent<Canvas>();
            }
            var scrim = MenuSprite("scrim");
            var shade = Panel(parent, "Shade", scrim ? Color.white : IslandTheme.WithAlpha(IslandTheme.Overlay, .48f));
            shade.sprite = scrim;
            shade.color = scrim ? new Color(1f, 1f, 1f, .52f) : IslandTheme.WithAlpha(IslandTheme.Overlay, .35f);
            var vignette = Panel(parent, "Coast vignette", Color.white);
            vignette.sprite = IslandArt.CoastShade();
            vignette.raycastTarget = false;
            shade.raycastTarget = false;
        }

        private void BuildHome()
        {
            home = ScreenPanel("Home");

            var title = MenuText(home.transform, "ОСТРОВ\u00a0<color=#FF9249>39</color>", 82, true,
                R(.052f, .692f, .481f, .883f), R(.068f, .65f, .932f, .779f));
            title.name = "Island Survival wordmark";
            title.supportRichText = true;
            title.resizeTextMinSize = 16;
            var caption = MenuText(home.transform, "В Ы Ж И В А Н И Е", 18, true,
                R(.12f, .629f, .46f, .692f), R(.193f, .592f, .927f, .65f));
            caption.color = new Color32(231, 228, 213, 255);
            var coast = Panel(home.transform, "Ridge", Color.white);
            IslandArt.StyleIcon(coast, "ridge", IslandTheme.Accent);
            Place(coast.rectTransform, R(.054f, .617f, .106f, .692f), R(.07f, .584f, .158f, .65f));

            homeNotice = BuildNotice(home.transform, "Home status",
                R(.052f, .069f, .467f, .21f), R(.065f, .018f, .935f, .128f), system: true);
            SetNotice(homeNotice, "", NoticeTone.Info);

            HomeButton(3, "Новый матч", "play", OpenMatchBrowser, primary: true);
            HomeButton(2, "Одиночная игра", "map", () => LaunchIsland(0));
            HomeButton(1, "Песочница", "lan", () => LaunchIsland(0, offlineSandbox: true));
            HomeButton(0, "Настройки", "settings", () => ShowSettings(true), right: .5f);
            HomeButton(0, "Профиль", "person", OpenAuth, left: .5f);
        }

        private void HomeButton(int row, string label, string icon, UnityAction action,
            bool primary = false, float left = 0f, float right = 1f)
        {
            var frame = R(left, row * .25f, right, (row + 1) * .25f);
            var button = MenuButton(home.transform, label, primary, action, frame, frame,
                row == 0 ? 16 : primary ? 27 : 21, icon, primary ? ArtSurface.MenuPrimary : ArtSurface.MenuSecondary);
            if (row == 0) return;
            // Keep decoration inside the animated face, outside the label and hit testing.
            Transform face = button.targetGraphic.transform;
            var next = Panel(face, "Direction", Color.white);
            IslandArt.StyleIcon(next, primary ? "advance" : "chevron",
                primary ? new Color32(62, 33, 14, 224) : new Color32(183, 197, 197, 210));
            SetRect(next.rectTransform, R(.856f, .33f, .953f, .67f));
            if (!primary) return;
            var hint = Label(face, "Выбрать сервер", 16, false, TextAnchor.MiddleLeft);
            hint.color = new Color32(71, 37, 15, 255);
            hint.resizeTextMinSize = 12;
            SetRect(hint.rectTransform, R(.203f, .105f, .846f, .41f));
        }

        private void AnimateBackdrop()
        {
            if (!menuMist) return;
            float phase = Time.unscaledTime * .15f;
            float drift = Mathf.Sin(phase) * .045f;
            var parent = (RectTransform)menuMist.rectTransform.parent;
            menuMist.rectTransform.anchoredPosition = Vector2.right * (parent.rect.width * drift);
            menuMist.color = IslandTheme.WithAlpha(Color.white, .15f + .06f * Mathf.Cos(phase));
        }

        private void BuildLan()
        {
            lan = ScreenPanel("LAN");
            Backplates(lan.transform, .50f);
            MenuText(lan.transform, "Локальная песочница", 46, true,
                R(.05f, .73f, .45f, .95f), R(.06f, .87f, .94f, .97f));
            MenuText(lan.transform, "Бесплатная локальная игра без регистрации и расхода материалов. Создайте игру или введите адрес ведущего и подключитесь.", 30, false,
                R(.05f, .39f, .45f, .72f), R(.06f, .67f, .94f, .86f));
            lanNotice = BuildNotice(lan.transform, "LAN status",
                R(.05f, .06f, .45f, .38f), R(.06f, .51f, .94f, .66f), system: true);
            SetNotice(lanNotice, "Для подключения введите адрес ведущего. Порт 7777.", NoticeTone.Info);
            lanAddress = MenuField(lan.transform, "Адрес", "192.168.0.121", false,
                R(.51f, .74f, .95f, .95f), R(.06f, .36f, .94f, .48f));
            lanAddress.text = PlayerPrefs.GetString("lan.address", "192.168.0.121");
            MenuButton(lan.transform, "Создать игру", true, () => LaunchIsland(1),
                R(.51f, .51f, .95f, .72f), R(.06f, .23f, .94f, .35f));
            MenuButton(lan.transform, "Подключиться", false, () => LaunchIsland(2, lanAddress.text.Trim()),
                R(.51f, .28f, .95f, .49f), R(.06f, .12f, .94f, .22f));
            MenuButton(lan.transform, "Назад", false, CloseLan,
                R(.51f, .05f, .95f, .26f), R(.06f, .01f, .94f, .11f));
            lan.SetActive(false);
        }

        private void CloseLan()
        {
            if (launchBusy || AuthBusy) return;
            SetScreen(lan, false);
            OpenMatchBrowser();
        }

        private void SetAccountSessionUi(bool active)
        {
            ApplyAccountSessionUi(active, username.transform.parent.gameObject, password.transform.parent.gameObject,
                loginButton.gameObject, registerButton.gameObject, authSessionState);
            ApplyPasswordChangeEntryUi(active, changePasswordEntryButton.gameObject, authDescription.gameObject);
            logoutButton.gameObject.SetActive(active);
            accountNetworkButton.gameObject.SetActive(active);
            if (active) creatingAccount = false;
            authTitle.text = active ? "МОЙ ПРОФИЛЬ" : "ОСТРОВ 39";
            authDescription.text = creatingAccount ? "Создание аккаунта" : "Вход в сетевую игру";
            submitAccount.gameObject.SetActive(!active);
            submitCaption.text = creatingAccount ? "Создать аккаунт" : "Войти";
            loginMarker.enabled = !creatingAccount;
            registerMarker.enabled = creatingAccount;
            loginHint.gameObject.SetActive(!active && !creatingAccount);
            confirmPassword.transform.parent.gameObject.SetActive(!active && creatingAccount);
            RefreshActionAvailability();
        }

        internal static void ApplyPasswordChangeEntryUi(bool active, GameObject entryButton, GameObject description)
        {
            if (entryButton) entryButton.SetActive(active);
            if (description) description.SetActive(!active);
        }

        private void RefreshActionAvailability()
        {
            foreach (var button in accountActions) button.interactable = !AuthBusy;
            foreach (var button in serverActions) button.interactable = !AuthBusy;
            foreach (var button in passwordActions) button.interactable = !AuthBusy;
            if (username) username.interactable = !AuthBusy;
            if (password) password.interactable = !AuthBusy;
            if (confirmPassword) confirmPassword.interactable = !AuthBusy;
            if (currentPassword) currentPassword.interactable = !AuthBusy;
            if (newPassword) newPassword.interactable = !AuthBusy;
            if (connectToIslandButton)
            {
                connectCaption.text = LocalSession.Active ? "Подключиться" : "Войти";
                connectToIslandButton.interactable = !AuthBusy && (!LocalSession.Active ||
                    CanConnectToIsland(island39Online, AuthBusy, island39Port));
            }
            if (refreshServersButton)
            {
                refreshCaption.text = LocalSession.Active ? "Обновить" : "Регистрация";
                refreshServersButton.SetGlyph(LocalSession.Active ? AccessSprite("icon_refresh") : IslandArt.NavigationGlyph("person"));
            }
        }

        private void BuildSettings()
        {
            settings = ScreenPanel("Settings");
            Backplates(settings.transform, .50f, ArtSurface.SystemPanel);
            SettingsCaption("Настройки", "pause", 46,
                R(.05f, .84f, .45f, .96f), R(.06f, .89f, .94f, .97f));
            MenuSlider("Громкость", "audio", GamePause.NormalizeVolume(PlayerPrefs.GetFloat("menu.volume", 1f)), 0f, 1f,
                value => { AudioListener.volume = value; PlayerPrefs.SetFloat("menu.volume", value); },
                value => Mathf.RoundToInt(value * 100f) + "%",
                R(.05f, .70f, .45f, .82f), R(.06f, .80f, .94f, .88f),
                R(.055f, .47f, .445f, .69f), R(.06f, .70f, .94f, .79f));
            MenuSlider("Чувствительность камеры", "camera", GamePause.NormalizeSensitivity(PlayerPrefs.GetFloat("game.sensitivity", .12f)), .04f, .35f,
                value => PlayerPrefs.SetFloat("game.sensitivity", value),
                value => value.ToString("0.00", CultureInfo.GetCultureInfo("ru-RU")),
                R(.05f, .34f, .45f, .46f), R(.06f, .61f, .94f, .69f),
                R(.055f, .11f, .445f, .33f), R(.06f, .51f, .94f, .60f));
            SettingsCaption("Качество графики", "graphics", 32,
                R(.51f, .84f, .95f, .96f), R(.06f, .44f, .94f, .49f));
            var graphics = new[] { "Низкое", "Среднее", "Высокое" };
            var qualityButtons = new IslandButton[graphics.Length];
            for (int i = 0; i < graphics.Length; i++)
            {
                int level = i;
                qualityButtons[i] = MenuButton(settings.transform, graphics[i], false, () =>
                {
                    PlayerPrefs.SetInt("game.graphics", level);
                    SelectOption(qualityButtons, graphics, level);
                }, R(.51f + i * .15f, .62f, .65f + i * .15f, .83f),
                   R(.06f + i * .30f, .34f, .34f + i * .30f, .43f), 30, surface: ArtSurface.SystemCommand);
            }
            SelectOption(qualityButtons, graphics, GamePause.NormalizeGraphicsLevel(PlayerPrefs.GetInt("game.graphics", 1)));
            SettingsCaption("Частота кадров", "fps", 32,
                R(.51f, .50f, .95f, .60f), R(.06f, .26f, .94f, .33f));
            var rates = new[] { "30 кадр/с", "60 кадр/с" };
            var rateButtons = new IslandButton[rates.Length];
            for (int i = 0; i < rates.Length; i++)
            {
                int index = i;
                rateButtons[i] = MenuButton(settings.transform, rates[i], false, () =>
                {
                    int rate = index == 0 ? 30 : 60;
                    PlayerPrefs.SetInt("game.fps", rate);
                    Application.targetFrameRate = rate;
                    SelectOption(rateButtons, rates, index);
                }, R(.51f + i * .23f, .27f, .72f + i * .23f, .48f),
                   R(.06f + i * .45f, .16f, .49f + i * .45f, .25f), surface: ArtSurface.SystemCommand);
            }
            SelectOption(rateButtons, rates, GamePause.NormalizeFrameRate(PlayerPrefs.GetInt("game.fps", 30)) == 60 ? 1 : 0);
            MenuButton(settings.transform, "Сохранить", true, () => { PlayerPrefs.Save(); ShowSettings(false); },
                R(.51f, .04f, .95f, .25f), R(.06f, .02f, .94f, .14f),
                icon: "save", surface: ArtSurface.Primary, customIcon: IslandArt.SystemGlyph("save"));
            settings.SetActive(false);
        }

        private static void SelectOption(IslandButton[] buttons, string[] titles, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var text = button.GetComponentInChildren<Text>(true);
                text.text = titles[i];
                button.ApplyArt(text, ArtSurface.SystemCommand, i == selected);
            }
        }

        private Text SettingsCaption(string title, string glyph, int size, Rect wide, Rect narrow)
        {
            var row = Panel(settings.transform, title, Color.clear);
            row.raycastTarget = false;
            Place(row.rectTransform, wide, narrow, layoutContent: true);
            var icon = Panel(row.transform, "Icon", IslandTheme.Accent);
            icon.sprite = IslandArt.SystemGlyph(glyph);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            SetRect(icon.rectTransform, R(0f, .08f, .13f, .92f));
            var text = Label(row.transform, title, Mathf.Min(size, 22), true, TextAnchor.MiddleLeft);
            SetRect(text.rectTransform, R(.15f, 0f, 1f, 1f));
            return text;
        }

        private void MenuSlider(string title, string glyph, float value, float min, float max, UnityAction<float> apply,
            System.Func<float, string> format, Rect wideLabel, Rect narrowLabel, Rect wideTrack, Rect narrowTrack)
        {
            var label = SettingsCaption(title + " · " + format(value), glyph, 30, wideLabel, narrowLabel);
            var root = Panel(settings.transform, title, IslandTheme.Surface);
            Place(root.rectTransform, wideTrack, narrowTrack, true);
            IslandArt.StyleImage(root, ArtSurface.SystemPanel);
            var track = Panel(root.transform, "Track", IslandTheme.Border);
            SetRect(track.rectTransform, R(.07f, .472f, .93f, .528f));
            track.raycastTarget = false;
            IslandArt.StyleImage(track, ArtSurface.SystemTrack);
            var fill = Panel(track.transform, "Fill", IslandTheme.Accent);
            IslandArt.StyleImage(fill, ArtSurface.SystemFill);
            fill.raycastTarget = false;
            var travel = Panel(root.transform, "Travel", Color.clear);
            SetRect(travel.rectTransform, R(.07f, .10f, .93f, .90f));
            travel.raycastTarget = false;
            var handle = Panel(travel.transform, "Handle", IslandTheme.Primary);
            SetRect(handle.rectTransform, R(0f, 0f, 0f, 1f));
            handle.rectTransform.sizeDelta = new Vector2(32f, 0f);
            handle.raycastTarget = false;
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            IslandArt.StyleSelectable(slider, handle, ArtSurface.SystemDial);
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => { label.text = title + " · " + format(v); apply(v); });
        }

        private void ShowSettings(bool show)
        {
            SetScreen(home, !show);
            SetScreen(settings, show);
        }

        private void BuildLoading()
        {
            var loading = Panel(safe, "Loading", IslandTheme.Panel);
            IslandArt.StyleImage(loading, ArtSurface.SystemPanel);
            loadingPanel = loading.gameObject;
            loadingCompass = Panel(loadingPanel.transform, "Compass", Color.white);
            loadingCompass.sprite = SystemArtwork.Compass;
            loadingCompass.preserveAspect = true;
            loadingCompass.raycastTarget = false;
            Place(loadingCompass.rectTransform, R(.30f, .40f, .70f, .91f), R(.12f, .50f, .88f, .90f));
            loadingRing = Panel(loadingCompass.transform, "Activity", IslandTheme.Accent);
            loadingRing.sprite = IslandArt.SystemGlyph("waiting");
            loadingRing.preserveAspect = true;
            loadingRing.raycastTarget = false;
            SetRect(loadingRing.rectTransform, R(.39f, .39f, .61f, .61f));
            loadingStatus = MenuText(loadingPanel.transform, "Загрузка острова…", 44, true,
                R(.15f, .25f, .85f, .39f), R(.08f, .33f, .92f, .49f), TextAnchor.MiddleCenter);
            var track = Panel(loadingPanel.transform, "Progress", IslandTheme.Surface);
            Place(track.rectTransform, R(.18f, .16f, .82f, .21f), R(.10f, .24f, .90f, .28f));
            IslandArt.StyleImage(track, ArtSurface.SystemTrack);
            var fill = Panel(track.transform, "Fill", IslandTheme.Accent);
            IslandArt.StyleImage(fill, ArtSurface.SystemFill);
            loadingFill = fill.rectTransform;
            SetLoadingProgress(0f);
            loadingPanel.SetActive(false);
        }

        private void SetLoadingProgress(float progress)
        {
            if (loadingStatus) loadingStatus.text = "Загрузка острова… " + Mathf.RoundToInt(progress * 100f) + "%";
            loadingTarget = Mathf.Clamp01(progress);
            if (loadingFill && loadingTarget == 0f) SetRect(loadingFill, R(0f, 0f, 0f, 1f));
        }

        private void Update()
        {
            AnimateBackdrop();
            AnimateNotice(authNotice);
            AnimateNotice(serverNotice);
            AnimateNotice(passwordNotice);
            AnimateNotice(homeNotice);
            AnimateNotice(lanNotice);
            if (loadingFill && loadingPanel.activeSelf)
            {
                SetRect(loadingFill, R(0f, 0f, loadingMeter.Sample(loadingTarget, Time.unscaledTime, true), 1f));
                loadingRing.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(Time.unscaledTime * 180f, 360f));
            }
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && !AuthBusy && !launchBusy && IsInteractive(auth))
            {
                if (keyboard.escapeKey.wasPressedThisFrame) CloseAccess();
                else if (!LocalSession.Active)
                {
                    bool next = keyboard.tabKey.wasPressedThisFrame;
                    bool submit = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                    if ((next || submit) && username.isFocused) password.ActivateInputField();
                    else if ((next || submit) && password.isFocused && creatingAccount) confirmPassword.ActivateInputField();
                    else if (next) username.ActivateInputField();
                    else if (submit && !string.IsNullOrEmpty(password.text) &&
                        UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject?.GetComponent<Button>() == null)
                        StartCoroutine(Authenticate(creatingAccount));
                }
            }
            else if (!AuthBusy && !launchBusy && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsInteractive(passwordScreen)) ClosePassword();
                else if (IsInteractive(settings)) { PlayerPrefs.Save(); ShowSettings(false); }
                else if (IsInteractive(lan)) CloseLan();
                else if (IsInteractive(servers)) CloseServers();
            }
            if (safe && (lastScreenSize != new Vector2Int(Screen.width, Screen.height) || lastSafe != Screen.safeArea))
                UpdateLayout();
        }

        private void UpdateLayout()
        {
            int width = Screen.width, height = Screen.height;
            if (width <= 0 || height <= 0) return;
            lastScreenSize = new Vector2Int(width, height);
            lastSafe = Screen.safeArea;
            Rect area = IslandSafeArea.Resolve(lastSafe, width, height);
            SetRect(safe, R(area.xMin / width, area.yMin / height, area.xMax / width, area.yMax / height));
            bool wide = UseWideLayout(area);
            scaler.scaleFactor = Mathf.Max(.64f, IslandSafeArea.MenuScale(area, wide));
            ApplyLayout(wide, area);
        }

        private static bool UseWideLayout(Rect area) => area.width >= area.height;

        private void ApplyLayout(bool wide, Rect area)
        {
            float scale = Mathf.Max(.64f, IslandSafeArea.MenuScale(area, wide));
            // Profile and settings live in the header. Only game modes share
            // the lower thumb zone. On short screens reserve every tap target first.
            float gap = Mathf.Min(10f * scale, area.height * .025f);
            float stackWidth = Mathf.Min(area.width * (wide ? .45f : .87f),
                Mathf.Max(248f, (wide ? 346f : 558f) * scale));
            float stackLeft = wide ? area.width * .948f - stackWidth : (area.width - stackWidth) * .5f;
            float utility = Mathf.Max(48f, (wide ? 50f : 82f) * scale);
            float bottom = area.height * (wide ? .066f : .151f);
            float top = area.height * (wide ? .95f : .956f) - utility;
            float room = (wide ? top - gap : area.height * .55f) - bottom - 2f * gap;
            float row = Mathf.Clamp((wide ? 62f : 102f) * scale, 48f, Mathf.Max(48f, room / 3.32f));
            float play = Mathf.Min(row * 1.32f, room - 2f * row);
            float formWidth = wide ? Mathf.Min(area.width, Mathf.Max(540f, 940f * scale)) : area.width;
            float formHeight = wide ? Mathf.Min(area.height, Mathf.Max(256f, 414f * scale)) : area.height;
            foreach (var element in elements)
            {
                Rect frame = wide ? element.Wide : element.Narrow;
                if (wide && auth && element.Transform.parent == auth.transform)
                {
                    float w = Mathf.Min(area.width, Mathf.Max(520f, 784f * scale));
                    float h = Mathf.Min(area.height, Mathf.Max(240f, 346f * scale));
                    frame = new Rect(.5f + (frame.x - .5f) * w / area.width,
                        .5f + (frame.y - .5f) * h / area.height,
                        frame.width * w / area.width, frame.height * h / area.height);
                }
                else if (home && element.Transform.parent == home.transform)
                {
                    if (element.TouchTarget)
                    {
                        int lane = Mathf.RoundToInt(frame.yMin * 4f);
                        float y = lane == 0 ? top : bottom + (lane - 1) * (row + gap);
                        float height = lane == 0 ? utility : lane == 3 ? play : row;
                        float left = stackLeft + frame.xMin * stackWidth + (frame.xMin > 0f ? gap * .5f : 0f);
                        float right = stackLeft + frame.xMax * stackWidth - (frame.xMax < 1f ? gap * .5f : 0f);
                        frame = R(left / area.width, y / area.height, right / area.width, (y + height) / area.height);
                    }
                }
                else if (wide)
                {
                    frame = new Rect(.5f + (frame.x - .5f) * formWidth / area.width,
                        .5f + (frame.y - .5f) * formHeight / area.height,
                        frame.width * formWidth / area.width, frame.height * formHeight / area.height);
                }
                SetRect(element.Transform, frame);
            }
        }

        private void Place(RectTransform target, Rect wide, Rect narrow, bool touchTarget = false, bool layoutContent = false)
        {
            elements.Add(new MenuElement { Transform = target, Wide = wide, Narrow = narrow, TouchTarget = touchTarget, LayoutContent = layoutContent });
            SetRect(target, wide);
        }

        private static void SetRect(RectTransform target, Rect rect)
        {
            target.anchorMin = rect.min;
            target.anchorMax = rect.max;
            target.offsetMin = target.offsetMax = Vector2.zero;
        }

        private static Image Panel(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            SetRect(image.rectTransform, R(0f, 0f, 1f, 1f));
            image.color = color;
            if (color == IslandTheme.Panel) IslandTheme.StylePanel(image);
            else if (color == IslandTheme.Surface) IslandTheme.StylePanel(image, ArtSurface.Card);
            return image;
        }

        private static Text Label(Transform parent, string value, int size, bool emphasis, TextAnchor alignment)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>();
            SetRect(text.rectTransform, R(0f, 0f, 1f, 1f));
            text.text = value;
            text.alignment = alignment;
            IslandTheme.StyleText(text, size, emphasis);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(size, 14);
            text.resizeTextMaxSize = size;
            return text;
        }

        private Text MenuText(Transform parent, string value, int size, bool emphasis, Rect wide, Rect narrow,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = Label(parent, value, parent == home.transform ? size : Mathf.Min(size, emphasis ? 29 : 21), emphasis, alignment);
            Place(text.rectTransform, wide, narrow);
            return text;
        }

        private IslandButton MenuButton(Transform parent, string title, bool primary, UnityAction action, Rect wide, Rect narrow, int size = 36, string icon = null, ArtSurface? surface = null, bool stackedIcon = false, Sprite customIcon = null)
        {
            bool homeAction = home && parent == home.transform;
            if (!homeAction) size = Mathf.Min(size, 21);
            var image = Panel(parent, title, IslandTheme.Secondary);
            Place(image.rectTransform, wide, narrow, true);
            var button = image.gameObject.AddComponent<IslandButton>();
            var text = Label(image.transform, title, size, true, TextAnchor.MiddleCenter);
            text.rectTransform.offsetMin = new Vector2(6f, 2f);
            text.rectTransform.offsetMax = new Vector2(-6f, -2f);
            Image glyph = null;
            if (icon != null)
            {
                glyph = Panel(image.transform, "Icon", Color.white);
                SetRect(glyph.rectTransform, stackedIcon ? R(.35f, .47f, .65f, .86f) : R(.06f, .24f, .24f, .76f));
                if (customIcon)
                {
                    glyph.sprite = customIcon;
                    glyph.preserveAspect = true;
                    glyph.raycastTarget = false;
                    glyph.color = IslandTheme.TextColor;
                }
                else IslandArt.StyleIcon(glyph, icon, IslandTheme.TextColor);
                if (!homeAction && !customIcon && (surface == ArtSurface.MenuPrimary || surface == ArtSurface.MenuSecondary))
                {
                    var menuGlyph = MenuSprite("icon_" + icon);
                    if (menuGlyph) glyph.sprite = menuGlyph;
                }
                SetRect(text.rectTransform, stackedIcon ? R(.06f, .08f, .94f, .42f) : R(.25f, .02f, .95f, .98f));
            }
            if (glyph && !homeAction && !stackedIcon)
            {
                SetRect(glyph.rectTransform, R(.05f, .285f, .195f, .715f));
                SetRect(text.rectTransform, R(.219f, .055f, .962f, .945f));
                text.resizeTextMinSize = 12;
            }
            if (homeAction)
            {
                text.alignment = TextAnchor.MiddleLeft;
                bool utility = wide.width < .75f;
                text.resizeTextMinSize = utility ? 12 : 14;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                SetRect(text.rectTransform, utility ? R(.265f, .06f, .978f, .94f)
                    : primary ? R(.2f, .398f, .852f, .942f) : R(.2f, .06f, .857f, .94f));
                if (glyph) SetRect(glyph.rectTransform, utility ? R(.072f, .27f, .213f, .73f)
                    : R(.054f, .247f, .146f, .753f));
            }
            button.ApplyArt(text, surface ?? (primary ? ArtSurface.Primary : ArtSurface.Secondary), glyph: glyph);
            button.onClick.AddListener(action);
            return button;
        }

        private InputField MenuField(Transform parent, string title, string hint, bool secret, Rect wide, Rect narrow)
        {
            var row = Panel(parent, title, Color.clear);
            row.raycastTarget = false;
            Place(row.rectTransform, wide, narrow, true);
            var label = Label(row.transform, title, 30, true, TextAnchor.MiddleLeft);
            SetRect(label.rectTransform, R(0f, 0f, .25f, 1f));
            var image = Panel(row.transform, "Input", IslandTheme.Surface);
            SetRect(image.rectTransform, R(.27f, 0f, 1f, 1f));
            var field = image.gameObject.AddComponent<InputField>();
            IslandTheme.StyleField(field, image);
            var text = Label(image.transform, "", 32, false, TextAnchor.MiddleLeft);
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            text.rectTransform.offsetMin = new Vector2(10f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
            field.textComponent = text;
            var placeholder = Label(image.transform, hint, 28, false, TextAnchor.MiddleLeft);
            placeholder.color = IslandTheme.MutedText;
            placeholder.rectTransform.offsetMin = text.rectTransform.offsetMin;
            placeholder.rectTransform.offsetMax = text.rectTransform.offsetMax;
            field.placeholder = placeholder;
            field.contentType = secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

#if UNITY_EDITOR
        internal static void CheckResponsiveLayout()
        {
            var root = new GameObject("Проверка меню", typeof(RectTransform));
            root.SetActive(false);
            try
            {
                var menu = root.AddComponent<MainMenu>();
                menu.safe = root.GetComponent<RectTransform>();
                menu.BuildMenuBackdrop(root.transform);
                menu.BuildScreens();
                menu.CheckHomeArtwork(root.transform);
                menu.CheckAccessArtwork();
                menu.CheckSystemArtwork();
                menu.CheckWorldConnectionFlow();
                if (!Application.isPlaying && !LocalSession.Active) menu.CheckGuestNavigation();
                foreach (var screen in new[] { menu.home, menu.lan, menu.servers, menu.auth, menu.passwordScreen, menu.settings, menu.loadingPanel })
                    screen.SetActive(true);
                foreach (bool activeSession in new[] { false, true })
                {
                    menu.SetAccountSessionUi(activeSession);
                    if (menu.username.transform.parent.gameObject.activeSelf == activeSession ||
                        menu.password.transform.parent.gameObject.activeSelf == activeSession ||
                        menu.loginButton.gameObject.activeSelf == activeSession ||
                        menu.registerButton.gameObject.activeSelf == activeSession ||
                        menu.authSessionState.activeSelf != activeSession ||
                        menu.logoutButton.gameObject.activeSelf != activeSession ||
                        menu.accountNetworkButton.gameObject.activeSelf != activeSession ||
                        menu.changePasswordEntryButton.gameObject.activeSelf != activeSession ||
                        menu.authDescription.gameObject.activeSelf == activeSession)
                        throw new System.InvalidOperationException("Форма профиля не соответствует состоянию сессии");
                    foreach (var area in new[] { new Rect(0, 0, 480, 240), new Rect(24, 12, 520, 280),
                        new Rect(40, 0, 764, 390), new Rect(80, 20, 2140, 1060),
                        new Rect(62, 28, 1092, 504), new Rect(12, 28, 1114, 504),
                        new Rect(12, 22, 1000, 734), new Rect(0, 0, 896, 414),
                        new Rect(0, 0, 480, 480), new Rect(62, 21, 2336, 1059),
                        new Rect(0, 0, 320, 568), new Rect(0, 30, 390, 844) })
                        menu.CheckLayout(area);
                }
                menu.creatingAccount = true;
                menu.SetAccountSessionUi(false);
                if (!menu.confirmPassword.transform.parent.gameObject.activeSelf || !menu.submitAccount.gameObject.activeSelf ||
                    menu.loginHint.gameObject.activeSelf || !menu.registerMarker.enabled)
                    throw new System.InvalidOperationException("Неверное состояние регистрации");
                menu.CheckLayout(new Rect(0,0,480,240));
                menu.CheckLayout(new Rect(0,0,320,568));
                menu.AuthBusy = true;
                if (menu.username.interactable || menu.password.interactable || menu.connectToIslandButton.interactable)
                    throw new System.InvalidOperationException("Во время запроса поля и подключение должны быть недоступны");
                foreach (var button in menu.accountActions)
                    if (button.interactable) throw new System.InvalidOperationException("Кнопка профиля активна во время запроса");
                foreach (var button in menu.serverActions)
                    if (button.interactable) throw new System.InvalidOperationException("Кнопка списка серверов активна во время запроса");
                menu.AuthBusy = false;
                if (!menu.username.interactable || !menu.password.interactable || !menu.refreshServersButton.interactable)
                    throw new System.InvalidOperationException("После запроса поля и обновление списка должны быть доступны");
            }
            finally { DestroyImmediate(root); }
        }

        private void CheckHomeArtwork(Transform backdrop)
        {
            var panorama = backdrop.Find("Background").GetComponent<Image>();
            var shade = backdrop.Find("Shade").GetComponent<Image>();
            var mark = home.transform.Find("Island Survival wordmark");
            if (!panorama.sprite || panorama.sprite != MenuSprite("panorama") || panorama.raycastTarget ||
                !shade.sprite || shade.sprite != MenuSprite("scrim") || shade.raycastTarget ||
                !menuMist || menuMist.sprite != MenuSprite("mist") || menuMist.raycastTarget ||
                !mark || !mark.GetComponent<Text>() || mark.GetComponent<Text>().raycastTarget)
                throw new System.InvalidOperationException("Не подключены художественные слои главного меню");
            var fit = panorama.GetComponent<AspectRatioFitter>();
            if (!fit || fit.aspectMode != AspectRatioFitter.AspectMode.EnvelopeParent || !mark.GetComponent<Text>().resizeTextForBestFit)
                throw new System.InvalidOperationException("Проверьте масштабирование панорамы и заголовка");
            var buttons = home.GetComponentsInChildren<IslandButton>(true);
            string[] glyphs = { "play", "map", "lan", "settings", "person" };
            if (buttons.Length != glyphs.Length)
                throw new System.InvalidOperationException("Изменилось количество действий главного меню");
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var surface = i == 0 ? ArtSurface.MenuPrimary : ArtSurface.MenuSecondary;
                var art = button.targetGraphic as Image;
                var icon = button.transform.Find("Artwork/Icon").GetComponent<Image>();
                if (!art || art.sprite != IslandArt.Sprite(surface) || art.raycastTarget ||
                    !button.GetComponent<Image>().raycastTarget || icon.sprite != IslandArt.NavigationGlyph(glyphs[i]) || icon.raycastTarget ||
                    button.spriteState.pressedSprite != IslandArt.Sprite(surface, ArtState.Pressed) ||
                    button.spriteState.highlightedSprite != IslandArt.Sprite(surface, ArtState.Active) ||
                    button.spriteState.disabledSprite != IslandArt.Sprite(surface, ArtState.Disabled))
                    throw new System.InvalidOperationException("Не подключены состояния кнопки: " + button.name);
            }
        }

        private void CheckSystemArtwork()
        {
            foreach (var slider in settings.GetComponentsInChildren<Slider>(true))
            {
                var image = slider.targetGraphic as Image;
                if (!image || image.sprite != IslandArt.Sprite(ArtSurface.SystemDial) ||
                    slider.spriteState.pressedSprite != IslandArt.Sprite(ArtSurface.SystemDial, ArtState.Pressed) ||
                    slider.spriteState.disabledSprite != IslandArt.Sprite(ArtSurface.SystemDial, ArtState.Disabled) ||
                    slider.fillRect.GetComponent<Image>().sprite != IslandArt.Sprite(ArtSurface.SystemFill))
                    throw new System.InvalidOperationException("Не подключены регуляторы настроек");
            }
            if (settings.GetComponentsInChildren<Slider>(true).Length != 2 ||
                settings.GetComponentsInChildren<IslandButton>(true).Length != 6 ||
                !loadingCompass || loadingCompass.sprite != SystemArtwork.Compass || loadingCompass.raycastTarget ||
                !loadingRing || loadingRing.raycastTarget ||
                loadingFill.GetComponent<Image>().sprite != IslandArt.Sprite(ArtSurface.SystemFill))
                throw new System.InvalidOperationException("Неверное оформление настроек или загрузки");
            foreach (var notice in new[] { homeNotice, lanNotice })
            {
                foreach (NoticeTone tone in System.Enum.GetValues(typeof(NoticeTone)))
                {
                    SetNotice(notice, "Проверка оформления", tone);
                    if (notice.Plate.sprite != IslandArt.Sprite(SystemArtwork.NoticeSurface(tone)) ||
                        notice.Icon.sprite != SystemArtwork.NoticeIcon(tone) || notice.Icon.raycastTarget)
                        throw new System.InvalidOperationException("Не подключено состояние уведомления");
                }
            }
        }

        // Exercise the listeners on the actual menu hierarchy without an API call.
        private void CheckGuestNavigation()
        {
            home.transform.Find("Новый матч").GetComponent<IslandButton>().onClick.Invoke();
            if (home.activeSelf || !servers.activeSelf || auth.activeSelf || island39Online ||
                !connectToIslandButton.interactable || connectCaption.text != "Войти" ||
                refreshCaption.text != "Регистрация")
                throw new System.InvalidOperationException("Гостю нужен список серверов с выбором входа или регистрации.");

            connectToIslandButton.onClick.Invoke();
            if (servers.activeSelf || !auth.activeSelf || creatingAccount || !loginMarker.enabled)
                throw new System.InvalidOperationException("Перед подключением гостю требуется вход.");
            CloseAccess();
            if (!servers.activeSelf || auth.activeSelf || home.activeSelf)
                throw new System.InvalidOperationException("Из формы входа нужно вернуться к выбору сервера.");

            refreshServersButton.onClick.Invoke();
            if (servers.activeSelf || !auth.activeSelf || !creatingAccount ||
                !confirmPassword.transform.parent.gameObject.activeSelf || !registerMarker.enabled)
                throw new System.InvalidOperationException("Из списка серверов должна открываться регистрация.");
            CloseAccess();
            CloseServers();
            if (!home.activeSelf || servers.activeSelf || auth.activeSelf)
                throw new System.InvalidOperationException("Из списка серверов нужно вернуться в главное меню.");
        }

        private void CheckWorldConnectionFlow()
        {
            // The free LAN sandbox must offer both world creation (host) and
            // connection (join) without a registered account or an API.
            var lanButtons = lan ? lan.GetComponentsInChildren<IslandButton>(true) : new IslandButton[0];
            if (!System.Array.Exists(lanButtons, button => button != null && button.name == "Создать игру"))
                throw new System.InvalidOperationException("Локальная песочница должна предлагать «Создать игру»");
            if (!System.Array.Exists(lanButtons, button => button != null && button.name == "Подключиться"))
                throw new System.InvalidOperationException("Локальная песочница должна предлагать «Подключиться»");
            if (!lanAddress)
                throw new System.InvalidOperationException("Локальная песочница должна содержать поле адреса ведущего");

            // The network server list connects without typing an address: the
            // host and port come from the API status, never from a manual field.
            if (servers && servers.GetComponentInChildren<InputField>(true))
                throw new System.InvalidOperationException("Список серверов не должен требовать ручного ввода адреса");
            var serverButtons = servers ? servers.GetComponentsInChildren<IslandButton>(true) : new IslandButton[0];
            if (!System.Array.Exists(serverButtons, button => button != null && button.name == "Подключиться"))
                throw new System.InvalidOperationException("Список серверов должен содержать кнопку «Подключиться»");
            if (!System.Array.Exists(serverButtons, button => button != null && button.name == "Обновить"))
                throw new System.InvalidOperationException("Список серверов должен содержать кнопку «Обновить»");
        }

        private void CheckLayout(Rect area)
        {
            ApplyLayout(UseWideLayout(area), area);
            for (int i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                var rect = Rect.MinMaxRect(element.Transform.anchorMin.x, element.Transform.anchorMin.y,
                    element.Transform.anchorMax.x, element.Transform.anchorMax.y);
                if (rect.xMin < 0f || rect.yMin < 0f || rect.xMax > 1f || rect.yMax > 1f)
                    throw new System.InvalidOperationException("Элемент меню выходит за Safe Area: " + element.Transform.name);
                if (element.TouchTarget)
                {
                    var input = element.Transform.GetComponentInChildren<InputField>(true);
                    float width = rect.width * area.width;
                    if (input)
                    {
                        var inputRect = (RectTransform)input.transform;
                        width *= inputRect.anchorMax.x - inputRect.anchorMin.x;
                    }
                    if (width < 47.99f || rect.height * area.height < 47.99f)
                        throw new System.InvalidOperationException("Малая зона нажатия: " + element.Transform.name);
                }
                if (!element.Transform.gameObject.activeSelf || !element.TouchTarget && !element.LayoutContent && !element.Transform.GetComponent<Text>()) continue;
                for (int j = i + 1; j < elements.Count; j++)
                {
                    var other = elements[j];
                    if (element.Transform.parent != other.Transform.parent || !other.Transform.gameObject.activeSelf ||
                        !other.TouchTarget && !other.LayoutContent && !other.Transform.GetComponent<Text>()) continue;
                    Rect bounds = Rect.MinMaxRect(other.Transform.anchorMin.x, other.Transform.anchorMin.y,
                        other.Transform.anchorMax.x, other.Transform.anchorMax.y);
                    if (Mathf.Min(rect.xMax, bounds.xMax) - Mathf.Max(rect.xMin, bounds.xMin) > .0001f &&
                        Mathf.Min(rect.yMax, bounds.yMax) - Mathf.Max(rect.yMin, bounds.yMin) > .0001f)
                        throw new System.InvalidOperationException("Элементы меню перекрываются: " + element.Transform.name + " / " + other.Transform.name);
                }
            }
        }
#endif
    }
}
