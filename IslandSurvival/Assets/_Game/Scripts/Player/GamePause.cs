using IslandSurvival.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
namespace IslandSurvival.Player
{
    [DefaultExecutionOrder(-100)]
    public sealed class GamePause : MonoBehaviour
    {
        public static bool Paused {get;private set;}
        private bool confirm;
        private float oldScale=1;
        private Vector2 pauseScroll;
        private float settingsSavedUntil;
        private GUIStyle sliderTrack, sliderThumb;
        private readonly GuiWindowMotion confirmationWindow = new GuiWindowMotion();
        private readonly GuiWindowMotion pauseWindow = new GuiWindowMotion();
        private bool UsesTouchHud
        {
            get
            {
                var controls = GetComponent<MobileControls>();
                return Application.isMobilePlatform || (controls && controls.isActiveAndEnabled && controls.UsesTouchHud);
            }
        }
        private Rect SafeGuiArea => IslandSafeArea.GuiArea;
        private Rect ButtonRect=>PauseButtonRect(SafeGuiArea);
        private const string FrameRateKey="game.fps";
        private const string GraphicsKey="game.graphics";
        private void Start()
        {
            int frameRate=NormalizeFrameRate(PlayerPrefs.GetInt(FrameRateKey,30));
            PlayerPrefs.SetInt(FrameRateKey,frameRate);
            Application.targetFrameRate=frameRate;
            ApplyGraphics(PlayerPrefs.GetInt(GraphicsKey,1));
        }
        internal static int NormalizeFrameRate(int value)=>value==60?60:30;
        internal static int NormalizeGraphicsLevel(int value)=>Mathf.Clamp(value,0,2);
        internal static float NormalizeSensitivity(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value)?Mathf.Clamp(value,.04f,.35f):.12f;
        internal static float NormalizeGyroSensitivity(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value)?Mathf.Clamp(value,.2f,2f):1f;
        internal static float NormalizeVolume(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value)?Mathf.Clamp01(value):1f;
        private void ApplyFrameRate(int value)
        {
            int frameRate=NormalizeFrameRate(value);
            PlayerPrefs.SetInt(FrameRateKey,frameRate);
            Application.targetFrameRate=frameRate;
        }
        private void ApplyGraphics(int level)
        {
            level=NormalizeGraphicsLevel(level);
            PlayerPrefs.SetInt(GraphicsKey,level);
            var cam=GetComponentInChildren<Camera>();
            if(cam)cam.farClipPlane=level==0?900:level==1?1800:4500;
            QualitySettings.lodBias=level==0?.65f:level==1?1f:1.5f;
        }
        internal static void CheckGraphicsSettings()
        {
            if(NormalizeFrameRate(30)!=30||NormalizeFrameRate(60)!=60||
                NormalizeFrameRate(24)!=30||NormalizeFrameRate(120)!=30||
                NormalizeGraphicsLevel(-1)!=0||NormalizeGraphicsLevel(0)!=0||
                NormalizeGraphicsLevel(1)!=1||NormalizeGraphicsLevel(2)!=2||
                NormalizeGraphicsLevel(3)!=2||
                NormalizeSensitivity(.01f)!=.04f||NormalizeSensitivity(.2f)!=.2f||NormalizeSensitivity(.5f)!=.35f||
                NormalizeSensitivity(float.NaN)!=.12f||NormalizeSensitivity(float.PositiveInfinity)!=.12f||
                NormalizeGyroSensitivity(.1f)!=.2f||NormalizeGyroSensitivity(1f)!=1f||
                NormalizeGyroSensitivity(3f)!=2f||NormalizeGyroSensitivity(float.NaN)!=1f||
                NormalizeVolume(-1f)!=0f||NormalizeVolume(.5f)!=.5f||NormalizeVolume(2f)!=1f||
                NormalizeVolume(float.NaN)!=1f||NormalizeVolume(float.NegativeInfinity)!=1f)
                throw new System.InvalidOperationException("Некорректная нормализация графики или частоты кадров");
            foreach(var safe in new[]
            {
                new Rect(0,0,320,568), new Rect(48,24,320,568),
                new Rect(0,0,568,320), new Rect(40,12,844,366),
                new Rect(0,0,640,900), new Rect(80,40,1080,2250), new Rect(40,20,2300,1060)
            })
            {
                var pause=PauseButtonRect(safe);
                var panel=PausePanelRect(safe);
                var layout = new GameplayHudLayout(safe);
                var map = layout.Tab(HudTab.Map);
                var inventory = layout.Tab(HudTab.Inventory);
                var craft = layout.Tab(HudTab.Craft);
                if(pause.Overlaps(map)||pause.Overlaps(inventory)||pause.Overlaps(craft)||
                    inventory.Overlaps(craft)||pause.xMin<safe.xMin||pause.yMin<safe.yMin||
                    pause.xMax>safe.xMax||pause.yMax>safe.yMax||panel.xMin<safe.xMin||panel.yMin<safe.yMin||
                    panel.xMax>safe.xMax||panel.yMax>safe.yMax||panel.width>safe.width||panel.height>safe.height)
                    throw new System.InvalidOperationException("Кнопки паузы, карты, инвентаря и крафта пересекаются либо панель паузы выходит за Safe Area");
            }
            var compactPanel=PausePanelRect(new Rect(0,0,320,480));
            if(compactPanel.width!=320f||compactPanel.height>384f)
                throw new System.InvalidOperationException("Панель паузы не адаптируется к компактному экрану");
        }
        internal static Rect PauseButtonRect(Rect safeArea) =>
            new GameplayHudLayout(safeArea).Tab(HudTab.Pause);
        internal static Rect PausePanelRect(Rect safeArea)
        {
            bool wide = safeArea.width >= safeArea.height;
            float width = wide ? Mathf.Min(safeArea.width * .45f, safeArea.height * .85f) :
                Mathf.Min(Mathf.Max(320f, safeArea.height * .76f), safeArea.width);
            float height = safeArea.height * (wide ? Mathf.Clamp(430f / safeArea.height, .70f, .92f) : .8f);
            return MobileControls.FitRectToArea(new Rect(wide ? safeArea.xMax - width - safeArea.width * .025f : safeArea.center.x-width*.5f,
                safeArea.center.y-height*.5f,width,height),safeArea);
        }
        internal readonly struct PauseLayout
        {
            internal readonly Rect Panel, Header, Resume, Body, Notice, Cancel, Exit;
            internal readonly float RowHeight;
            internal bool TwoColumns => Body.width >= 760f;

            internal PauseLayout(Rect safe)
            {
                Panel = PausePanelRect(safe);
                RowHeight = Mathf.Clamp(safe.height * .065f, 48f, 68f);
                float pad = Mathf.Clamp(Panel.height * .035f, 8f, 24f);
                Header = new Rect(Panel.x + pad, Panel.y + pad, Panel.width - pad * 2f, RowHeight);
                Resume = new Rect(Header.x + Header.width * .53f, Header.y, Header.width * .47f, RowHeight);
                Body = Rect.MinMaxRect(Header.x, Header.yMax + pad, Header.xMax, Panel.yMax - pad);
                float bottom = Panel.yMax - pad - RowHeight;
                Notice = Rect.MinMaxRect(Header.x, Header.yMax + pad, Header.xMax, bottom - pad);
                Cancel = new Rect(Header.x, bottom, (Header.width - pad) * .5f, RowHeight);
                Exit = new Rect(Cancel.xMax + pad, bottom, Cancel.width, RowHeight);
            }
        }

