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

        private static Sprite MenuSprite(string name) => Resources.Load<Sprite>("IslandUI/Menu/" + name);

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
            shade.color = new Color(1f, 1f, 1f, .32f);
            shade.raycastTarget = false;
        }

        private void BuildHome()
        {
            home = ScreenPanel("Home");

            // A restrained navigation plate keeps the scenic side of the menu visible.
            var navigationPlate = Panel(home.transform, "Navigation plate", IslandTheme.Panel);
            navigationPlate.color = IslandTheme.WithAlpha(IslandTheme.Overlay, .88f);
            navigationPlate.raycastTarget = false;
            IslandArt.StyleImage(navigationPlate, ArtSurface.SystemPanel);
            Place(navigationPlate.rectTransform, R(.69f, .105f, .975f, .895f), R(.035f, .105f, .965f, .66f));

            var mark = MenuSprite("wordmark");
            if (!mark) mark = Resources.Load<Sprite>("IslandUI/Art/Brand/logo_ru");
            if (mark)
            {
                var title = Panel(home.transform, "Island Survival wordmark", Color.white);
                title.sprite = mark;
                title.preserveAspect = true;
                title.raycastTarget = false;
                Place(title.rectTransform, R(.045f, .70f, .40f, .91f), R(.10f, .72f, .90f, .91f));
            }
            else
                MenuText(home.transform, "ОСТРОВ 39", 52, true,
                    R(.055f, .74f, .43f, .88f), R(.08f, .72f, .92f, .90f));
            MenuText(home.transform, "ВЫЖИВИ. ПОСТРОЙ. ОСТАНЬСЯ.", 15, false,
                R(.065f, .65f, .43f, .71f), R(.08f, .66f, .92f, .71f));

            homeNotice = BuildNotice(home.transform, "Home status",
                R(.055f, .044f, .40f, .12f), R(.06f, .025f, .94f, .10f), system: true);
            SetNotice(homeNotice, "Офлайн можно играть без входа.", NoticeTone.Info);

            MenuButton(home.transform, "Одиночная игра", true, () => LaunchIsland(0),
                R(.715f, .69f, .955f, .785f), R(.10f, .535f, .90f, .625f), 18, "play", ArtSurface.MenuPrimary);
            MenuButton(home.transform, "Сетевая игра", false, OpenNetworkServers,
                R(.715f, .575f, .955f, .67f), R(.10f, .425f, .90f, .515f), 18, "network", ArtSurface.MenuSecondary);
            MenuButton(home.transform, "Локальная песочница", false, () => { SetScreen(home, false); SetScreen(lan, true); },
                R(.715f, .46f, .955f, .555f), R(.10f, .315f, .90f, .405f), 18, "lan", ArtSurface.MenuSecondary);
            MenuButton(home.transform, "Настройки", false, () => ShowSettings(true),
                R(.715f, .345f, .955f, .44f), R(.10f, .205f, .48f, .295f), 16, "settings", ArtSurface.MenuSecondary);
            MenuButton(home.transform, "Профиль", false, OpenAuth,
                R(.715f, .23f, .955f, .325f), R(.52f, .205f, .90f, .295f), 16, "person", ArtSurface.MenuSecondary);
        }

        private void AnimateBackdrop()
        {
            if (!menuMist) return;
            float phase = Time.unscaledTime * .15f;
            float drift = Mathf.Sin(phase) * .045f;
            var parent = (RectTransform)menuMist.rectTransform.parent;
            menuMist.rectTransform.anchoredPosition = Vector2.right * (parent.rect.width * drift);
            menuMist.color = IslandTheme.WithAlpha(Color.white, .72f + .18f * Mathf.Cos(phase));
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
            MenuButton(lan.transform, "Назад", false, () => { SetScreen(lan, false); SetScreen(home, true); },
                R(.51f, .05f, .95f, .26f), R(.06f, .01f, .94f, .11f));
            lan.SetActive(false);
        }

        private void SetAccountSessionUi(bool active)
        {
            ApplyAccountSessionUi(active, username.transform.parent.gameObject, password.transform.parent.gameObject,
                loginButton.gameObject, registerButton.gameObject, authSessionState);
            ApplyPasswordChangeEntryUi(active, changePasswordEntryButton.gameObject, authDescription.gameObject);
            logoutButton.gameObject.SetActive(active);
            accountNetworkButton.gameObject.SetActive(active);
            authTitle.text = active ? "Профиль" : "Вход и регистрация";
            authDescription.text = active
                ? "Защищённое подключение к острову 39."
                : "Логин: латиница, цифры, дефис или подчёркивание. Пароль: от 10 до 128 символов.";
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
            if (currentPassword) currentPassword.interactable = !AuthBusy;
            if (newPassword) newPassword.interactable = !AuthBusy;
            if (connectToIslandButton)
                connectToIslandButton.interactable = LocalSession.Active && CanConnectToIsland(island39Online, AuthBusy, island39Port);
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
            MenuButton(settings.transform, "Сохранить и назад", true, () => { PlayerPrefs.Save(); ShowSettings(false); },
                R(.51f, .04f, .95f, .25f), R(.06f, .02f, .94f, .14f),
                icon: "save", surface: ArtSurface.SystemCommand, customIcon: IslandArt.SystemGlyph("save"));
            settings.SetActive(false);
        }

        private static void SelectOption(IslandButton[] buttons, string[] titles, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var text = button.GetComponentInChildren<Text>(true);
                text.text = (i == selected ? "✓ " : "") + titles[i];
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
            var text = Label(row.transform, title, size, true, TextAnchor.MiddleLeft);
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
            SetRect(track.rectTransform, R(.07f, .39f, .93f, .61f));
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
            handle.rectTransform.sizeDelta = new Vector2(52f, 0f);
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
            scaler.scaleFactor = IslandSafeArea.MenuScale(area, wide);
            ApplyLayout(wide, area.height);
        }

        private static bool UseWideLayout(Rect area) => area.width >= area.height;

        private void ApplyLayout(bool wide, float height)
        {
            foreach (var element in elements)
            {
                Rect frame = wide ? element.Wide : element.Narrow;
                if (wide && home && element.Transform.parent == home.transform)
                {
                    bool compact = height >= 450f;
                    if (element.TouchTarget)
                    {
                        int row = element.Wide.yMin > .66f ? 0 : element.Wide.yMin > .55f ? 1 :
                            element.Wide.yMin > .44f ? 2 : element.Wide.yMin > .32f ? 3 : 4;
                        float h = compact ? Mathf.Max(.066f, 48.5f / height) : Mathf.Max(.14f, 48.5f / height);
                        float top = compact ? .79f : .965f;
                        float y = top - row * (h + .018f);
                        float left = .715f, right = .955f;
                        if (row == 3 || row == 4)
                        {
                            float mid = (left + right) * .5f;
                            if (element.Wide.xMin < .8f) right = mid - .006f;
                            else left = mid + .006f;
                        }
                        frame = R(left, y - h, right, y);
                    }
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
            text.resizeTextMinSize = Mathf.Min(size, 18);
            text.resizeTextMaxSize = size;
            return text;
        }

        private Text MenuText(Transform parent, string value, int size, bool emphasis, Rect wide, Rect narrow,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = Label(parent, value, size, emphasis, alignment);
            Place(text.rectTransform, wide, narrow);
            return text;
        }

        private IslandButton MenuButton(Transform parent, string title, bool primary, UnityAction action, Rect wide, Rect narrow, int size = 36, string icon = null, ArtSurface? surface = null, bool stackedIcon = false, Sprite customIcon = null)
        {
            bool homeAction = home && parent == home.transform;
            if (homeAction) { size = stackedIcon ? 18 : 22; stackedIcon = false; }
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
                if (!customIcon && (surface == ArtSurface.MenuPrimary || surface == ArtSurface.MenuSecondary))
                {
                    var menuGlyph = MenuSprite("icon_" + icon);
                    if (menuGlyph) glyph.sprite = menuGlyph;
                }
                SetRect(text.rectTransform, stackedIcon ? R(.06f, .08f, .94f, .42f) : R(.25f, .02f, .95f, .98f));
            }
            if (homeAction)
            {
                text.alignment = TextAnchor.MiddleLeft;
                text.fontStyle = FontStyle.Normal;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                SetRect(text.rectTransform, R(.215f,.09f,.975f,.91f));
                if (glyph) SetRect(glyph.rectTransform, R(.046f,.20f,.17f,.80f));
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
                        new Rect(12, 22, 1000, 734),
                        new Rect(0, 0, 320, 568), new Rect(0, 30, 390, 844) })
                        menu.CheckLayout(area);
                }
                menu.AuthBusy = true;
                if (menu.username.interactable || menu.password.interactable || menu.connectToIslandButton.interactable)
                    throw new System.InvalidOperationException("Во время запроса поля и подключение должны быть недоступны");
                foreach (var button in menu.accountActions)
                    if (button.interactable) throw new System.InvalidOperationException("Кнопка профиля активна во время запроса");
                foreach (var button in menu.serverActions)
                    if (button.interactable) throw new System.InvalidOperationException("Кнопка списка серверов активна во время запроса");
                menu.AuthBusy = false;
                if (!menu.username.interactable || !menu.password.interactable || !menu.serverActions[1].interactable)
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
                !mark || mark.GetComponent<Image>().sprite != MenuSprite("wordmark") || mark.GetComponent<Image>().raycastTarget)
                throw new System.InvalidOperationException("Не подключены художественные слои главного меню");
            var fit = panorama.GetComponent<AspectRatioFitter>();
            if (!fit || fit.aspectMode != AspectRatioFitter.AspectMode.EnvelopeParent || !mark.GetComponent<Image>().preserveAspect)
                throw new System.InvalidOperationException("Пропорции панорамы или логотипа не сохраняются");
            var buttons = home.GetComponentsInChildren<IslandButton>(true);
            string[] glyphs = { "play", "network", "lan", "settings", "person" };
            if (buttons.Length != glyphs.Length)
                throw new System.InvalidOperationException("Изменилось количество действий главного меню");
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var surface = i == 0 ? ArtSurface.MenuPrimary : ArtSurface.MenuSecondary;
                var art = button.targetGraphic as Image;
                var icon = button.transform.Find("Artwork/Icon").GetComponent<Image>();
                if (!art || art.sprite != IslandArt.Sprite(surface) || art.raycastTarget ||
                    !button.GetComponent<Image>().raycastTarget || icon.sprite != MenuSprite("icon_" + glyphs[i]) || icon.raycastTarget ||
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
            if (!System.Array.Exists(serverButtons, button => button != null && button.name == "Обновить список"))
                throw new System.InvalidOperationException("Список серверов должен содержать кнопку «Обновить список»");
        }

        private void CheckLayout(Rect area)
        {
            ApplyLayout(UseWideLayout(area), area.height);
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
