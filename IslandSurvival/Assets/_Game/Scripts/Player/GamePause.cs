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
        private Rect SafeGuiArea=>MobileControls.ToGuiSafeArea(Screen.safeArea.width>0f?Screen.safeArea:new Rect(0f,0f,Screen.width,Screen.height),Screen.height);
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
                var map=MobileControls.FitRectToArea(new Rect(safe.xMax-158,safe.yMin+8,150,42),safe);
                float cell=Mathf.Min(safe.height*.105f,safe.width/13f);
                var inventory=MobileControls.FitRectToArea(new Rect(safe.xMin+16,safe.yMin+16,cell*2,.65f*cell),safe);
                var craft=MobileControls.FitRectToArea(new Rect(inventory.xMax+8,inventory.y,inventory.width,inventory.height),safe);
                if(pause.Overlaps(map)||pause.Overlaps(inventory)||pause.Overlaps(craft)||
                    inventory.Overlaps(craft)||pause.xMin<safe.xMin||pause.yMin<safe.yMin||
                    pause.xMax>safe.xMax||pause.yMax>safe.yMax||panel.xMin<safe.xMin||panel.yMin<safe.yMin||
                    panel.xMax>safe.xMax||panel.yMax>safe.yMax||panel.width>420f||panel.height>safe.height)
                    throw new System.InvalidOperationException("Кнопки паузы, карты, инвентаря и крафта пересекаются либо панель паузы выходит за Safe Area");
            }
            var compactPanel=PausePanelRect(new Rect(0,0,320,480));
            if(compactPanel.width!=320f||compactPanel.height>384f)
                throw new System.InvalidOperationException("Панель паузы не адаптируется к компактному экрану");
        }
        internal static Rect PauseButtonRect(Rect safeArea) =>
            MobileControls.FitRectToArea(new Rect(safeArea.xMax-108,safeArea.yMin+58,100,36),safeArea);
        internal static Rect PausePanelRect(Rect safeArea)
        {
            float width=Mathf.Min(420f,safeArea.width);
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
            else {Paused=false;confirm=false;Time.timeScale=oldScale;if(!Application.isMobilePlatform){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}}
        }
        private void OnGUI()
        {
            using var theme = IslandTheme.UseGuiSkin();
            if(!Paused){if(!Application.isMobilePlatform&&GUI.Button(ButtonRect,"Меню"))Toggle();else if(Application.isMobilePlatform)GUI.Box(ButtonRect,"Меню");return;}
            var old=GUI.color;GUI.color=IslandTheme.Overlay;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;
            var panel=PauseRect;
            const float h=48f;
            GUILayout.BeginArea(panel,GUI.skin.box);
            pauseScroll=GUILayout.BeginScrollView(pauseScroll,GUILayout.Width(panel.width),GUILayout.Height(panel.height));
            GUILayout.BeginVertical();
            GUILayout.Label("ПАУЗА");
            if(GUILayout.Button("Продолжить",GUILayout.Height(h)))Toggle();
            GUILayout.Label("Громкость");
            float volume=NormalizeVolume(AudioListener.volume);AudioListener.volume=volume;
            float nextVolume=GUILayout.HorizontalSlider(volume,0,1);if(nextVolume!=volume){AudioListener.volume=nextVolume;PlayerPrefs.SetFloat("menu.volume",nextVolume);}
            GUILayout.Label("Чувствительность");
            float sensitivity=NormalizeSensitivity(PlayerPrefs.GetFloat("game.sensitivity",.12f));
            if(sensitivity!=PlayerPrefs.GetFloat("game.sensitivity",.12f))PlayerPrefs.SetFloat("game.sensitivity",sensitivity);
            float next=GUILayout.HorizontalSlider(sensitivity,.04f,.35f);if(next!=sensitivity)PlayerPrefs.SetFloat("game.sensitivity",next);
            if(Application.isMobilePlatform)
            {
                GUILayout.Label("Размер сенсорных кнопок");
                float controlScale=MobileControls.GetLayoutScale(PlayerPrefs.GetFloat("game.mobileControlScale",1f));
                float nextScale=Mathf.Clamp(GUILayout.HorizontalSlider(controlScale,.75f,1.4f),.75f,1.4f);
                if(Mathf.Abs(nextScale-controlScale)>.01f)PlayerPrefs.SetFloat("game.mobileControlScale",nextScale);
                bool rightHanded=PlayerPrefs.GetInt("game.mobileRightHanded",0)!=0;
                if(GUILayout.Button(rightHanded?"Раскладка: правша":"Раскладка: левша",GUILayout.Height(h)))
                    PlayerPrefs.SetInt("game.mobileRightHanded",rightHanded?0:1);
                bool gyro=PlayerPrefs.GetInt("game.gyro",0)!=0;
                if(GUILayout.Button(gyro?"Гироскопический обзор: включён":"Гироскопический обзор: выключен",GUILayout.Height(h)))
                    PlayerPrefs.SetInt("game.gyro",gyro?0:1);
                if(gyro)
                {
                    GUILayout.Label("Чувствительность гироскопа");
                    float gyroSensitivity=NormalizeGyroSensitivity(PlayerPrefs.GetFloat("game.gyroSensitivity",1f));
                    if(gyroSensitivity!=PlayerPrefs.GetFloat("game.gyroSensitivity",1f))PlayerPrefs.SetFloat("game.gyroSensitivity",gyroSensitivity);
                    float nextGyro=NormalizeGyroSensitivity(GUILayout.HorizontalSlider(gyroSensitivity,.2f,2f));
                    if(nextGyro!=gyroSensitivity)PlayerPrefs.SetFloat("game.gyroSensitivity",nextGyro);
                }
            }
            GUILayout.Label("Качество графики: "+new[]{"низкое","среднее","высокое"}[NormalizeGraphicsLevel(PlayerPrefs.GetInt(GraphicsKey,1))]);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Низкое"))ApplyGraphics(0);
            if(GUILayout.Button("Среднее"))ApplyGraphics(1);
            if(GUILayout.Button("Высокое"))ApplyGraphics(2);
            GUILayout.EndHorizontal();
            GUILayout.Label("Частота кадров");
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(NormalizeFrameRate(PlayerPrefs.GetInt(FrameRateKey,30))==30?"✓ 30 кадр/с":"30 кадр/с"))ApplyFrameRate(30);
            if(GUILayout.Button(NormalizeFrameRate(PlayerPrefs.GetInt(FrameRateKey,30))==60?"✓ 60 кадр/с":"60 кадр/с"))ApplyFrameRate(60);
            GUILayout.EndHorizontal();
            if(GUILayout.Button("Сохранить настройки",GUILayout.Height(h)))PlayerPrefs.Save();
            if(GUILayout.Button("Выйти в главное меню",GUILayout.Height(h)))confirm=true;
            if(confirm){GUILayout.Label("Локальный прогресс будет сохранён.");if(GUILayout.Button("Подтвердить выход",GUILayout.Height(h))){GetComponent<PlayerInventory>().SaveForExit();GetComponent<HouseBuilder>().SaveBuildings();PlayerPrefs.Save();Toggle();SceneManager.LoadScene(0);}}
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        private void OnDestroy(){if(Paused){Paused=false;Time.timeScale=oldScale;}}
    }
}
