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
        private Rect SafeGuiArea=>MobileControls.ToGuiSafeArea(Screen.safeArea.width>0f?Screen.safeArea:new Rect(0f,0f,Screen.width,Screen.height),Screen.height);
        private Rect PauseRect=>MobileControls.FitRectToArea(new Rect((Screen.width-420f)/2f,Screen.height*.13f,420f,Screen.height*.8f),SafeGuiArea);
        private Rect ButtonRect=>MobileControls.FitRectToArea(new Rect(SafeGuiArea.xMax-110,SafeGuiArea.yMin+8,100,36),SafeGuiArea);
        private void Start(){Application.targetFrameRate=PlayerPrefs.GetInt("game.fps",30);ApplyGraphics(PlayerPrefs.GetInt("game.graphics",1));}
        private void ApplyGraphics(int level){PlayerPrefs.SetInt("game.graphics",level);var cam=GetComponentInChildren<Camera>();if(cam)cam.farClipPlane=level==0?900:level==1?1800:4500;QualitySettings.lodBias=level==0?.65f:level==1?1f:1.5f;}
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
            if(!Paused){if(!Application.isMobilePlatform&&GUI.Button(ButtonRect,"Меню"))Toggle();else if(Application.isMobilePlatform)GUI.Box(ButtonRect,"Меню");return;}
            var old=GUI.color;GUI.color=new Color(0,0,0,.8f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;
            var panel=PauseRect;
            float w=panel.width,h=Mathf.Min(48,panel.height*.085f);
            GUILayout.BeginArea(panel,GUI.skin.box);
            GUILayout.Label("ПАУЗА");
            if(GUILayout.Button("Продолжить",GUILayout.Height(h)))Toggle();
            GUILayout.Label("Громкость");
            float volume=GUILayout.HorizontalSlider(AudioListener.volume,0,1);if(volume!=AudioListener.volume){AudioListener.volume=volume;PlayerPrefs.SetFloat("menu.volume",volume);}
            GUILayout.Label("Чувствительность");
            float sensitivity=PlayerPrefs.GetFloat("game.sensitivity",.12f);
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
                    float gyroSensitivity=PlayerPrefs.GetFloat("game.gyroSensitivity",1f);
                    float nextGyro=Mathf.Clamp(GUILayout.HorizontalSlider(gyroSensitivity,.2f,2f),.2f,2f);
                    if(nextGyro!=gyroSensitivity)PlayerPrefs.SetFloat("game.gyroSensitivity",nextGyro);
                }
            }
            GUILayout.Label("Качество графики");
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Низкое"))ApplyGraphics(0);
            if(GUILayout.Button("Среднее"))ApplyGraphics(1);
            if(GUILayout.Button("Высокое"))ApplyGraphics(2);
            GUILayout.EndHorizontal();
            GUILayout.Label("Частота кадров");
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("30 FPS")){Application.targetFrameRate=30;PlayerPrefs.SetInt("game.fps",30);}
            if(GUILayout.Button("60 FPS")){Application.targetFrameRate=60;PlayerPrefs.SetInt("game.fps",60);}
            GUILayout.EndHorizontal();
            if(GUILayout.Button("Сохранить настройки",GUILayout.Height(h)))PlayerPrefs.Save();
            if(GUILayout.Button("Выйти в главное меню",GUILayout.Height(h)))confirm=true;
            if(confirm){GUILayout.Label("Локальный прогресс будет сохранён.");if(GUILayout.Button("Подтвердить выход",GUILayout.Height(h))){GetComponent<PlayerInventory>().SaveForExit();GetComponent<HouseBuilder>().SaveBuildings();PlayerPrefs.Save();Toggle();SceneManager.LoadScene(0);}}
            GUILayout.EndArea();
        }
        private void OnDestroy(){if(Paused){Paused=false;Time.timeScale=oldScale;}}
    }
}
