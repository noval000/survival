using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace IslandSurvival.UI
{
    public sealed class MainMenu : MonoBehaviour
    {
        public Sprite background, logo;
        public string islandScene;
        private RectTransform safe;
        private GameObject home, settings;
        private Font font;
        private Rect lastSafe;
        private readonly Color ink = new Color(.09f,.11f,.12f,.94f);
        private readonly Color gold = new Color(.65f,.38f,.15f);
        private void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioListener.volume = PlayerPrefs.GetFloat("menu.volume",1);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Menu Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.matchWidthOrHeight=.5f;
            var bg=Panel(root.transform,"Background",Vector2.zero,Vector2.one,Color.white);
            bg.sprite=background; bg.color=background?Color.white:ink;
            if(background) { var fit=bg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio=background.rect.width/background.rect.height; }
            bg.raycastTarget=false;
            safe=Panel(root.transform,"Safe area",Vector2.zero,Vector2.one,Color.clear).rectTransform;
            safe.GetComponent<Image>().raycastTarget=false;
            home=Panel(safe,"Home",Vector2.zero,Vector2.one,Color.clear).gameObject;
            home.GetComponent<Image>().raycastTarget=false;
            var brand=Panel(home.transform,"Logo",new Vector2(.035f,.64f),new Vector2(.32f,.96f),Color.white);
            brand.sprite=logo; brand.preserveAspect=true; brand.color=logo?Color.white:Color.clear;
            if(!logo) Label(brand.transform,"ISLAND SURVIVAL",64);
            ButtonAt(home.transform,"ИГРАТЬ",.50f,gold,()=>{ if(Application.CanStreamedLevelBeLoaded(islandScene)) SceneManager.LoadScene(islandScene); else Debug.LogError("Island scene is not in build"); });
            ButtonAt(home.transform,"СЕРВЕРЫ",.38f,ink,null);
            ButtonAt(home.transform,"НАСТРОЙКИ",.26f,ink,()=>ShowSettings(true));
            ButtonAt(home.transform,"ПРОФИЛЬ",.14f,ink,null);
            var note=Panel(home.transform,"Note",new Vector2(.04f,.035f),new Vector2(.35f,.10f),ink);
            Label(note.transform,"Локальная игра • Альфа",28);
            settings=Panel(safe,"Settings",new Vector2(.25f,.18f),new Vector2(.75f,.82f),ink).gameObject;
            Label(Panel(settings.transform,"Title",new Vector2(.05f,.77f),new Vector2(.95f,.97f),Color.clear).transform,"НАСТРОЙКИ",48);
            Label(Panel(settings.transform,"Volume label",new Vector2(.05f,.58f),new Vector2(.95f,.75f),Color.clear).transform,"Общая громкость",36);
            var sliderRoot=Panel(settings.transform,"Volume",new Vector2(.10f,.40f),new Vector2(.90f,.53f),new Color(.25f,.27f,.28f));
            var slider=sliderRoot.gameObject.AddComponent<Slider>();
            var handle=Panel(sliderRoot.transform,"Handle",new Vector2(0,0),new Vector2(0,1),gold);
            handle.rectTransform.sizeDelta=new Vector2(42,0);
            slider.handleRect=handle.rectTransform; slider.targetGraphic=handle;
            slider.minValue=0; slider.maxValue=1; slider.value=AudioListener.volume;
            slider.onValueChanged.AddListener(v=>{ AudioListener.volume=v; PlayerPrefs.SetFloat("menu.volume",v); });
            var back=Panel(settings.transform,"Back",new Vector2(.10f,.10f),new Vector2(.90f,.28f),gold);
            Label(back.transform,"НАЗАД",36);
            back.gameObject.AddComponent<Button>().onClick.AddListener(()=>{PlayerPrefs.Save();ShowSettings(false);});
            settings.SetActive(false);
            if(!FindFirstObjectByType<EventSystem>()) new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            UpdateSafe();
        }
        private void Update(){ if(safe && lastSafe!=Screen.safeArea) UpdateSafe(); }
        private void UpdateSafe(){ lastSafe=Screen.safeArea; safe.anchorMin=lastSafe.min/new Vector2(Screen.width,Screen.height); safe.anchorMax=lastSafe.max/new Vector2(Screen.width,Screen.height); safe.offsetMin=safe.offsetMax=Vector2.zero; }
        private void ShowSettings(bool show){ home.SetActive(!show);settings.SetActive(show); }
        private Image Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;
            var image=g.GetComponent<Image>();image.color=color;return image;
        }
        private void Label(Transform parent,string value,int size)
        {
            var g=new GameObject("Label",typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var t=g.GetComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=new Color(.96f,.94f,.89f);t.raycastTarget=false;
        }
        private void ButtonAt(Transform parent,string title,float y,Color color,UnityEngine.Events.UnityAction action)
        {
            var image=Panel(parent,title,new Vector2(.04f,y),new Vector2(.32f,y+.095f),color);
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            Label(image.transform,action==null?title+" • Скоро":title,40);
            button.interactable=action!=null;if(action!=null)button.onClick.AddListener(action);
        }
    }
}
