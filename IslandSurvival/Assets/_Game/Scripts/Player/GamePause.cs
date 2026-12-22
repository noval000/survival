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
        private GUIStyle pauseLabel, pauseButton, sliderTrack, sliderThumb;
        private readonly GuiWindowMotion pauseWindow = new GuiWindowMotion();
        private bool UsesTouchHud
        {
            get
            {
                var controls = GetComponent<MobileControls>();
                return Application.isMobilePlatform || (controls && controls.isActiveAndEnabled && controls.UsesTouchHud);
            }
        }
        private Rect SafeGuiArea=>MobileControls.ToGuiSafeArea(Screen.safeArea.width>0f&&Screen.safeArea.height>0f?Screen.safeArea:new Rect(0f,0f,Screen.width,Screen.height),Screen.height);
        private Rect PauseRect=>PausePanelRect(SafeGuiArea);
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
            float width=Mathf.Min(Mathf.Max(320f,safeArea.height*.76f),safeArea.width);
            float height=Mathf.Min(safeArea.height*.8f,safeArea.height);
            return MobileControls.FitRectToArea(new Rect(safeArea.center.x-width*.5f,
                safeArea.center.y-height*.5f,width,height),safeArea);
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
            if (pauseLabel == null) pauseLabel = new GUIStyle(GUI.skin.label) { wordWrap = true };
            if (pauseButton == null)
            {
                pauseButton = new GUIStyle(GUI.skin.button);
                foreach (var state in new[] { pauseButton.normal, pauseButton.hover, pauseButton.active,
                    pauseButton.focused, pauseButton.onNormal, pauseButton.onHover, pauseButton.onActive, pauseButton.onFocused })
                {
                    state.background = null;
#if UNITY_EDITOR
                    state.scaledBackgrounds = System.Array.Empty<Texture2D>();
#endif
                    state.textColor = Color.clear;
                }
            }
            if (sliderTrack == null) sliderTrack = new GUIStyle(GUI.skin.horizontalSlider);
            if (sliderThumb == null) sliderThumb = new GUIStyle(GUI.skin.horizontalSliderThumb);
            pauseLabel.fontSize = pauseButton.fontSize = Mathf.Max(14, Mathf.RoundToInt(height * .42f));
            sliderTrack.fixedHeight = sliderThumb.fixedHeight = height * .60f;
            sliderThumb.fixedWidth = height * .65f;
        }

        private bool PauseAction(string title, params GUILayoutOption[] options)
        {
            bool clicked = GUILayout.Button(title, pauseButton, options);
            if (Event.current.type == EventType.Repaint)
            {
                Rect rect = GUILayoutUtility.GetLastRect();
                var mouse = Mouse.current;
                bool over = rect.Contains(Event.current.mousePosition);
                bool pressed = over && (GUIUtility.hotControl != 0 || mouse != null && mouse.leftButton.isPressed);
                var state = IslandArt.State(GUI.enabled, over, pressed);
                Rect visual = IslandMotion.Animate(rect, ArtSurface.Secondary, state, out float flash);
                IslandArt.DrawStill(visual, ArtSurface.Secondary, state);
                IslandArt.FeedbackSheen(visual, flash);
                GameplayHud.Label(visual, title, visual.height * .42f, IslandArt.Foreground(ArtSurface.Secondary, state), emphasis: true);
            }
            return clicked;
        }

        private float PreferenceSlider(string title, float value, float min, float max, float height, string readout)
        {
            GUILayout.Label(title + "  " + readout, pauseLabel);
            return GUILayout.HorizontalSlider(value, min, max, sliderTrack, sliderThumb, GUILayout.Height(height * .75f));
        }

        private static string DecimalValue(float value) =>
            value.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));

        private void OnGUI()
        {
            using var theme = IslandTheme.UseGuiSkin();
            float alpha = pauseWindow.Sample(Paused ? 1 : 0, PauseRect, Time.unscaledTime);
            if (!Paused)
            {
                pauseWindow.DrawExit(alpha);
                if (UsesTouchHud) GameplayHud.Tab(ButtonRect, "Меню", icon: "pause");
                else if (GameplayHud.Button(ButtonRect, "Меню", "pause")) Toggle();
                return;
            }

            using var fade = new IslandMotion.AlphaScope(alpha);
            var old = GUI.color;
            GUI.color = old * IslandTheme.Overlay;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
            Rect panel = PauseRect;
            float h = Mathf.Clamp(SafeGuiArea.height * .075f, 36f, 96f);
            PreparePauseStyles(h);
            GUILayout.BeginArea(panel, GUI.skin.box);
            pauseScroll = GUILayout.BeginScrollView(pauseScroll, GUILayout.Width(panel.width), GUILayout.Height(panel.height));
            GUILayout.BeginVertical();
            GUILayout.Label("Пауза", pauseLabel);
            if (PauseAction("Продолжить", GUILayout.Height(h))) Toggle();

            float volume = NormalizeVolume(AudioListener.volume);
            AudioListener.volume = volume;
            float nextVolume = PreferenceSlider("Громкость", volume, 0f, 1f, h, Mathf.RoundToInt(volume * 100f) + "%");
            if (nextVolume != volume)
            {
                AudioListener.volume = nextVolume;
                PlayerPrefs.SetFloat("menu.volume", nextVolume);
            }
            float sensitivity = NormalizeSensitivity(PlayerPrefs.GetFloat("game.sensitivity", .12f));
            float next = PreferenceSlider("Чувствительность камеры", sensitivity, .04f, .35f, h, DecimalValue(sensitivity));
            if (next != PlayerPrefs.GetFloat("game.sensitivity", .12f)) PlayerPrefs.SetFloat("game.sensitivity", next);

            if (UsesTouchHud)
            {
                float controlScale = MobileControls.GetLayoutScale(PlayerPrefs.GetFloat("game.mobileControlScale", 1f));
                float nextScale = PreferenceSlider("Размер управления", controlScale, .75f, 1.4f, h,
                    Mathf.RoundToInt(controlScale * 100f) + "%");
                if (nextScale != PlayerPrefs.GetFloat("game.mobileControlScale", 1f))
                    PlayerPrefs.SetFloat("game.mobileControlScale", nextScale);

                bool mirrored = PlayerPrefs.GetInt("game.mobileRightHanded", 0) != 0;
                if (PauseAction(mirrored ? "Джойстик справа" : "Джойстик слева", GUILayout.Height(h)))
                    PlayerPrefs.SetInt("game.mobileRightHanded", mirrored ? 0 : 1);

                bool gyroEnabled = PlayerPrefs.GetInt("game.gyro", 0) != 0;
                if (UnityEngine.InputSystem.Gyroscope.current == null)
                    GUILayout.Label("Гироскоп недоступен", pauseLabel);
                else
                {
                    if (PauseAction(gyroEnabled ? "Гироскопический обзор: включён" : "Гироскопический обзор: выключен",
                        GUILayout.Height(h)))
                        PlayerPrefs.SetInt("game.gyro", gyroEnabled ? 0 : 1);
                    if (gyroEnabled)
                    {
                        float gyroSensitivity = NormalizeGyroSensitivity(PlayerPrefs.GetFloat("game.gyroSensitivity", 1f));
                        float nextGyro = PreferenceSlider("Чувствительность гироскопа", gyroSensitivity, .2f, 2f, h, DecimalValue(gyroSensitivity));
                        if (nextGyro != PlayerPrefs.GetFloat("game.gyroSensitivity", 1f))
                            PlayerPrefs.SetFloat("game.gyroSensitivity", nextGyro);
                    }
                }
                if (PauseAction("Сбросить настройки управления", GUILayout.Height(h)))
                {
                    PlayerPrefs.SetFloat("game.sensitivity", .12f);
                    PlayerPrefs.SetFloat("game.mobileControlScale", 1f);
                    PlayerPrefs.SetInt("game.mobileRightHanded", 0);
                    PlayerPrefs.SetInt("game.gyro", 0);
                    PlayerPrefs.SetFloat("game.gyroSensitivity", 1f);
                }
            }

            GUILayout.Label("Качество графики: " + new[] { "низкое", "среднее", "высокое" }[NormalizeGraphicsLevel(PlayerPrefs.GetInt(GraphicsKey, 1))], pauseLabel);
            GUILayout.BeginHorizontal();
            if (PauseAction("Низкое", GUILayout.Height(h))) ApplyGraphics(0);
            if (PauseAction("Среднее", GUILayout.Height(h))) ApplyGraphics(1);
            if (PauseAction("Высокое", GUILayout.Height(h))) ApplyGraphics(2);
            GUILayout.EndHorizontal();

            GUILayout.Label("Частота кадров", pauseLabel);
            GUILayout.BeginHorizontal();
            if (PauseAction(NormalizeFrameRate(PlayerPrefs.GetInt(FrameRateKey, 30)) == 30 ? "✓ 30 кадр/с" : "30 кадр/с", GUILayout.Height(h))) ApplyFrameRate(30);
            if (PauseAction(NormalizeFrameRate(PlayerPrefs.GetInt(FrameRateKey, 30)) == 60 ? "✓ 60 кадр/с" : "60 кадр/с", GUILayout.Height(h))) ApplyFrameRate(60);
            GUILayout.EndHorizontal();
            if (PauseAction("Сохранить настройки", GUILayout.Height(h))) PlayerPrefs.Save();
            if (PauseAction("Выйти в главное меню", GUILayout.Height(h))) confirm = true;
            if (confirm)
            {
                GUILayout.Label("Локальный прогресс будет сохранён.", pauseLabel);
                if (PauseAction("Подтвердить выход", GUILayout.Height(h)))
                {
                    GetComponent<PlayerInventory>().SaveForExit();
                    GetComponent<HouseBuilder>().SaveBuildings();
                    Toggle();
                    SceneManager.LoadScene(0);
                }
            }
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        private void OnDestroy(){if(Paused){Paused=false;Time.timeScale=oldScale;}}
    }
}