        internal static void CheckSystemLayout()
        {
            foreach (var safe in new[] { new Rect(0, 0, 480, 240), new Rect(40, 12, 844, 366),
                new Rect(80, 40, 2300, 1060), new Rect(48, 24, 320, 568), new Rect(0, 0, 1024, 768) })
            {
                var layout = new PauseLayout(safe);
                foreach (var rect in new[] { layout.Header, layout.Resume, layout.Body, layout.Notice, layout.Cancel, layout.Exit })
                    if (rect.width <= 0f || rect.height <= 0f || rect.xMin < layout.Panel.xMin ||
                        rect.yMin < layout.Panel.yMin || rect.xMax > layout.Panel.xMax || rect.yMax > layout.Panel.yMax)
                        throw new System.InvalidOperationException("Системная панель выходит за границы");
                if (layout.Body.Overlaps(layout.Header) || layout.Notice.Overlaps(layout.Header) ||
                    layout.Notice.Overlaps(layout.Cancel) || layout.Notice.Overlaps(layout.Exit) || layout.Cancel.Overlaps(layout.Exit) ||
                    Mathf.Min(layout.Resume.width, layout.Cancel.width, layout.Exit.width, layout.RowHeight) < 48f)
                    throw new System.InvalidOperationException("Пересечение или малая зона системных действий");
            }
        }

