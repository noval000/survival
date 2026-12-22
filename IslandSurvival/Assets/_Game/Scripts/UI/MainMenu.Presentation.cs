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
        private GameObject home, settings, lan, servers, auth, loadingPanel;
        private Text homeStatus, loadingStatus, lanHint, serverDetails, serverStatus, authStatus, authDescription, authTitle;
        private Text authSessionState;
        private InputField lanAddress, username, password;
        private Button connectToIslandButton, loginButton, registerButton, logoutButton, accountNetworkButton;
        private readonly List<Button> accountActions = new List<Button>();
        private readonly List<Button> serverActions = new List<Button>();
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
            public bool TouchTarget;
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
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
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
            BuildSettings();
            BuildLoading();
            foreach (var screen in new[] { home, settings, lan, servers, auth, loadingPanel })
                screen.AddComponent<IslandScreenMotion>().Initialize();
            foreach (var status in new[] { homeStatus, lanHint, serverStatus, authStatus })
                status.gameObject.AddComponent<IslandStatusMotion>();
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

        private void Backplates(Transform parent, float narrowSplit)
        {
            var info = Panel(parent, "Information background", IslandTheme.Panel);
            info.raycastTarget = false;
            Place(info.rectTransform, R(.025f, .025f, .475f, .975f), R(.025f, narrowSplit, .975f, .985f));
            var actions = Panel(parent, "Controls background", IslandTheme.Panel);
            actions.raycastTarget = false;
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
            shade.raycastTarget = false;
        }

        private void BuildHome()
        {
            home = ScreenPanel("Home");
            var mark = MenuSprite("wordmark");
            if (!mark) mark = Resources.Load<Sprite>("IslandUI/Art/Brand/logo_ru");
            if (mark)
            {
                var title = Panel(home.transform, "Island Survival wordmark", Color.white);
                title.sprite = mark;
                title.preserveAspect = true;
                title.raycastTarget = false;
                Place(title.rectTransform, R(.51f, .64f, .965f, .955f), R(.09f, .75f, .91f, .98f));
            }
            else
                MenuText(home.transform, "ВЫЖИВАНИЕ НА ОСТРОВЕ\nОстров 39", 62, true,
                    R(.51f, .64f, .965f, .955f), R(.09f, .75f, .91f, .98f), TextAnchor.MiddleCenter);
            homeStatus = MenuText(home.transform, "Одиночная и локальная игра доступны без учётной записи.", 25, false,
                R(.51f, .055f, .965f, .23f), R(.06f, .635f, .94f, .745f), TextAnchor.MiddleCenter);
            var statusShadow = homeStatus.gameObject.AddComponent<Shadow>();
            statusShadow.effectColor = new Color(0f, 0f, 0f, .8f);
            statusShadow.effectDistance = new Vector2(1f, -2f);
            MenuButton(home.transform, "Одиночная игра", true, () => LaunchIsland(0),
                R(.045f, .745f, .405f, .955f), R(.06f, .48f, .94f, .62f), 35, "play", ArtSurface.MenuPrimary);
            MenuButton(home.transform, "Сетевая игра", false, OpenNetworkServers,
                R(.045f, .515f, .405f, .725f), R(.06f, .32f, .94f, .46f), 35, "network", ArtSurface.MenuSecondary);
            MenuButton(home.transform, "Локальная песочница", false, () => { SetScreen(home, false); SetScreen(lan, true); },
                R(.045f, .285f, .405f, .495f), R(.06f, .16f, .94f, .30f), 35, "lan", ArtSurface.MenuSecondary);
            MenuButton(home.transform, "Настройки", false, () => ShowSettings(true),
                R(.045f, .055f, .22f, .265f), R(.06f, .02f, .49f, .14f), 27, "settings", ArtSurface.MenuSecondary, true);
            MenuButton(home.transform, "Профиль", false, OpenAuth,
                R(.23f, .055f, .405f, .265f), R(.51f, .02f, .94f, .14f), 27, "person", ArtSurface.MenuSecondary, true);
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
            MenuText(lan.transform, "Бесплатная игра по общей местной сети. Для создания игры укажите адрес устройства, которое будет ведущим.", 30, false,
                R(.05f, .39f, .45f, .72f), R(.06f, .67f, .94f, .86f));
            lanHint = MenuText(lan.transform, "Для подключения введите адрес ведущего. Порт 7777.", 29, false,
                R(.05f, .06f, .45f, .38f), R(.06f, .51f, .94f, .66f));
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

        private void BuildAuth()
        {
            auth = ScreenPanel("Account");
            Backplates(auth.transform, .50f);
            authTitle = MenuText(auth.transform, "Вход и регистрация", 46, true,
                R(.05f, .76f, .45f, .95f), R(.06f, .87f, .94f, .97f));
            authDescription = MenuText(auth.transform, "Защищённая учётная запись острова 39.", 30, false,
                R(.05f, .47f, .45f, .75f), R(.06f, .70f, .94f, .86f));
            authStatus = MenuText(auth.transform, "", 30, false,
                R(.05f, .06f, .45f, .46f), R(.06f, .51f, .94f, .69f));
            username = MenuField(auth.transform, "Логин", "3–40 символов", false,
                R(.51f, .74f, .95f, .95f), R(.06f, .36f, .94f, .48f));
            password = MenuField(auth.transform, "Пароль", "10–128 символов", true,
                R(.51f, .51f, .95f, .72f), R(.06f, .23f, .94f, .35f));
            loginButton = MenuButton(auth.transform, "Войти", true, () => StartCoroutine(Authenticate(false)),
                R(.51f, .28f, .72f, .49f), R(.06f, .12f, .49f, .22f));
            registerButton = MenuButton(auth.transform, "Регистрация", false, () => StartCoroutine(Authenticate(true)),
                R(.74f, .28f, .95f, .49f), R(.51f, .12f, .94f, .22f));
            authSessionState = MenuText(auth.transform, "Вы вошли в учётную запись. Можно открыть список серверов.", 33, true,
                R(.51f, .51f, .95f, .95f), R(.06f, .23f, .94f, .48f));
            accountNetworkButton = MenuButton(auth.transform, "Сетевая игра", true, OpenNetworkServers,
                R(.51f, .28f, .95f, .49f), R(.06f, .12f, .94f, .22f));
            accountActions.Add(MenuButton(auth.transform, "Назад", false, () => { if (!AuthBusy) { SetScreen(auth, false); SetScreen(home, true); } },
                R(.51f, .05f, .72f, .26f), R(.06f, .01f, .49f, .11f)));
            logoutButton = MenuButton(auth.transform, "Выйти из аккаунта", false, () => StartCoroutine(Logout()),
                R(.74f, .05f, .95f, .26f), R(.51f, .01f, .94f, .11f));
            accountActions.AddRange(new[] { loginButton, registerButton, logoutButton, accountNetworkButton });
            SetAccountSessionUi(LocalSession.Active);
            auth.SetActive(false);
        }

        private void BuildServers()
        {
            servers = ScreenPanel("Servers");
            Backplates(servers.transform, .45f);
            MenuText(servers.transform, "Список серверов", 46, true,
                R(.05f, .81f, .45f, .95f), R(.06f, .87f, .94f, .97f));
            var card = Panel(servers.transform, "Island card", IslandTheme.Surface);
            card.raycastTarget = false;
            Place(card.rectTransform, R(.045f, .065f, .455f, .79f), R(.05f, .465f, .95f, .85f));
            var name = MenuText(servers.transform, "Остров 39", 48, true,
                R(.065f, .61f, .435f, .77f), R(.075f, .72f, .925f, .83f));
            name.color = IslandTheme.Accent;
            serverDetails = MenuText(servers.transform, ServerListLoadingDetails, 28, false,
                R(.065f, .45f, .435f, .60f), R(.075f, .64f, .925f, .71f));
            serverDetails.color = IslandTheme.MutedText;
            serverStatus = MenuText(servers.transform, ServerListLoadingStatus, 32, false,
                R(.065f, .08f, .435f, .44f), R(.075f, .48f, .925f, .63f));
            connectToIslandButton = MenuButton(servers.transform, "Подключиться", true, ConnectToIsland,
                R(.51f, .66f, .95f, .92f), R(.06f, .32f, .94f, .43f));
            connectToIslandButton.interactable = false;
            serverActions.Add(connectToIslandButton);
            serverActions.Add(MenuButton(servers.transform, "Обновить список", false, RefreshServerList,
                R(.51f, .37f, .95f, .63f), R(.06f, .19f, .94f, .30f)));
            serverActions.Add(MenuButton(servers.transform, "Назад", false, () => { if (!AuthBusy) { SetScreen(servers, false); SetScreen(home, true); } },
                R(.51f, .08f, .95f, .34f), R(.06f, .06f, .94f, .17f)));
            servers.SetActive(false);
        }

        private void SetAccountSessionUi(bool active)
        {
            ApplyAccountSessionUi(active, username.transform.parent.gameObject, password.transform.parent.gameObject,
                loginButton.gameObject, registerButton.gameObject, authSessionState.gameObject);
            logoutButton.gameObject.SetActive(active);
            accountNetworkButton.gameObject.SetActive(active);
            authTitle.text = active ? "Профиль" : "Вход и регистрация";
            authDescription.text = active
                ? "Защищённое подключение к острову 39."
                : "Логин: латиница, цифры, дефис или подчёркивание. Пароль: от 10 до 128 символов.";
            RefreshActionAvailability();
        }

        private void RefreshActionAvailability()
        {
            foreach (var button in accountActions) button.interactable = !AuthBusy;
            foreach (var button in serverActions) button.interactable = !AuthBusy;
            if (username) username.interactable = !AuthBusy;
            if (password) password.interactable = !AuthBusy;
            if (connectToIslandButton)
                connectToIslandButton.interactable = LocalSession.Active && CanConnectToIsland(island39Online, AuthBusy, island39Port);
        }

        private void BuildSettings()
        {
            settings = ScreenPanel("Settings");
            Backplates(settings.transform, .50f);
            MenuText(settings.transform, "Настройки", 46, true,
                R(.05f, .84f, .45f, .96f), R(.06f, .89f, .94f, .97f));
            MenuSlider("Громкость", GamePause.NormalizeVolume(PlayerPrefs.GetFloat("menu.volume", 1f)), 0f, 1f,
                value => { AudioListener.volume = value; PlayerPrefs.SetFloat("menu.volume", value); },
                value => Mathf.RoundToInt(value * 100f) + "%",
                R(.05f, .70f, .45f, .82f), R(.06f, .80f, .94f, .88f),
                R(.055f, .47f, .445f, .69f), R(.06f, .70f, .94f, .79f));
            MenuSlider("Чувствительность камеры", GamePause.NormalizeSensitivity(PlayerPrefs.GetFloat("game.sensitivity", .12f)), .04f, .35f,
                value => PlayerPrefs.SetFloat("game.sensitivity", value),
                value => value.ToString("0.00", CultureInfo.GetCultureInfo("ru-RU")),
                R(.05f, .34f, .45f, .46f), R(.06f, .61f, .94f, .69f),
                R(.055f, .11f, .445f, .33f), R(.06f, .51f, .94f, .60f));
            MenuText(settings.transform, "Качество графики", 32, true,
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
                   R(.06f + i * .30f, .34f, .34f + i * .30f, .43f), 30);
            }
            SelectOption(qualityButtons, graphics, GamePause.NormalizeGraphicsLevel(PlayerPrefs.GetInt("game.graphics", 1)));
            MenuText(settings.transform, "Частота кадров", 32, true,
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
                   R(.06f + i * .45f, .16f, .49f + i * .45f, .25f));
            }
            SelectOption(rateButtons, rates, GamePause.NormalizeFrameRate(PlayerPrefs.GetInt("game.fps", 30)) == 60 ? 1 : 0);
            MenuButton(settings.transform, "Сохранить и назад", true, () => { PlayerPrefs.Save(); ShowSettings(false); },
                R(.51f, .04f, .95f, .25f), R(.06f, .02f, .94f, .14f));
            settings.SetActive(false);
        }

        private static void SelectOption(IslandButton[] buttons, string[] titles, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var text = button.GetComponentInChildren<Text>(true);
                text.text = (i == selected ? "✓ " : "") + titles[i];
                button.ApplyArt(text, ArtSurface.Tab, i == selected);
            }
        }

        private void MenuSlider(string title, float value, float min, float max, UnityAction<float> apply,
            System.Func<float, string> format, Rect wideLabel, Rect narrowLabel, Rect wideTrack, Rect narrowTrack)
        {
            var label = MenuText(settings.transform, title + " · " + format(value), 30, false, wideLabel, narrowLabel);
            var root = Panel(settings.transform, title, IslandTheme.Surface);
            Place(root.rectTransform, wideTrack, narrowTrack, true);
            var track = Panel(root.transform, "Track", IslandTheme.Border);
            SetRect(track.rectTransform, R(.07f, .39f, .93f, .61f));
            track.raycastTarget = false;
            IslandArt.StyleImage(track, ArtSurface.Track);
            var fill = Panel(track.transform, "Fill", IslandTheme.Accent);
            IslandArt.StyleImage(fill, ArtSurface.Amber);
            fill.raycastTarget = false;
            var travel = Panel(root.transform, "Travel", Color.clear);
            SetRect(travel.rectTransform, R(.07f, .10f, .93f, .90f));
            travel.raycastTarget = false;
            var handle = Panel(travel.transform, "Handle", IslandTheme.Primary);
            SetRect(handle.rectTransform, R(0f, 0f, 0f, 1f));
            handle.rectTransform.sizeDelta = new Vector2(44f, 0f);
            handle.raycastTarget = false;
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            IslandTheme.StyleAction(slider, handle, true);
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
            loadingPanel = Panel(safe, "Loading", IslandTheme.Panel).gameObject;
            loadingStatus = MenuText(loadingPanel.transform, "Загрузка острова…", 44, true,
                R(.15f, .48f, .85f, .65f), R(.08f, .49f, .92f, .65f), TextAnchor.MiddleCenter);
            var track = Panel(loadingPanel.transform, "Progress", IslandTheme.Surface);
            Place(track.rectTransform, R(.18f, .36f, .82f, .43f), R(.10f, .39f, .90f, .44f));
            IslandArt.StyleImage(track, ArtSurface.Track);
            var fill = Panel(track.transform, "Fill", IslandTheme.Accent);
            IslandArt.StyleImage(fill, ArtSurface.Amber);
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
            if (loadingFill && loadingPanel.activeSelf)
                SetRect(loadingFill, R(0f, 0f, loadingMeter.Sample(loadingTarget, Time.unscaledTime, true), 1f));
            if (safe && (lastScreenSize != new Vector2Int(Screen.width, Screen.height) || lastSafe != Screen.safeArea))
                UpdateLayout();
        }

        private void UpdateLayout()
        {
            int width = Screen.width, height = Screen.height;
            if (width <= 0 || height <= 0) return;
            lastScreenSize = new Vector2Int(width, height);
            lastSafe = Screen.safeArea;
            Rect area = lastSafe.width > 0f && lastSafe.height > 0f ? lastSafe : new Rect(0f, 0f, width, height);
            SetRect(safe, R(area.xMin / width, area.yMin / height, area.xMax / width, area.yMax / height));
            bool wide = UseWideLayout(area);
            scaler.referenceResolution = wide ? new Vector2(1280f, 720f) : new Vector2(720f, 1280f);
            scaler.matchWidthOrHeight = wide ? 1f : 0f;
            ApplyLayout(wide);
        }

        private static bool UseWideLayout(Rect area) => area.width >= area.height;

        private void ApplyLayout(bool wide)
        {
            foreach (var element in elements)
                SetRect(element.Transform, wide ? element.Wide : element.Narrow);
        }

        private void Place(RectTransform target, Rect wide, Rect narrow, bool touchTarget = false)
        {
            elements.Add(new MenuElement { Transform = target, Wide = wide, Narrow = narrow, TouchTarget = touchTarget });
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

        private IslandButton MenuButton(Transform parent, string title, bool primary, UnityAction action, Rect wide, Rect narrow, int size = 36, string icon = null, ArtSurface? surface = null, bool stackedIcon = false)
        {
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
                IslandArt.StyleIcon(glyph, icon, IslandTheme.TextColor);
                if (surface == ArtSurface.MenuPrimary || surface == ArtSurface.MenuSecondary)
                {
                    var menuGlyph = MenuSprite("icon_" + icon);
                    if (menuGlyph) glyph.sprite = menuGlyph;
                }
                SetRect(text.rectTransform, stackedIcon ? R(.06f, .08f, .94f, .42f) : R(.25f, .02f, .95f, .98f));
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
                foreach (var screen in new[] { menu.home, menu.lan, menu.servers, menu.auth, menu.settings, menu.loadingPanel })
                    screen.SetActive(true);
                foreach (bool activeSession in new[] { false, true })
                {
                    menu.SetAccountSessionUi(activeSession);
                    if (menu.username.transform.parent.gameObject.activeSelf == activeSession ||
                        menu.password.transform.parent.gameObject.activeSelf == activeSession ||
                        menu.loginButton.gameObject.activeSelf == activeSession ||
                        menu.registerButton.gameObject.activeSelf == activeSession ||
                        menu.authSessionState.gameObject.activeSelf != activeSession ||
                        menu.logoutButton.gameObject.activeSelf != activeSession ||
                        menu.accountNetworkButton.gameObject.activeSelf != activeSession)
                        throw new System.InvalidOperationException("Форма профиля не соответствует состоянию сессии");
                    foreach (var area in new[] { new Rect(0, 0, 480, 240), new Rect(24, 12, 520, 280),
                        new Rect(40, 0, 764, 390), new Rect(80, 20, 2140, 1060),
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

        private void CheckLayout(Rect area)
        {
            ApplyLayout(UseWideLayout(area));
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
                if (!element.Transform.gameObject.activeSelf || !element.TouchTarget && !element.Transform.GetComponent<Text>()) continue;
                for (int j = i + 1; j < elements.Count; j++)
                {
                    var other = elements[j];
                    if (element.Transform.parent != other.Transform.parent || !other.Transform.gameObject.activeSelf ||
                        !other.TouchTarget && !other.Transform.GetComponent<Text>()) continue;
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