        private void Update()
        {
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                var inv=GetComponent<PlayerInventory>();
                if(Paused||!inv||!inv.IsOpen)Toggle();
            }
        }
        public bool HandleTouch(Vector2 p)
        {
            p.y=Screen.height-p.y;
            if(Paused)return true;
            if(ButtonRect.Contains(p)){Toggle();return true;}
            return false;
        }
        private void Toggle()
        {
            if(!Paused){oldScale=Time.timeScale;Paused=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            else
            {
                Paused = false;
                confirm = false;
                settingsSavedUntil = 0f;
                Time.timeScale = oldScale;
                PlayerPrefs.Save();
                if (!Application.isMobilePlatform)
                {
                    var inventory = GetComponent<PlayerInventory>();
                    bool inventoryOpen = inventory && inventory.IsOpen;
                    Cursor.lockState = inventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
                    Cursor.visible = inventoryOpen;
                }
            }
        }
        private void PreparePauseStyles(float height)
        {
            if (sliderTrack == null)
            {
                sliderTrack = new GUIStyle(GUIStyle.none) { padding = new RectOffset(), margin = new RectOffset() };
                sliderThumb = new GUIStyle(GUIStyle.none) { padding = new RectOffset(), margin = new RectOffset() };
            }
            sliderTrack.fixedHeight = height * .60f;
            sliderThumb.fixedHeight = sliderThumb.fixedWidth = height * .65f;
        }

        private bool PauseAction(string title, string glyph, float height, bool active = false)
        {
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(height), GUILayout.ExpandWidth(true));
            rect.xMin += 3f; rect.xMax -= 3f;
            rect.yMin += 3f; rect.yMax -= 3f;
            return SystemArtwork.Button(rect, title, glyph, active);
        }

        private void PreferenceHeading(string title, string glyph, float height, string readout = null)
        {
            Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(height * .76f), GUILayout.ExpandWidth(true));
            SystemArtwork.Heading(rect, title, glyph, readout);
        }

        private float PreferenceSlider(string title, string glyph, float value, float min, float max, float height, string readout)
        {
            Rect card = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(height * 1.8f), GUILayout.ExpandWidth(true));
            card.yMin += 3f; card.yMax -= 3f;
            IslandArt.DrawStill(card, ArtSurface.SystemPanel);
            float pad = height * .12f;
            SystemArtwork.Heading(new Rect(card.x + pad, card.y, card.width - pad * 2f, height * .76f),
                title, glyph, readout);
            Rect rect = new Rect(card.x + pad, card.y + height * .76f, Mathf.Max(1f, card.width - pad * 2f), height * .83f);
            float next = GUI.HorizontalSlider(rect, value, min, max, sliderTrack, sliderThumb);
            SystemArtwork.Slider(rect, Mathf.InverseLerp(min, max, next), sliderThumb.fixedWidth, SystemArtwork.State(rect));
            return next;
        }

        private static string DecimalValue(float value) =>
            value.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));

        private void OnGUI()
        {
            using var theme = IslandTheme.UseGuiSkin();
            var layout = new PauseLayout(SafeGuiArea);
            float alpha = pauseWindow.Sample(Paused ? 1 : 0, layout.Panel, Time.unscaledTime);
            if (!Paused)
            {
                confirmationWindow.Reset();
                pauseWindow.DrawExit(alpha, surface: ArtSurface.SystemPanel);
                if (UsesTouchHud) GameplayHud.Tab(ButtonRect, "Меню", icon: "pause");
                else if (GameplayHud.Button(ButtonRect, "Меню", "pause")) Toggle();
                return;
            }

            using var fade = new IslandMotion.AlphaScope(alpha);
            GameplayHud.Fill(new Rect(0, 0, Screen.width, Screen.height), IslandTheme.Overlay);
            float h = layout.RowHeight;
            Rect header = layout.Header;
            IslandArt.DrawStill(layout.Panel, ArtSurface.SystemPanel);
            if (confirm)
            {
                DrawExitConfirmation(layout);
                return;
            }
            confirmationWindow.Reset();
            SystemArtwork.Heading(new Rect(header.x, header.y, header.width * .50f, h), "Пауза", "pause");
            if (SystemArtwork.Button(layout.Resume, "Продолжить", "play", true, IslandUiAudio.Sound.Confirm))
            {
                Toggle();
                return;
            }

            PreparePauseStyles(h);
            Rect body = layout.Body;
            GUILayout.BeginArea(body);
            pauseScroll = GUILayout.BeginScrollView(pauseScroll, GUILayout.Width(body.width), GUILayout.Height(body.height));
            bool columns = layout.TwoColumns;
            if (columns) GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(columns ? GUILayout.Width((body.width - 30f) * .5f) : GUILayout.ExpandWidth(true));
            float volume = NormalizeVolume(AudioListener.volume);
            AudioListener.volume = volume;
            float nextVolume = PreferenceSlider("Громкость", "audio", volume, 0f, 1f, h, Mathf.RoundToInt(volume * 100f) + "%");
            if (nextVolume != volume)
            {
                AudioListener.volume = nextVolume;
                PlayerPrefs.SetFloat("menu.volume", nextVolume);
            }
            float sensitivity = NormalizeSensitivity(PlayerPrefs.GetFloat("game.sensitivity", .12f));
            float next = PreferenceSlider("Чувствительность камеры", "camera", sensitivity, .04f, .35f, h, DecimalValue(sensitivity));
            if (next != PlayerPrefs.GetFloat("game.sensitivity", .12f)) PlayerPrefs.SetFloat("game.sensitivity", next);

            if (UsesTouchHud)
            {
                float controlScale = MobileControls.GetLayoutScale(PlayerPrefs.GetFloat("game.mobileControlScale", 1f));
                float nextScale = PreferenceSlider("Размер управления", "scale", controlScale, .75f, 1.4f, h,
                    Mathf.RoundToInt(controlScale * 100f) + "%");
                if (nextScale != PlayerPrefs.GetFloat("game.mobileControlScale", 1f))
                    PlayerPrefs.SetFloat("game.mobileControlScale", nextScale);

                bool mirrored = PlayerPrefs.GetInt("game.mobileRightHanded", 0) != 0;
                if (PauseAction(mirrored ? "Джойстик справа" : "Джойстик слева", "joystick", h, mirrored))
                    PlayerPrefs.SetInt("game.mobileRightHanded", mirrored ? 0 : 1);

                bool gyroEnabled = PlayerPrefs.GetInt("game.gyro", 0) != 0;
                if (UnityEngine.InputSystem.Gyroscope.current == null)
                {
                    bool enabled = GUI.enabled;
                    GUI.enabled = false;
                    PauseAction("Гироскоп недоступен", "gyro", h);
                    GUI.enabled = enabled;
                }
                else
                {
                    if (PauseAction(gyroEnabled ? "Гироскопический обзор: включён" : "Гироскопический обзор: выключен",
                        "gyro", h, gyroEnabled))
                        PlayerPrefs.SetInt("game.gyro", gyroEnabled ? 0 : 1);
                    if (gyroEnabled)
                    {
                        float gyroSensitivity = NormalizeGyroSensitivity(PlayerPrefs.GetFloat("game.gyroSensitivity", 1f));
                        float nextGyro = PreferenceSlider("Чувствительность гироскопа", "gyro", gyroSensitivity, .2f, 2f, h, DecimalValue(gyroSensitivity));
                        if (nextGyro != PlayerPrefs.GetFloat("game.gyroSensitivity", 1f))
                            PlayerPrefs.SetFloat("game.gyroSensitivity", nextGyro);
                    }
                }
                if (PauseAction("Сбросить настройки управления", "reset", h))
                {
                    PlayerPrefs.SetFloat("game.sensitivity", .12f);
                    PlayerPrefs.SetFloat("game.mobileControlScale", 1f);
                    PlayerPrefs.SetInt("game.mobileRightHanded", 0);
                    PlayerPrefs.SetInt("game.gyro", 0);
                    PlayerPrefs.SetFloat("game.gyroSensitivity", 1f);
                }
            }

            GUILayout.EndVertical();
            GUILayout.Space(10f);
            GUILayout.BeginVertical(columns ? GUILayout.Width((body.width - 30f) * .5f) : GUILayout.ExpandWidth(true));
            PreferenceHeading("Качество графики", "graphics", h);
            int quality = NormalizeGraphicsLevel(PlayerPrefs.GetInt(GraphicsKey, 1));
            GUILayout.BeginHorizontal();
            if (PauseAction("Низкое", null, h, quality == 0)) ApplyGraphics(0);
            if (PauseAction("Среднее", null, h, quality == 1)) ApplyGraphics(1);
            if (PauseAction("Высокое", null, h, quality == 2)) ApplyGraphics(2);
            GUILayout.EndHorizontal();

            PreferenceHeading("Частота кадров", "fps", h);
            int rate = NormalizeFrameRate(PlayerPrefs.GetInt(FrameRateKey, 30));
            GUILayout.BeginHorizontal();
            if (PauseAction("30 кадр/с", null, h, rate == 30)) ApplyFrameRate(30);
            if (PauseAction("60 кадр/с", null, h, rate == 60)) ApplyFrameRate(60);
            GUILayout.EndHorizontal();
            bool saved = Time.unscaledTime < settingsSavedUntil;
            if (PauseAction(saved ? "Настройки сохранены" : "Сохранить настройки", saved ? "success" : "save", h, saved))
            {
                PlayerPrefs.Save();
                settingsSavedUntil = Time.unscaledTime + 1.5f;
            }
            if (PauseAction("Выйти в главное меню", "exit", h)) confirm = true;
            GUILayout.EndVertical();
            if (columns) GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawExitConfirmation(PauseLayout layout)
        {
            float alpha = confirmationWindow.Sample(1, layout.Panel, Time.unscaledTime);
            using var fade = new IslandMotion.AlphaScope(alpha);
            SystemArtwork.Heading(layout.Header, "Выход в главное меню", "exit");
            SystemArtwork.Notice(layout.Notice, "Локальный прогресс будет сохранён.", NoticeTone.Info, layout.RowHeight * .46f);
            if (SystemArtwork.Button(layout.Cancel, "Назад", "back", false, IslandUiAudio.Sound.Back))
            {
                confirm = false;
                confirmationWindow.Reset();
            }
            if (SystemArtwork.Button(layout.Exit, "Подтвердить выход", "exit", true, IslandUiAudio.Sound.Confirm))
            {
                GetComponent<PlayerInventory>().SaveForExit();
                GetComponent<HouseBuilder>().SaveBuildings();
                Toggle();
                SceneManager.LoadScene(0);
            }
        }
        private void OnDestroy(){if(Paused){Paused=false;Time.timeScale=oldScale;}}
    }
}
