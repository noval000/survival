using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace IslandSurvival.UI
{
    public sealed class MainMenu : MonoBehaviour
    {
        private const string DefaultApiBaseUrl = "https://island39.local:8010";
        private const string ServerListLoadingDetails = "Проверяем адрес игрового сервера…";
        private const string ServerListLoadingStatus = "Проверяем учётную запись…";
        private const string ServerListSessionError = "Не удалось проверить учётную запись из-за ошибки сети. Проверьте подключение, вернитесь в меню и снова выберите «Сетевая игра».";
        internal struct ServerListLoadingState
        {
            internal bool ShowCatalog, ShowAuthentication, CanConnect;
            internal string Details, Status;
        }
        public Sprite background, logo;
        public string islandScene;
        private RectTransform safe;
        private GameObject home, settings, lan, servers;
        private GameObject loadingPanel;
        private InputField lanAddress;
        private Button connectToIslandButton;
        private readonly Button[] serverActionButtons = new Button[3];
        private readonly Button[] lanActionButtons = new Button[3];
        private readonly Button[] accountActionButtons = new Button[4];
        private Button settingsBackButton;
        private RectTransform settingsSliderTrack;
        private RectTransform settingsSliderHandle;
        private RectTransform authStatusPanel;
        private Rect lastSafe;
        private Vector2Int lastScreenSize;
        private Text homeStatus, loadingStatus, serverDetails;
        private RectTransform serverTitleRect, serverNameRect, serverDetailsRect, serverStatusRect;
        private Text lanHint;
        private bool launchBusy;
        private static readonly Color ink = IslandTheme.Panel;
        private static readonly Color gold = IslandTheme.Primary;
        private void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioListener.volume = PlayerPrefs.GetFloat("menu.volume",1);
            var root = new GameObject("Menu Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=CanvasReferenceResolution(Screen.width, Screen.height);
            scaler.matchWidthOrHeight=CanvasMatch(Screen.width, Screen.height);
            var bg=Panel(root.transform,"Background",Vector2.zero,Vector2.one,Color.white);
            bg.sprite=background; bg.color=background?Color.white:ink;
            if(background) { var fit=bg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio=background.rect.width/background.rect.height; }
            bg.raycastTarget=false;
            safe=Panel(root.transform,"Safe area",Vector2.zero,Vector2.one,Color.clear).rectTransform;
            safe.GetComponent<Image>().raycastTarget=false;
            home=Panel(safe,"Home",Vector2.zero,Vector2.one,Color.clear).gameObject;
            home.GetComponent<Image>().raycastTarget=false;
            var brand=Panel(home.transform,"Logo",new Vector2(.035f,.80f),new Vector2(.32f,.98f),Color.white);
            brand.sprite=logo; brand.preserveAspect=true; brand.color=logo?Color.white:Color.clear;
            if(!logo) Label(brand.transform,"ВЫЖИВАНИЕ НА ОСТРОВЕ",64);
            ButtonAt(home.transform,"ОДИНОЧНАЯ ИГРА",.70f,gold,()=>LaunchIsland(0));
            ButtonAt(home.transform,"СЕТЕВАЯ ИГРА",.58f,ink,OpenNetworkServers);
            ButtonAt(home.transform,"ЛОКАЛЬНАЯ ПЕСОЧНИЦА",.46f,ink,()=>{home.SetActive(false);lan.SetActive(true);});
            BuildLan();
            BuildServers();
            ButtonAt(home.transform,"НАСТРОЙКИ",.34f,ink,()=>ShowSettings(true));
            ButtonAt(home.transform,"ПРОФИЛЬ",.22f,ink,OpenAuth);
            BuildAuth();
            var note=Panel(home.transform,"Note",new Vector2(.04f,.035f),new Vector2(.35f,.10f),ink);
            Label(note.transform,"Локальная игра • Альфа",28);
            var status=Panel(home.transform,"Launch status",new Vector2(.04f,.105f),new Vector2(.35f,.15f),Color.clear);
            Label(status.transform,"",22);homeStatus=status.GetComponentInChildren<Text>();
            loadingPanel=Panel(safe,"Loading",Vector2.zero,Vector2.one,IslandTheme.Panel).gameObject;
            Label(Panel(loadingPanel.transform,"Loading status",new Vector2(.1f,.42f),new Vector2(.9f,.58f),Color.clear).transform,"Загрузка острова…",38);
            loadingStatus=loadingPanel.GetComponentInChildren<Text>();
            loadingPanel.SetActive(false);
            settings=Panel(safe,"Settings",new Vector2(.25f,.18f),new Vector2(.75f,.82f),ink).gameObject;
            Label(Panel(settings.transform,"Title",new Vector2(.05f,.77f),new Vector2(.95f,.97f),Color.clear).transform,"НАСТРОЙКИ",48);
            Label(Panel(settings.transform,"Volume label",new Vector2(.05f,.58f),new Vector2(.95f,.75f),Color.clear).transform,"Общая громкость",36);
            var sliderRoot=Panel(settings.transform,"Volume",new Vector2(.10f,.40f),new Vector2(.90f,.53f),IslandTheme.Surface);
            var slider=sliderRoot.gameObject.AddComponent<Slider>();
            var handle=Panel(sliderRoot.transform,"Handle",new Vector2(0,0),new Vector2(0,1),gold);
            handle.rectTransform.sizeDelta=new Vector2(42,0);
            slider.handleRect=handle.rectTransform;
            IslandTheme.StyleAction(slider,handle,true);
            slider.minValue=0; slider.maxValue=1; slider.value=AudioListener.volume;
            slider.onValueChanged.AddListener(v=>{ AudioListener.volume=v; PlayerPrefs.SetFloat("menu.volume",v); });
            var back=Panel(settings.transform,"Back",new Vector2(.10f,.10f),new Vector2(.90f,.28f),gold);
            Label(back.transform,"НАЗАД",36,true);
            settingsBackButton=back.gameObject.AddComponent<Button>();
            IslandTheme.StyleAction(settingsBackButton,back,true);
            settingsBackButton.onClick.AddListener(()=>{PlayerPrefs.Save();ShowSettings(false);});
            settingsSliderTrack=sliderRoot.rectTransform;
            settingsSliderHandle=handle.rectTransform;
            settings.SetActive(false);
            if(!FindFirstObjectByType<EventSystem>()) new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            UpdateLayout();
        }
        private GameObject auth;
        private Text serverStatus;
        private InputField username,password;
        private Text authStatus;
        private Text authSessionState;
        private Button loginButton;
        private Button registerButton;
        private bool authBusy;
        private bool island39Online;
        private string island39Host;
        private ushort island39Port = 7777;
        [System.Serializable] private class Credentials {public string username,password;}
        [System.Serializable] private class SessionResponse {public string player_id,token;}
        [System.Serializable] private class GameTicketResponse {public string ticket,world_id; public int expires_in;}
        [System.Serializable] private class GameServerStatusResponse {public string world_id,host; public bool online,players_known; public int players=-1,port;}
        private static bool TryReadGameServerEndpoint(GameServerStatusResponse response, out string host, out ushort port)
        {
            host=null;
            port=0;
            if(response==null || response.world_id!="Island 39" || response.port<=0 || response.port>ushort.MaxValue ||
                response.players < -1 || response.players > 64 ||
                (response.players_known && response.players < 0) ||
                !TryNormalizeGameHost(response.host,out host,out _) ||
                !string.Equals(host, IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,
                    System.StringComparison.OrdinalIgnoreCase))
            {
                host=null;
                return false;
            }
            port=(ushort)response.port;
            return true;
        }
        private InputField Field(string hint,float y,bool secret=false,Transform parent=null)
        {
            var image=Panel(parent?parent:auth.transform,hint,new Vector2(.08f,y),new Vector2(.92f,y+.095f),IslandTheme.Surface);
            var field=image.gameObject.AddComponent<InputField>();
            IslandTheme.StyleField(field,image);
            Label(image.transform,"",30);
            var text=image.GetComponentInChildren<Text>();text.alignment=TextAnchor.MiddleLeft;
            text.rectTransform.offsetMin=new Vector2(16,0);text.rectTransform.offsetMax=new Vector2(-16,0);
            field.textComponent=text;
            Label(image.transform,hint,30);
            var placeholder=image.transform.GetChild(1).GetComponent<Text>();placeholder.color=IslandTheme.MutedText;
            placeholder.alignment=TextAnchor.MiddleLeft;
            placeholder.rectTransform.offsetMin=new Vector2(16,0);placeholder.rectTransform.offsetMax=new Vector2(-16,0);
            field.placeholder=placeholder;
            field.contentType=secret?InputField.ContentType.Password:InputField.ContentType.Standard;
            field.lineType=InputField.LineType.SingleLine;
            return field;
        }
        private Button AuthButton(string title,float x,float y,float width,UnityEngine.Events.UnityAction action)
        {
            var image=Panel(auth.transform,title,new Vector2(x,y),new Vector2(x+width,y+.10f),gold);
            Label(image.transform,title,32,true);
            var button=image.gameObject.AddComponent<Button>();
            IslandTheme.StyleAction(button,image,true);
            button.onClick.AddListener(action);
            return button;
        }
        private void LaunchIsland(int mode,string configuredAddress=null,bool requireSession=false)
        {
            if (launchBusy) return;
            string scene = string.IsNullOrWhiteSpace(islandScene) ? string.Empty : islandScene.Trim();
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
            {
                RecoverFromIslandLaunchFailure(mode, requireSession,
                    "Остров не добавлен в список сцен сборки. Проверьте конфигурацию игры и повторите попытку.");
                Debug.LogError("Island scene is missing or is not included in the build: " + scene);
                return;
            }
            if (mode < 0 || mode > 2)
            {
                RecoverFromIslandLaunchFailure(0, false, "Не удалось определить режим игры. Вернитесь в меню и повторите попытку.");
                Debug.LogError("Unsupported game mode: " + mode);
                return;
            }

            string host = null;
            if (mode == 1)
            {
                host = lanAddress.text.Trim();
                if (!System.Net.IPAddress.TryParse(host, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    lanAddress.text = "192.168.0.121";
                    if (lanHint) lanHint.text = "Введите корректный IPv4-адрес сервера";
                    return;
                }
            }
            else if(mode==2)
            {
                if(requireSession && !LocalSession.Active)
                {
                    IslandSurvival.Player.SandboxNetwork.RequestedMode = 0;
                    IslandSurvival.Player.SandboxNetwork.ClearPendingSecureJoin();
                    ReturnToAuthentication("Для сетевой игры сначала войдите в учётную запись");
                    return;
                }
                host=configuredAddress;
                if(!TryNormalizeLaunchHost(host, requireSession, out host, out string hostError))
                {
                    if (requireSession)
                    {
                        if (servers) servers.SetActive(true);
                        if (serverStatus) serverStatus.text = hostError;
                    }
                    else if (lanHint) lanHint.text = hostError;
                    return;
                }
            }
            StartCoroutine(LoadIsland(scene, mode, host, requireSession));
        }

        private void RecoverFromIslandLaunchFailure(int mode, bool requireSession, string message)
        {
            launchBusy = false;
            IslandSurvival.Player.SandboxNetwork.RequestedMode = 0;
            IslandSurvival.Player.SandboxNetwork.ClearPendingSecureJoin();
            if (loadingPanel) loadingPanel.SetActive(false);

            if (mode == 2 && requireSession)
            {
                if (home) home.SetActive(false);
                if (lan) lan.SetActive(false);
                if (auth) auth.SetActive(false);
                if (servers) servers.SetActive(true);
                if (serverStatus) serverStatus.text = message;
                if (connectToIslandButton)
                    connectToIslandButton.interactable = CanConnectToIsland(island39Online, false, island39Port);
                return;
            }

            if (mode == 1 || mode == 2)
            {
                if (home) home.SetActive(false);
                if (servers) servers.SetActive(false);
                if (auth) auth.SetActive(false);
                if (lan) lan.SetActive(true);
                if (lanHint) lanHint.text = message;
                return;
            }

            if (lan) lan.SetActive(false);
            if (servers) servers.SetActive(false);
            if (auth) auth.SetActive(false);
            if (home) home.SetActive(true);
            if (homeStatus) homeStatus.text = message;
        }

        private IEnumerator LoadIsland(string scene, int mode, string host, bool requireSession)
        {
            launchBusy = true;
            if (homeStatus) homeStatus.text = "";
            AsyncOperation operation;
            try
            {
                operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            }
            catch (System.Exception exception)
            {
                RecoverFromIslandLaunchFailure(mode, requireSession,
                    "Не удалось начать загрузку острова. Повторите попытку.");
                Debug.LogException(exception);
                yield break;
            }

            if (operation == null)
            {
                RecoverFromIslandLaunchFailure(mode, requireSession,
                    "Не удалось начать загрузку острова. Повторите попытку.");
                Debug.LogError("Unity did not create an island scene load operation: " + scene);
                yield break;
            }

            // Commit the requested profile only after Unity accepted the scene load.
            IslandSurvival.Player.SandboxNetwork.RequestedMode = mode;
            IslandSurvival.Player.SandboxNetwork.RequireSecureGameTransport = mode == 2 && requireSession;
            if (mode != 0)
            {
                IslandSurvival.Player.SandboxNetwork.RequestedAddress = host;
                PlayerPrefs.SetString("lan.address", host);
                PlayerPrefs.Save();
            }
            loadingPanel.SetActive(true);
            while (!operation.isDone)
            {
                if (loadingStatus) loadingStatus.text = "Загрузка острова… " + Mathf.Clamp(Mathf.RoundToInt(operation.progress / .9f * 100f), 0, 100) + "%";
                yield return null;
            }
        }
        private void BuildLan()
        {
            lan=Panel(safe,"LAN",new Vector2(.20f,.08f),new Vector2(.80f,.92f),ink).gameObject;
            Label(Panel(lan.transform,"Title",new Vector2(.05f,.82f),new Vector2(.95f,.98f),Color.clear).transform,"ЛОКАЛЬНАЯ ПЕСОЧНИЦА",48);
            var hint=Panel(lan.transform,"Hint",new Vector2(.05f,.73f),new Vector2(.95f,.81f),Color.clear);
            Label(hint.transform,"Адрес устройства • порт 7777",30);lanHint=hint.GetComponentInChildren<Text>();
            lanAddress=Field("Адрес сервера",.5925f,false,lan.transform);lanAddress.text=PlayerPrefs.GetString("lan.address","192.168.0.121");
            lanActionButtons[0]=ButtonAt(lan.transform,"Создать игру",.40f,gold,()=>LaunchIsland(1));
            lanActionButtons[1]=ButtonAt(lan.transform,"Подключиться",.27f,gold,()=>LaunchIsland(2,lanAddress.text.Trim()));
            lanActionButtons[2]=ButtonAt(lan.transform,"Назад",.10f,ink,()=>{lan.SetActive(false);home.SetActive(true);});
            lan.SetActive(false);
        }
        private void BuildAuth()
        {
            auth=Panel(safe,"Account",new Vector2(.20f,.06f),new Vector2(.80f,.94f),ink).gameObject;
            Label(Panel(auth.transform,"Title",new Vector2(.05f,.85f),new Vector2(.95f,.99f),Color.clear).transform,"ПРОФИЛЬ",48);
            Label(Panel(auth.transform,"Api endpoint",new Vector2(.08f,.80f),new Vector2(.92f,.84f),Color.clear).transform,
                "Защищённое подключение к серверу «Остров 39»",26);
            username=Field("Логин",.615f);password=Field("Пароль",.425f,true);
            loginButton=AuthButton("Войти",.08f,.30f,.40f,()=>StartCoroutine(Authenticate(false)));
            registerButton=AuthButton("Регистрация",.52f,.30f,.40f,()=>StartCoroutine(Authenticate(true)));
            accountActionButtons[0]=loginButton;
            accountActionButtons[1]=registerButton;
            var sessionState=Panel(auth.transform,"Session state",new Vector2(.08f,.47f),new Vector2(.92f,.70f),Color.clear);
            Label(sessionState.transform,"Сессия активна. Персонаж и инвентарь привязаны к вашему аккаунту.",28);
            authSessionState=sessionState.GetComponentInChildren<Text>();
            sessionState.gameObject.SetActive(false);
            var status=Panel(auth.transform,"Status",new Vector2(.05f,.19f),new Vector2(.95f,.29f),Color.clear);
            Label(status.transform,"",28);authStatus=status.GetComponentInChildren<Text>();
            authStatusPanel=status.rectTransform;
            accountActionButtons[2]=AuthButton("Назад",.08f,.035f,.40f,()=>{if(!authBusy){auth.SetActive(false);home.SetActive(true);}});
            accountActionButtons[3]=AuthButton("Завершить сессию",.52f,.035f,.40f,()=>StartCoroutine(Logout()));
            auth.SetActive(false);
        }
        private void OpenAuth()
        {
            home.SetActive(false);
            auth.SetActive(true);
            SetAccountSessionUi(LocalSession.Active);
            if (LocalSession.Active) StartCoroutine(ValidateSession());
            else authStatus.text="Войдите или зарегистрируйтесь для сетевой игры";
        }

        private void SetAccountSessionUi(bool active)
        {
            ApplyAccountSessionUi(active, username ? username.gameObject : null,
                password ? password.gameObject : null, loginButton ? loginButton.gameObject : null,
                registerButton ? registerButton.gameObject : null,
                authSessionState ? authSessionState.transform.parent.gameObject : null);
        }

        internal static void ApplyAccountSessionUi(bool active, GameObject usernameField,
            GameObject passwordField, GameObject loginAction, GameObject registerAction,
            GameObject sessionState)
        {
            if (usernameField) usernameField.SetActive(!active);
            if (passwordField) passwordField.SetActive(!active);
            if (loginAction) loginAction.SetActive(!active);
            if (registerAction) registerAction.SetActive(!active);
            if (sessionState) sessionState.SetActive(active);
        }

#if UNITY_EDITOR
        internal static void CheckAccountSessionUiState()
        {
            var usernameField = new GameObject("Проверка логина");
            var passwordField = new GameObject("Проверка пароля");
            var loginAction = new GameObject("Проверка кнопки входа");
            var registerAction = new GameObject("Проверка кнопки регистрации");
            var sessionState = new GameObject("Проверка состояния сессии");
            try
            {
                ApplyAccountSessionUi(true, usernameField, passwordField, loginAction,
                    registerAction, sessionState);
                if (usernameField.activeSelf || passwordField.activeSelf || loginAction.activeSelf ||
                    registerAction.activeSelf || !sessionState.activeSelf)
                    throw new System.InvalidOperationException("Активная сессия должна скрывать форму входа и показывать её состояние");

                ApplyAccountSessionUi(false, usernameField, passwordField, loginAction,
                    registerAction, sessionState);
                if (!usernameField.activeSelf || !passwordField.activeSelf || !loginAction.activeSelf ||
                    !registerAction.activeSelf || sessionState.activeSelf)
                    throw new System.InvalidOperationException("После выхода должна снова отображаться форма входа");
            }
            finally
            {
                DestroyImmediate(usernameField);
                DestroyImmediate(passwordField);
                DestroyImmediate(loginAction);
                DestroyImmediate(registerAction);
                DestroyImmediate(sessionState);
            }
        }
#endif
        private void BuildServers()
        {
            servers=Panel(safe,"Servers",new Vector2(.16f,.08f),new Vector2(.84f,.92f),ink).gameObject;
            var title = Panel(servers.transform,"Title",new Vector2(.05f,.84f),new Vector2(.95f,.98f),Color.clear);
            Label(title.transform,"СЕТЕВАЯ ИГРА",46); serverTitleRect=title.rectTransform;
            var islandName = Panel(servers.transform,"Island name",new Vector2(.06f,.76f),new Vector2(.94f,.84f),Color.clear);
            Label(islandName.transform,"НАШ ОСТРОВ — ОСТРОВ 39",38); serverNameRect=islandName.rectTransform;
            var details=Panel(servers.transform,"Island details",new Vector2(.08f,.69f),new Vector2(.92f,.75f),Color.clear);
            Label(details.transform,"Проверяем адрес игрового сервера…",26);serverDetails=details.GetComponentInChildren<Text>();serverDetailsRect=details.rectTransform;
            var status=Panel(servers.transform,"Status",new Vector2(.06f,.60f),new Vector2(.94f,.68f),Color.clear);
            Label(status.transform,"Проверяем состояние игрового сервера…",26);serverStatus=status.GetComponentInChildren<Text>();serverStatusRect=status.rectTransform;
            connectToIslandButton=ButtonAt(servers.transform,"ПОДКЛЮЧИТЬСЯ",.20f,gold,ConnectToIsland);
            connectToIslandButton.interactable=false;
            serverActionButtons[0]=connectToIslandButton;
            serverActionButtons[1]=ButtonAt(servers.transform,"ОБНОВИТЬ СПИСОК",.10f,ink,RefreshServerList);
            serverActionButtons[2]=ButtonAt(servers.transform,"НАЗАД",0f,ink,()=>{if(!authBusy){servers.SetActive(false);home.SetActive(true);}});
            servers.SetActive(false);
        }
        private void OpenNetworkServers()
        {
            home.SetActive(false);
            servers.SetActive(false);
            if(!LocalSession.Active)
            {
                auth.SetActive(true);
                SetAccountSessionUi(false);
                authStatus.text="Для сетевой игры войдите или зарегистрируйтесь";
                return;
            }
            ShowSessionValidationLoading();
            StartCoroutine(ValidateServerSession());
        }
        private void ShowServerListLoading()
        {
            ServerListLoadingState state=CreateServerListLoadingState();
            island39Online=false;
            island39Host=null;
            if(connectToIslandButton)connectToIslandButton.interactable=state.CanConnect;
            if(serverDetails)serverDetails.text=state.Details;
            if(serverStatus)serverStatus.text=state.Status;
            ApplyServerListScreens(state.ShowCatalog, servers, auth);
        }
        private void ShowSessionValidationLoading()
        {
            ClearServerEndpointState(ref island39Online, ref island39Host, ref island39Port);
            if(connectToIslandButton)connectToIslandButton.interactable=false;
            ApplyServerListScreens(false, servers, auth);
            SetAccountSessionUi(LocalSession.Active);
            if(authStatus)authStatus.text=ServerListLoadingStatus;
        }
        private IEnumerator ValidateServerSession()
        {
            if(authBusy || !LocalSession.Active) yield break;
            ShowSessionValidationLoading();
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                LocalSession.Clear();
                servers.SetActive(false);
                SetAccountSessionUi(false);
                auth.SetActive(true);
                authStatus.text=urlError;
                yield break;
            }
            authBusy=true;
            serverStatus.text="Проверка учётной записи…";
            using(var req=UnityWebRequest.Get(apiBase+"/v2/session"))
            {
                LocalSession.PreventRedirects(req);
                req.timeout=10;
                req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success)
                {
                    SessionResponse session=null;
                    try{session=JsonUtility.FromJson<SessionResponse>(req.downloadHandler.text);}
                    catch(System.Exception exception){Debug.LogWarning("Не удалось прочитать ответ проверки сессии: "+exception.GetType().Name);}
                    if(session!=null && session.player_id==LocalSession.PlayerId)
                    {
                        ShowServerListLoading();
                        serverStatus.text="Проверка игрового сервера…";
                        using (var statusRequest = UnityWebRequest.Get(apiBase+"/v2/game-server/island-39/status"))
                        {
                            LocalSession.PreventRedirects(statusRequest);
                            statusRequest.timeout=8;
                            yield return statusRequest.SendWebRequest();
                            if (statusRequest.result==UnityWebRequest.Result.Success)
                            {
                                GameServerStatusResponse gameStatus=null;
                                try { gameStatus=JsonUtility.FromJson<GameServerStatusResponse>(statusRequest.downloadHandler.text); }
                                catch (System.Exception exception) { Debug.LogWarning("Не удалось прочитать состояние игрового сервера: "+exception.GetType().Name); }
                                if (TryReadGameServerEndpoint(gameStatus, out string advertisedHost, out ushort advertisedPort))
                                {
                                    island39Host=advertisedHost;
                                    island39Port=advertisedPort;
                                    island39Online=gameStatus.online;
                                    serverDetails.text=FormatGameServerDetails(advertisedPort);
                                    serverStatus.text=FormatGameServerStatus(gameStatus.online,
                                        gameStatus.players_known, gameStatus.players);
                                }
                                else
                                {
                                    island39Host=null;
                                    serverDetails.text="Адрес игрового сервера не подтверждён";
                                    serverStatus.text="Не удалось прочитать состояние игрового сервера. Обновите список.";
                                }
                            }
                            else
                            {
                                serverDetails.text="Адрес игрового сервера недоступен";
                                serverStatus.text="Состояние игрового сервера недоступно. Обновите список или попробуйте подключиться.";
                            }
                        }
                        servers.SetActive(true);
                    }
                    else
                    {
                        LocalSession.Clear();
                        servers.SetActive(false);
                        SetAccountSessionUi(false);
                        auth.SetActive(true);
                        authStatus.text="Ответ сервера некорректен. Войдите снова.";
                    }
                }
                else if(req.responseCode==401)
                {
                    LocalSession.Clear();
                    servers.SetActive(false);
                    SetAccountSessionUi(false);
                    auth.SetActive(true);
                    authStatus.text="Сессия истекла. Войдите снова.";
                }
                else
                {
                    ApplyServerListScreens(false, servers, auth);
                    SetAccountSessionUi(LocalSession.Active);
                    authStatus.text=ServerListSessionError;
                }
            }
            authBusy=false;
            if(connectToIslandButton)
                connectToIslandButton.interactable=CanConnectToIsland(island39Online,false,island39Port);
        }
        private void RefreshServerList()
        {
            if(!LocalSession.Active)
            {
                servers.SetActive(false);auth.SetActive(true);
                SetAccountSessionUi(false);
                authStatus.text="Для сетевой игры войдите или зарегистрируйтесь";
                return;
            }
            StartCoroutine(ValidateServerSession());
        }
        private void ConnectToIsland()
        {
            if(authBusy)return;
            if(!LocalSession.Active)
            {
                servers.SetActive(false);auth.SetActive(true);
                SetAccountSessionUi(false);
                authStatus.text="Сначала войдите в учётную запись";
                return;
            }
            if (!island39Online)
            {
                serverStatus.text = "Наш остров офлайн. Обновите список позже.";
                return;
            }
            if (!TryNormalizeGameHost(island39Host, out string host, out string hostError) || island39Port == 0)
            {
                serverStatus.text=hostError;
                return;
            }
            StartCoroutine(AuthorizeAndConnect(host, island39Port));
        }
        private void ReturnToAuthentication(string message)
        {
            if (servers) servers.SetActive(false);
            if (auth) auth.SetActive(true);
            SetAccountSessionUi(LocalSession.Active);
            if (authStatus) authStatus.text = message;
        }
        private IEnumerator AuthorizeAndConnect(string gameHost, ushort gamePort)
        {
            if(authBusy)yield break;
            if (!TryNormalizeGameHost(gameHost, out gameHost, out string hostError))
            {
                serverStatus.text = hostError;
                yield break;
            }
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                LocalSession.Clear();
                ReturnToAuthentication(urlError);
                yield break;
            }
            authBusy=true;
            serverStatus.text="Проверка учётной записи…";
            bool authorized=false;
            using(var req=UnityWebRequest.Get(apiBase+"/v2/session"))
            {
                LocalSession.PreventRedirects(req);
                req.timeout=10;
                req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var session=JsonUtility.FromJson<SessionResponse>(req.downloadHandler.text);
                        authorized=session!=null && session.player_id==LocalSession.PlayerId;
                    }
                    catch(System.Exception exception){Debug.LogWarning("Не удалось прочитать ответ проверки сессии: "+exception.GetType().Name);}
                }
                else if(req.responseCode==401)LocalSession.Clear();
            }
            if(!authorized)
            {
                authBusy=false;
                if (LocalSession.Active)
                    serverStatus.text="Сессию проверить не удалось. Повторите попытку.";
                else
                    ReturnToAuthentication("Сессия истекла. Войдите снова.");
                yield break;
            }
            if (!LocalSession.Active)
            {
                authBusy=false;
                ReturnToAuthentication("Сессия завершена. Войдите снова.");
                yield break;
            }
            serverStatus.text="Проверка доступности острова…";
            using (var statusRequest=UnityWebRequest.Get(apiBase+"/v2/game-server/island-39/status"))
            {
                LocalSession.PreventRedirects(statusRequest);
                statusRequest.timeout=8;
                yield return statusRequest.SendWebRequest();
                GameServerStatusResponse live=null;
                if(statusRequest.result==UnityWebRequest.Result.Success)
                {
                    try{live=JsonUtility.FromJson<GameServerStatusResponse>(statusRequest.downloadHandler.text);}
                    catch(System.Exception exception){Debug.LogWarning("Не удалось прочитать состояние игрового сервера: "+exception.GetType().Name);}
                }
                if(!TryReadGameServerEndpoint(live,out gameHost,out ushort livePort) || !live.online)
                {
                    authBusy=false;
                    island39Online=false;
                    serverStatus.text=live!=null && !live.online
                        ? "Наш остров офлайн. Обновите список позже."
                        : "Не удалось подтвердить адрес игрового сервера. Обновите список.";
                    yield break;
                }
                gamePort=livePort;
                island39Host=gameHost;
                island39Port=gamePort;
            }
            serverStatus.text="Получение одноразового допуска…";
            using (var ticketRequest = new UnityWebRequest(apiBase+"/v2/game-ticket", "POST"))
            {
                LocalSession.PreventRedirects(ticketRequest);
                ticketRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
                ticketRequest.downloadHandler = new DownloadHandlerBuffer();
                ticketRequest.timeout = 10;
                ticketRequest.SetRequestHeader("Content-Type", "application/json");
                ticketRequest.SetRequestHeader("Authorization", "Bearer "+LocalSession.Token);
                yield return ticketRequest.SendWebRequest();
                if (ticketRequest.result != UnityWebRequest.Result.Success)
                {
                    bool expired = ticketRequest.responseCode == 401;
                    if (expired) LocalSession.Clear();
                    authBusy=false;
                    if (expired) ReturnToAuthentication("Сессия истекла. Войдите снова.");
                    else serverStatus.text = AuthenticationError(ticketRequest);
                    yield break;
                }

                GameTicketResponse ticket = null;
                try { ticket = JsonUtility.FromJson<GameTicketResponse>(ticketRequest.downloadHandler.text); }
                catch (System.Exception exception)
                {
                    Debug.LogWarning("Не удалось прочитать ответ допуска к игре: " + exception.GetType().Name);
                }
                if (ticket == null || ticket.world_id != "Island 39" || ticket.expires_in < 1 ||
                    ticket.expires_in > 45 || !IslandSurvival.Player.SandboxNetwork.IsValidAdmissionTicket(ticket.ticket))
                {
                    authBusy=false;
                    serverStatus.text = "Сервер авторизации вернул некорректный допуск. Повторите попытку.";
                    yield break;
                }
                IslandSurvival.Player.SandboxNetwork.RequestedAdmissionTicket = ticket.ticket;
            }
            authBusy=false;
            servers.SetActive(false);
            IslandSurvival.Player.SandboxNetwork.RequestedGamePort=gamePort;
            LaunchIsland(2,gameHost,true);
        }
        private IEnumerator ValidateSession()
        {
            if (authBusy || !LocalSession.Active) yield break;
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                LocalSession.Clear();
                SetAccountSessionUi(false);
                authStatus.text=urlError;
                yield break;
            }
            authBusy=true;
            authStatus.text="Проверка сессии…";
            using (var req=UnityWebRequest.Get(apiBase+"/v2/session"))
            {
                LocalSession.PreventRedirects(req);
                req.timeout=10;
                req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                yield return req.SendWebRequest();
                if (req.result==UnityWebRequest.Result.Success)
                {
                    SessionResponse session=null;
                    try { session=JsonUtility.FromJson<SessionResponse>(req.downloadHandler.text); }
                    catch (System.Exception exception) { Debug.LogWarning("Не удалось прочитать ответ проверки сессии: "+exception.GetType().Name); }
                    if (session!=null && session.player_id==LocalSession.PlayerId)
                        authStatus.text="Сессия активна";
                    else
                    {
                        LocalSession.Clear();
                        authStatus.text="Сервер вернул некорректное состояние сессии. Войдите снова.";
                    }
                }
                else if (req.responseCode==401)
                {
                    LocalSession.Clear();
                    authStatus.text="Сессия истекла. Войдите снова.";
                }
                else authStatus.text="Не удалось проверить сессию. Проверьте сеть и повторите.";
            }
            authBusy=false;
            SetAccountSessionUi(LocalSession.Active);
        }
        private IEnumerator Logout()
        {
            if (authBusy) yield break;
            if (!LocalSession.Active)
            {
                SetAccountSessionUi(false);
                authStatus.text="Активной сессии нет";
                yield break;
            }
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                authStatus.text=urlError+" Токен не отправлен.";
                yield break;
            }
            authBusy=true;
            authStatus.text="Завершение сессии…";
            using (var req=new UnityWebRequest(apiBase+"/v2/session","DELETE"))
            {
                LocalSession.PreventRedirects(req);
                req.downloadHandler=new DownloadHandlerBuffer();
                req.timeout=10;
                req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                yield return req.SendWebRequest();
                if (req.result==UnityWebRequest.Result.Success || req.responseCode==401)
                {
                    LocalSession.Clear();
                    SetAccountSessionUi(false);
                    password.text="";
                    authStatus.text="Сессия завершена";
                }
                else authStatus.text="Не удалось завершить сессию на сервере. Проверьте сеть и повторите.";
            }
            authBusy=false;
        }
        private IEnumerator Authenticate(bool register)
        {
            if(authBusy)yield break;
            if(!CanBeginAuthentication(LocalSession.Active))
            {
                authStatus.text="Сначала завершите текущую сессию, чтобы войти в другой аккаунт.";
                yield break;
            }
            if(!TryNormalizeSecureApiBase(DefaultApiBaseUrl,out string url,out string urlError))
            {authStatus.text=urlError;yield break;}
            string login=username.text.Trim();
            if(!System.Text.RegularExpressions.Regex.IsMatch(login,@"\A[a-zA-Z0-9_-]{3,40}\z"))
            {authStatus.text="Логин: 3–40 символов, латиница, цифры, дефис или подчёркивание";yield break;}
            if(password.text.Length<10||password.text.Length>128)
            {authStatus.text="Пароль должен содержать от 10 до 128 символов";yield break;}
            bool sessionCreated=false;
            authBusy=true;authStatus.text="Подключение...";
            using(var req=new UnityWebRequest(url+(register?"/v2/register":"/v2/login"),"POST"))
            {
                LocalSession.PreventRedirects(req);
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Credentials{username=username.text.Trim(),password=password.text})));
                req.downloadHandler=new DownloadHandlerBuffer();req.SetRequestHeader("Content-Type","application/json");req.timeout=10;
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success)
                {
                    SessionResponse session=null;
                    try{session=JsonUtility.FromJson<SessionResponse>(req.downloadHandler.text);}
                    catch(System.Exception exception){Debug.LogWarning("Не удалось прочитать ответ входа: "+exception.GetType().Name);}
                    if(session!=null&&System.Guid.TryParse(session.player_id,out _)&&!string.IsNullOrEmpty(session.token))
                    {
                        LocalSession.Set(url,session.player_id,session.token);
                        password.text="";authStatus.text="Вход выполнен. Проверка сессии…";sessionCreated=true;
                    }
                    else authStatus.text="Некорректный ответ сервера";
                }
                else if(req.responseCode==422)authStatus.text="Сервер отклонил данные. Проверьте логин и пароль.";
                else if(req.responseCode==409)authStatus.text="Этот логин уже занят";
                else if(req.responseCode==401)authStatus.text="Неверный логин или пароль";
                else authStatus.text=AuthenticationError(req);
            }
            authBusy=false;
            if(sessionCreated)
            {
                auth.SetActive(false);
                yield return ValidateServerSession();
            }
        }

        internal static string AuthenticationError(UnityWebRequest request)
        {
            if (request == null) return "Не удалось выполнить запрос. Повторите попытку.";
            if (request.responseCode == 0)
                return "Не удалось связаться с сервером. Проверьте адрес и подключение к сети.";
            if (request.responseCode == 400)
                return "Сервер не принял запрос. Проверьте введённые данные.";
            if (request.responseCode == 401)
                return "Сессия недействительна. Войдите снова.";
            if (request.responseCode == 409)
                return "Этот логин уже занят.";
            if (request.responseCode == 422)
                return "Сервер отклонил данные. Проверьте логин и пароль.";
            if (request.responseCode == 426)
                return "Для безопасного подключения серверу требуется HTTPS.";
            if (request.responseCode >= 500)
                return "Сервис временно недоступен. Попробуйте позже.";
            return "Сервер отклонил запрос (код " + request.responseCode + ").";
        }

        internal static bool CanBeginAuthentication(bool hasActiveSession) => !hasActiveSession;

        internal static void CheckActiveSessionAuthenticationGuard()
        {
            if (!CanBeginAuthentication(false) || CanBeginAuthentication(true))
                throw new System.InvalidOperationException("Вход в другой аккаунт должен требовать завершения текущей сессии");
        }

        internal static bool TryNormalizeSecureApiBase(string value,out string normalized,out string error)
        {
            normalized=null;
            error=null;
            if(!System.Uri.TryCreate(value?.Trim(),System.UriKind.Absolute,out var uri) ||
               !string.Equals(uri.Scheme,System.Uri.UriSchemeHttps,System.StringComparison.OrdinalIgnoreCase) ||
               string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo) ||
               !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                error="Для безопасной авторизации укажите адрес API по HTTPS без логина, пароля и параметров.";
                return false;
            }

            normalized=uri.GetLeftPart(System.UriPartial.Path).TrimEnd('/');
            if(string.IsNullOrEmpty(normalized) ||
               !string.Equals(normalized,DefaultApiBaseUrl,System.StringComparison.OrdinalIgnoreCase))
            {
                normalized=null;
                error="Адрес сервера Island 39 не совпадает с защищённой конфигурацией игры.";
                return false;
            }
            return true;
        }

        internal static bool TryNormalizeGameHost(string value, out string normalized, out string error)
        {
            normalized = null;
            error = null;
            string host = value?.Trim();
            if (string.IsNullOrEmpty(host) || host.Length > 253 || host.Contains(":") || host.Contains("/") ||
                host.Contains("\\") || host.Contains(" ") || host.Contains("\t") || host.Contains("\r") ||
                host.Contains("\n") || host.Contains("@") || host.Contains("?") || host.Contains("#"))
            {
                error = "Не настроен безопасный адрес игрового сервера.";
                return false;
            }

            string normalizedHost = host.TrimEnd('.');
            string[] labels = normalizedHost.Split('.');
            foreach (string label in labels)
            {
                if (label.Length == 0 || label.Length > 63 || label[0] == '-' || label[label.Length - 1] == '-')
                {
                    error = "Не настроен безопасный адрес игрового сервера.";
                    return false;
                }
                foreach (char character in label)
                {
                    if ((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') ||
                        (character >= '0' && character <= '9') || character == '-') continue;
                    error = "Не настроен безопасный адрес игрового сервера.";
                    return false;
                }
            }

            bool numericAddress = true;
            foreach (char character in normalizedHost)
                if ((character < '0' || character > '9') && character != '.') numericAddress = false;
            if (numericAddress)
            {
                if (!TryNormalizeStrictIpv4(normalizedHost, out normalizedHost))
                {
                    error = "Не настроен безопасный адрес игрового сервера.";
                    return false;
                }
            }

            normalized = normalizedHost;
            return true;
        }

        private static bool TryNormalizeStrictIpv4(string value, out string normalized)
        {
            normalized = null;
            string[] octets = value.Split('.');
            if (octets.Length != 4) return false;

            var canonical = new System.Text.StringBuilder(value.Length);
            for (int i = 0; i < octets.Length; i++)
            {
                string octet = octets[i];
                if (octet.Length == 0 || octet.Length > 3 || (octet.Length > 1 && octet[0] == '0'))
                    return false;

                int number = 0;
                for (int j = 0; j < octet.Length; j++)
                {
                    char digit = octet[j];
                    if (digit < '0' || digit > '9') return false;
                    number = number * 10 + digit - '0';
                }
                if (number > 255) return false;

                if (i > 0) canonical.Append('.');
                canonical.Append(number);
            }

            normalized = canonical.ToString();
            return true;
        }

        internal static bool TryNormalizeLaunchHost(string value, bool requireSession, out string normalized, out string error)
        {
            normalized = null;
            error = null;
            if (requireSession)
                return TryNormalizeGameHost(value, out normalized, out error);

            string host = value?.Trim();
            if (System.Net.IPAddress.TryParse(host, out var address) &&
                address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                normalized = address.ToString();
                return true;
            }

            error = "Для подключения в LAN введите корректный IPv4-адрес сервера.";
            return false;
        }

#if UNITY_EDITOR
        internal static void CheckSecureApiUrlParsing()
        {
            using (var request = UnityWebRequest.Get("https://api.example.test/v2/session"))
            {
                LocalSession.PreventRedirects(request);
                if (request.redirectLimit != 0)
                    throw new System.InvalidOperationException("Запрос API не должен следовать перенаправлениям");
            }

            if(!TryNormalizeSecureApiBase(DefaultApiBaseUrl,out var defaultApi,out _) ||
               defaultApi!=DefaultApiBaseUrl ||
               !TryNormalizeSecureApiBase("HTTPS://ISLAND39.LOCAL:8010/",out var accepted,out _) ||
               accepted!=DefaultApiBaseUrl ||
               TryNormalizeSecureApiBase("https://api.example.test:8443/persistence/",out _,out _) ||
               TryNormalizeSecureApiBase("https://192.168.0.121:8010",out _,out _) ||
               TryNormalizeSecureApiBase("http://api.example.test",out _,out _) ||
               TryNormalizeSecureApiBase("https://user:pass@api.example.test",out _,out _) ||
               TryNormalizeSecureApiBase("https://api.example.test/path?token=x",out _,out _) ||
               TryNormalizeSecureApiBase("https://api.example.test/path#fragment",out _,out _) ||
               TryNormalizeSecureApiBase("api.example.test",out _,out _))
                throw new System.InvalidOperationException("Проверка безопасного адреса API авторизации");
        }

        internal static void CheckGameHostConfiguration()
        {
            if (!TryNormalizeGameHost(IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName, out string host, out _) ||
                host != "island39.local" ||
                !TryNormalizeLaunchHost("island39.local", true, out string authenticatedHost, out _) ||
                authenticatedHost != "island39.local" ||
                TryNormalizeLaunchHost("island39.local", false, out _, out _) ||
                !TryNormalizeLaunchHost(" 192.168.0.121 ", false, out string lanHost, out _) ||
                lanHost != "192.168.0.121" ||
                !TryNormalizeGameHost(" 192.168.0.121 ", out string ipv4, out _) || ipv4 != "192.168.0.121" ||
                TryNormalizeGameHost("https://island39.local", out _, out _) ||
                TryNormalizeGameHost("island39.local:7777", out _, out _) ||
                TryNormalizeGameHost("island39.local/path", out _, out _) ||
                TryNormalizeGameHost("999.999.999.999", out _, out _) ||
                TryNormalizeGameHost("1.2.3", out _, out _) ||
                TryNormalizeGameHost("192.168.000.121", out _, out _) ||
                TryNormalizeGameHost("192.168.0.256", out _, out _) ||
                !TryNormalizeGameHost("192.168.0.121", out string strictIpv4, out _) || strictIpv4 != "192.168.0.121" ||
                TryNormalizeGameHost("bad..local", out _, out _))
                throw new System.InvalidOperationException("Проверка адреса игрового сервера");

            if(!TryReadGameServerEndpoint(new GameServerStatusResponse
                {world_id="Island 39",host="island39.local",port=7777,online=true,players_known=true,players=0},out string advertisedHost,out ushort advertisedPort) ||
                advertisedHost!="island39.local" || advertisedPort!=7777 ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=true,players_known=false,players=-1},out _,out _) ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=true,players_known=false,players=0},out _,out _) ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="ISLAND39.LOCAL.",port=7777,online=true,players_known=true,players=1},out string normalizedHost,out _) ||
                normalizedHost!="ISLAND39.LOCAL" ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=true,players_known=true,players=64},out _,out _) ||
                TryReadGameServerEndpoint(null,out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Other",host="island39.local",port=7777},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="bad..local",port=7777},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=true,players_known=true,players=-1},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=true,players_known=true,players=65},out _,out _) ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=false,players=-1},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=7777,online=false,players=65},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="192.168.0.121",port=7777,online=true},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="another-island39.local",port=7777,online=true},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="island39.local",port=0},out _,out _) ||
                CanConnectToIsland(false,false,7777) || CanConnectToIsland(true,true,7777) ||
                CanConnectToIsland(true,false,0) || !CanConnectToIsland(true,false,7777) ||
                FormatGameServerDetails(7777)!="Игровой порт UDP: 7777" ||
                FormatGameServerDetails(24000)!="Игровой порт UDP: 24000" ||
                FormatGameServerDetails(0)!="Игровой порт не указан" ||
                FormatGameServerStatus(false, true, 2)!="Наш остров офлайн" ||
                FormatGameServerStatus(true, true, 0)!="Игровой сервер онлайн • 0 игроков" ||
                FormatGameServerStatus(true, true, 1)!="Игровой сервер онлайн • 1 игрок" ||
                FormatGameServerStatus(true, true, 2)!="Игровой сервер онлайн • 2 игрока" ||
                FormatGameServerStatus(true, true, 4)!="Игровой сервер онлайн • 4 игрока" ||
                FormatGameServerStatus(true, true, 5)!="Игровой сервер онлайн • 5 игроков" ||
                FormatGameServerStatus(true, true, 21)!="Игровой сервер онлайн • 21 игрок" ||
                FormatGameServerStatus(true, false, 0)!="Игровой сервер онлайн" ||
                FormatGameServerStatus(true, false, 2)!="Игровой сервер онлайн" ||
                FormatGameServerStatus(true, true, -1)!="Игровой сервер онлайн" ||
                FormatGameServerStatus(true, true, 65)!="Игровой сервер онлайн")
                throw new System.InvalidOperationException("Проверка адреса и порта сервера Island 39 из каталога");
        }
#endif
        internal static bool CanConnectToIsland(bool online,bool busy,ushort port) => online && !busy && port != 0;
        internal static void ClearServerEndpointState(ref bool online, ref string host, ref ushort port)
        {
            online = false;
            host = null;
            port = 7777;
        }
        internal static ServerListLoadingState CreateServerListLoadingState() => new ServerListLoadingState
        {
            ShowCatalog=true,
            ShowAuthentication=false,
            CanConnect=false,
            Details=ServerListLoadingDetails,
            Status=ServerListLoadingStatus
        };

        internal static void ApplyServerListScreens(bool showCatalog, GameObject catalog, GameObject account)
        {
            if(catalog)catalog.SetActive(showCatalog);
            if(account)account.SetActive(!showCatalog);
        }

#if UNITY_EDITOR
        internal static void CheckServerListSessionGate()
        {
            var catalog = new GameObject("Проверка каталога");
            var account = new GameObject("Проверка учётной записи");
            try
            {
                ApplyServerListScreens(false, catalog, account);
                if(catalog.activeSelf || !account.activeSelf)
                    throw new System.InvalidOperationException("До подтверждения сессии каталог должен быть скрыт");

                ApplyServerListScreens(true, catalog, account);
                if(!catalog.activeSelf || account.activeSelf)
                    throw new System.InvalidOperationException("После подтверждения сессии должен открываться каталог");
            }
            finally
            {
                DestroyImmediate(catalog);
                DestroyImmediate(account);
            }
        }
#endif

        internal static void CheckServerListLoadingState()
        {
            ServerListLoadingState state=CreateServerListLoadingState();
            bool online=true;
            string host="island39.local";
            ushort port=7788;
            ClearServerEndpointState(ref online,ref host,ref port);
            if(!state.ShowCatalog || state.ShowAuthentication || state.CanConnect ||
               state.Details!="Проверяем адрес игрового сервера…" ||
               state.Status!="Проверяем учётную запись…" ||
               !ServerListSessionError.Contains("снова выберите «Сетевая игра»") || CanConnectToIsland(false,false,7777) ||
               online || host!=null || port!=7777 || CanConnectToIsland(online,false,port))
                throw new System.InvalidOperationException("Проверка состояния загрузки списка серверов");
        }
        internal static string FormatGameServerDetails(ushort port) => port == 0
            ? "Игровой порт не указан"
            : "Игровой порт UDP: " + port.ToString(System.Globalization.CultureInfo.InvariantCulture);

        internal static string FormatGameServerStatus(bool online, bool playersKnown, int players)
        {
            if (!online) return "Наш остров офлайн";
            if (!playersKnown || players < 0 || players > 64) return "Игровой сервер онлайн";
            int count = players;
            int lastTwo = count % 100;
            int last = count % 10;
            string noun = lastTwo >= 11 && lastTwo <= 14 ? "игроков" :
                last == 1 ? "игрок" : last >= 2 && last <= 4 ? "игрока" : "игроков";
            return "Игровой сервер онлайн • " +
                   count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + noun;
        }

        internal static float CanvasMatch(int width, int height) => width > 0 && height > 0 && width < height ? 0f : 1f;

        internal static Vector2 CanvasReferenceResolution(int width, int height) =>
            width > 0 && height > 0 && width < height
                ? new Vector2(720f, 1280f)
                : new Vector2(1280f, 720f);

        internal static Rect[] ServerActionLayout(int safeHeight)
        {
            // Expand the panel on very short landscape screens so the server
            // details and three 48 px targets still fit without overlap.
            bool compact = safeHeight > 0 && safeHeight < 300;
            float panelHeight = Mathf.Max(1f, safeHeight * ServerPanelHeightFactor(safeHeight));
            float height = compact
                ? 48f / panelHeight
                : Mathf.Max(.11f, 48f / panelHeight);
            float[] centers = compact ? new[] { .57f, .34f, .11f } : new[] { .50f, .30f, .10f };
            var result = new Rect[centers.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = new Rect(.06f, centers[i] - height * .5f, .88f, height);
            return result;
        }

        internal static float ServerPanelHeightFactor(int safeHeight) =>
            safeHeight > 0 && safeHeight < 300 ? .92f : .84f;

        private void ApplyServerActionLayout()
        {
            if (!servers) return;
            int safeHeight = Mathf.RoundToInt(lastSafe.height);
            Rect[] layout = ServerActionLayout(safeHeight);
            RectTransform panel = servers.GetComponent<RectTransform>();
            float scale = CanvasScaleFactor(Screen.width, Screen.height);
            if (!panel || safeHeight <= 0 || scale <= 0f) return;
            bool compact = safeHeight < 300;
            panel.anchorMin = new Vector2(panel.anchorMin.x, compact ? .04f : .08f);
            panel.anchorMax = new Vector2(panel.anchorMax.x, compact ? .96f : .92f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            float panelHeight = safeHeight * ServerPanelHeightFactor(safeHeight);
            for (int i = 0; i < serverActionButtons.Length; i++)
            {
                Button button = serverActionButtons[i];
                if (!button) continue;
                RectTransform rect = button.GetComponent<RectTransform>();
                Rect target = layout[i];
                rect.anchorMin = new Vector2(target.xMin, target.center.y);
                rect.anchorMax = new Vector2(target.xMax, target.center.y);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                rect.sizeDelta = new Vector2(0f, target.height * panelHeight / scale);
                Text label = button.GetComponentInChildren<Text>();
                if (label) SetTextSize(label, 40);
            }

            if (compact)
            {
                SetVerticalPanelRect(serverTitleRect, .91f, .08f);
                SetVerticalPanelRect(serverNameRect, .82f, .08f);
                SetVerticalPanelRect(serverDetailsRect, .75f, .06f);
                SetVerticalPanelRect(serverStatusRect, .68f, .07f);
                SetPanelTextSize(serverTitleRect, 36);
                SetPanelTextSize(serverNameRect, 28);
                SetPanelTextSize(serverDetailsRect, 20);
                SetPanelTextSize(serverStatusRect, 20);
            }
            else
            {
                SetVerticalPanelRect(serverTitleRect, .84f, .14f);
                SetVerticalPanelRect(serverNameRect, .76f, .08f);
                SetVerticalPanelRect(serverDetailsRect, .69f, .06f);
                SetVerticalPanelRect(serverStatusRect, .60f, .08f);
                SetPanelTextSize(serverTitleRect, 46);
                SetPanelTextSize(serverNameRect, 38);
                SetPanelTextSize(serverDetailsRect, 26);
                SetPanelTextSize(serverStatusRect, 26);
            }
        }

        private static void SetVerticalPanelRect(RectTransform rect, float yMin, float height)
        {
            if (!rect) return;
            rect.anchorMin = new Vector2(rect.anchorMin.x, yMin);
            rect.anchorMax = new Vector2(rect.anchorMax.x, yMin + height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetPanelTextSize(RectTransform rect, int size)
        {
            if (!rect) return;
            Text text = rect.GetComponentInChildren<Text>();
            if (text) SetTextSize(text, size);
        }

        private static void SetTextSize(Text text, int size)
        {
            text.fontSize = size;
            if (text.resizeTextForBestFit) text.resizeTextMaxSize = size;
        }

        internal static float CanvasScaleFactor(int width, int height)
        {
            if (width <= 0 || height <= 0) return 0f;
            var reference = CanvasReferenceResolution(width, height);
            return CanvasMatch(width, height) == 0f
                ? width / reference.x
                : height / reference.y;
        }

        internal static bool IsInsideHorizontalBounds(float childMin, float childMax, float parentMin, float parentMax) =>
            childMin >= parentMin && childMax <= parentMax && childMax > childMin;

        internal static Vector2 ButtonHorizontalAnchors(bool homeButton, bool portrait) => homeButton
            ? (portrait ? new Vector2(.04f, .48f) : new Vector2(.37f, .65f))
            : new Vector2(.06f, .94f);

        private static readonly string[] HomeActionNames =
        {
            "ОДИНОЧНАЯ ИГРА", "СЕТЕВАЯ ИГРА", "ЛОКАЛЬНАЯ ПЕСОЧНИЦА", "НАСТРОЙКИ", "ПРОФИЛЬ"
        };

        internal static Rect[] HomeButtonLayout(bool portrait, int safeHeight)
        {
            float height = Mathf.Max(.095f, Mathf.Min(.23f, safeHeight > 0 ? 48f / safeHeight : .23f));
            float[] rowCenters = { .70f, .465f, .23f };
            var result = new Rect[HomeActionNames.Length];
            for (int i = 0; i < result.Length; i++)
            {
                int row = i / 2;
                float xMin = portrait ? (i % 2 == 0 ? .04f : .52f) : (i % 2 == 0 ? .37f : .68f);
                float xMax = portrait ? (i % 2 == 0 ? .48f : .96f) : (i % 2 == 0 ? .65f : .96f);
                result[i] = new Rect(xMin, rowCenters[row] - height * .5f,
                    xMax - xMin, height);
            }
            return result;
        }

        internal static void CheckResponsiveLayout()
        {
            var portraitHome = ButtonHorizontalAnchors(true, true);
            var landscapeHome = ButtonHorizontalAnchors(true, false);
            var cardButton = ButtonHorizontalAnchors(false, true);
            if (CanvasMatch(1080, 1920) != 0f || CanvasMatch(1920, 1080) != 1f ||
                CanvasMatch(0, 1080) != 1f ||
                CanvasReferenceResolution(1080, 1920) != new Vector2(720f, 1280f) ||
                CanvasReferenceResolution(320, 568) != new Vector2(720f, 1280f) ||
                CanvasReferenceResolution(1920, 1080) != new Vector2(1280f, 720f) ||
                CanvasReferenceResolution(844, 390) != new Vector2(1280f, 720f) ||
                40f * CanvasScaleFactor(320, 568) < 17f ||
                40f * CanvasScaleFactor(568, 320) < 17f ||
                CanvasScaleFactor(0, 1080) != 0f ||
                !IsInsideHorizontalBounds(cardButton.x, cardButton.y, 0f, 1f) ||
                !IsInsideHorizontalBounds(portraitHome.x, portraitHome.y, 0f, 1f) ||
                !IsInsideHorizontalBounds(landscapeHome.x, landscapeHome.y, 0f, 1f) ||
                IsInsideHorizontalBounds(-.01f, .90f, 0f, 1f))
                throw new System.InvalidOperationException("Проверка адаптивной раскладки главного меню");

            foreach (int safeHeight in new[] { 320, 390, 568, 844 })
            foreach (bool isPortrait in new[] { false, true })
            {
                Rect[] buttons = HomeButtonLayout(isPortrait, safeHeight);
                float minimumTouchHeight = safeHeight >= 209 ? 48f / safeHeight : 0f;
                for (int i = 0; i < buttons.Length; i++)
                {
                    Rect button = buttons[i];
                    if (button.xMin < 0f || button.xMax > 1f || button.yMin < 0f || button.yMax > 1f ||
                        button.height + .0001f < minimumTouchHeight)
                        throw new System.InvalidOperationException("Зона нажатия главного меню меньше 48 пикселей или выходит за Safe Area");
                    for (int j = i + 1; j < buttons.Length; j++)
                        if (button.Overlaps(buttons[j]))
                            throw new System.InvalidOperationException("Кнопки главного меню перекрываются");
                }
                if (!isPortrait && (buttons[0].xMin < .35f || buttons[0].Overlaps(new Rect(.035f, .80f, .285f, .18f))))
                    throw new System.InvalidOperationException("Кнопки альбомного меню перекрывают область логотипа");
                if (isPortrait && (buttons[0].Overlaps(new Rect(.10f, .80f, .80f, .18f)) ||
                    buttons[4].Overlaps(new Rect(.04f, .105f, .31f, .045f))))
                    throw new System.InvalidOperationException("Кнопки портретного меню перекрывают логотип или состояние запуска");
            }

            foreach (int safeHeight in new[] { 240, 280, 320, 390, 568, 844 })
            {
                Rect[] actions = ServerActionLayout(safeHeight);
                bool compact = safeHeight < 300;
                Rect[] content = compact ? new[]
                {
                    new Rect(.05f, .91f, .90f, .08f), // compact title
                    new Rect(.06f, .82f, .88f, .08f), // island name
                    new Rect(.08f, .75f, .84f, .06f), // advertised endpoint
                    new Rect(.06f, .68f, .88f, .07f)  // server state
                } : new[]
                {
                    new Rect(.05f, .84f, .90f, .14f), // title
                    new Rect(.06f, .76f, .88f, .08f), // island name
                    new Rect(.08f, .69f, .84f, .06f), // advertised endpoint
                    new Rect(.06f, .60f, .88f, .08f)  // server state
                };
                float physicalButtonHeight = actions[0].height * safeHeight * ServerPanelHeightFactor(safeHeight);
                float minimumTouchHeight = 48f;
                float contentBottom = compact ? .68f : .60f;
                if (physicalButtonHeight + .001f < minimumTouchHeight || actions[0].yMax > contentBottom ||
                    actions[2].yMin < 0f)
                    throw new System.InvalidOperationException("Кнопки списка серверов меньше заданной высоты или выходят за панель");
                for (int i = 0; i < content.Length; i++)
                {
                    if (content[i].yMin < actions[0].yMax)
                        throw new System.InvalidOperationException("Данные сервера перекрывают кнопку подключения");
                    for (int j = i + 1; j < content.Length; j++)
                        if (content[i].Overlaps(content[j]))
                            throw new System.InvalidOperationException("Панели списка серверов перекрываются");
                }
                for (int i = 0; i < actions.Length; i++)
                    for (int j = i + 1; j < actions.Length; j++)
                        if (actions[i].Overlaps(actions[j]))
                            throw new System.InvalidOperationException("Кнопки списка серверов перекрываются");

                if (safeHeight >= 300) CheckResponsiveSecondaryActions(safeHeight);
            }
        }

        private static void CheckResponsiveSecondaryActions(int safeHeight)
        {
            float accountHeight=safeHeight*.88f;
            float accountButton=ResponsiveActionHeight(accountHeight);
            Rect[] accountRows=
            {
                new Rect(.08f,.34f-accountButton*.5f,.40f,accountButton),
                new Rect(.52f,.34f-accountButton*.5f,.40f,accountButton),
                new Rect(.08f,.086f-accountButton*.5f,.40f,accountButton),
                new Rect(.52f,.086f-accountButton*.5f,.40f,accountButton)
            };
            Rect passwordField=new Rect(.08f,.52f-accountButton*.5f,.84f,accountButton);
            Rect usernameField=new Rect(.08f,.70f-accountButton*.5f,.84f,accountButton);
            Rect apiEndpoint=new Rect(.08f,.80f,.84f,.04f);
            Rect accountStatus=new Rect(.05f,.18f,.90f,.065f);
            if(accountButton*accountHeight+ .001f<48f || accountRows[0].yMax>passwordField.yMin ||
               accountRows[0].yMin<accountStatus.yMax || usernameField.yMax>apiEndpoint.yMin ||
               passwordField.yMin<.425f ||
               accountRows[2].yMin<0f || accountRows[2].yMax>accountStatus.yMin ||
               accountStatus.Overlaps(accountRows[2]))
                throw new System.InvalidOperationException("Кнопки входа и выхода должны иметь удобный размер и не перекрывать статус");
            for(int i=0;i<accountRows.Length;i++)
                for(int j=i+1;j<accountRows.Length;j++)
                    if(accountRows[i].Overlaps(accountRows[j]))
                        throw new System.InvalidOperationException("Кнопки профиля перекрываются");

            float lanHeight=safeHeight*.84f;
            float lanButton=ResponsiveActionHeight(lanHeight);
            float[] lanCenters={.45f,.27f,.09f};
            Rect[] lanRows=new Rect[lanCenters.Length];
            Rect lanAddressField=new Rect(.08f,.64f-lanButton*.5f,.84f,lanButton);
            for(int i=0;i<lanCenters.Length;i++)
            {
                lanRows[i]=new Rect(.06f,lanCenters[i]-lanButton*.5f,.88f,lanButton);
                if(lanRows[i].yMin<0f || lanRows[i].yMax>1f || lanButton*lanHeight+.001f<48f)
                    throw new System.InvalidOperationException("Кнопки LAN должны иметь удобный размер и помещаться в Safe Area");
                if(i==0 && lanRows[i].yMax>lanAddressField.yMin)
                    throw new System.InvalidOperationException("Кнопка LAN перекрывает поле адреса");
                for(int j=0;j<i;j++)
                    if(lanRows[i].Overlaps(lanRows[j]))
                        throw new System.InvalidOperationException("Кнопки LAN перекрываются");
            }

            float settingsHeight=safeHeight*.64f;
            float settingsBackHeight=Mathf.Max(.18f,48f/settingsHeight);
            float sliderHeight=Mathf.Max(.13f,48f/settingsHeight);
            Rect back=new Rect(.10f,.19f-settingsBackHeight*.5f,.80f,settingsBackHeight);
            Rect slider=new Rect(.10f,.45f-sliderHeight*.5f,.80f,sliderHeight);
            if(settingsBackHeight*settingsHeight+.001f<48f || sliderHeight*settingsHeight+.001f<48f ||
               back.yMin<0f || back.yMax>slider.yMin || slider.yMax>.58f || slider.yMin<.28f ||
               back.Overlaps(slider))
                throw new System.InvalidOperationException("Кнопка и ползунок настроек перекрываются или меньше 48 пикселей");
        }

        private void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (safe && (size != lastScreenSize || lastSafe != Screen.safeArea)) UpdateLayout();
        }

        private void UpdateLayout()
        {
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea.width > 0f && Screen.safeArea.height > 0f
                ? Screen.safeArea : new Rect(0f, 0f, Screen.width, Screen.height);
            if (safe)
            {
                safe.anchorMin=lastSafe.min/new Vector2(Screen.width,Screen.height);
                safe.anchorMax=lastSafe.max/new Vector2(Screen.width,Screen.height);
                safe.offsetMin=safe.offsetMax=Vector2.zero;
            }
            var canvas = safe ? safe.GetComponentInParent<Canvas>() : null;
            var scaler = canvas ? canvas.GetComponent<CanvasScaler>() : null;
            if (scaler)
            {
                scaler.referenceResolution = CanvasReferenceResolution(Screen.width, Screen.height);
                scaler.matchWidthOrHeight = CanvasMatch(Screen.width, Screen.height);
            }
            bool portrait = Screen.height > Screen.width;
            if (home)
            {
                Rect[] buttonLayout = HomeButtonLayout(portrait, Mathf.RoundToInt(lastSafe.height));
                for (int i = 0; i < HomeActionNames.Length; i++)
                {
                    Transform action = home.transform.Find(HomeActionNames[i]);
                    if (!action) continue;
                    RectTransform rect = action.GetComponent<RectTransform>();
                    if (!rect) continue;
                    Rect layout = buttonLayout[i];
                    rect.anchorMin = new Vector2(layout.xMin, layout.center.y);
                    rect.anchorMax = new Vector2(layout.xMax, layout.center.y);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    rect.sizeDelta = new Vector2(0f, layout.height * safe.rect.height);
                    rect.anchoredPosition = Vector2.zero;
                }
                if (portrait)
                {
                    SetHorizontalAnchors(home.transform.Find("Logo"), .10f, .90f);
                    SetHorizontalAnchors(home.transform.Find("Note"), .04f, .35f);
                    SetHorizontalAnchors(home.transform.Find("Launch status"), .04f, .35f);
                }
                else
                {
                    SetHorizontalAnchors(home.transform.Find("Logo"), .035f, .32f);
                    SetHorizontalAnchors(home.transform.Find("Note"), .04f, .35f);
                    SetHorizontalAnchors(home.transform.Find("Launch status"), .04f, .35f);
                }
            }
            ResizeActionButtons(lan);
            ResizeActionButtons(servers);
            ApplyServerActionLayout();
            ApplyAccountAndLanActionLayouts();
            ApplySettingsTouchTargets();
        }

        private void ApplyAccountAndLanActionLayouts()
        {
            float scale=CanvasScaleFactor(Screen.width,Screen.height);
            if(scale<=0f)return;
            if(auth)
            {
                float panelHeight=lastSafe.height*.88f;
                float height=ResponsiveActionHeight(panelHeight);
                // Keep the first row clear of the account status text. The lower
                // row remains inside the panel even when 48 pixels is the limit.
                ApplyActionButton(accountActionButtons[0],.34f,height,panelHeight,scale);
                ApplyActionButton(accountActionButtons[1],.34f,height,panelHeight,scale);
                ApplyActionButton(accountActionButtons[2],.086f,height,panelHeight,scale);
                ApplyActionButton(accountActionButtons[3],.086f,height,panelHeight,scale);
                ApplyInputTarget(username,.70f,height,panelHeight,scale);
                ApplyInputTarget(password,.52f,height,panelHeight,scale);
                if(authStatusPanel)
                {
                    authStatusPanel.anchorMin=new Vector2(authStatusPanel.anchorMin.x,.18f);
                    authStatusPanel.anchorMax=new Vector2(authStatusPanel.anchorMax.x,.245f);
                    authStatusPanel.offsetMin=authStatusPanel.offsetMax=Vector2.zero;
                }
            }
            if(lan)
            {
                float panelHeight=lastSafe.height*.84f;
                float height=ResponsiveActionHeight(panelHeight);
                ApplyActionButton(lanActionButtons[0],.45f,height,panelHeight,scale);
                ApplyActionButton(lanActionButtons[1],.27f,height,panelHeight,scale);
                ApplyActionButton(lanActionButtons[2],.09f,height,panelHeight,scale);
                ApplyInputTarget(lanAddress,.64f,height,panelHeight,scale);
            }
        }

        private static float ResponsiveActionHeight(float panelHeightPixels) =>
            panelHeightPixels<=0f?0f:Mathf.Max(.095f,48f/panelHeightPixels);

        private static void ApplyActionButton(Button button,float center,float normalizedHeight,
            float panelHeightPixels,float scale)
        {
            if(!button||panelHeightPixels<=0f||scale<=0f)return;
            RectTransform rect=button.GetComponent<RectTransform>();
            if(!rect)return;
            rect.anchorMin=new Vector2(rect.anchorMin.x,center);
            rect.anchorMax=new Vector2(rect.anchorMax.x,center);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            rect.sizeDelta=new Vector2(0f,normalizedHeight*panelHeightPixels/scale);
        }

        private static void ApplyInputTarget(InputField field,float center,float normalizedHeight,
            float panelHeightPixels,float scale)
        {
            if(!field||panelHeightPixels<=0f||scale<=0f)return;
            RectTransform rect=field.GetComponent<RectTransform>();
            if(!rect)return;
            rect.anchorMin=new Vector2(rect.anchorMin.x,center);
            rect.anchorMax=new Vector2(rect.anchorMax.x,center);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            rect.sizeDelta=new Vector2(0f,normalizedHeight*panelHeightPixels/scale);
        }

        private void ApplySettingsTouchTargets()
        {
            float scale=CanvasScaleFactor(Screen.width,Screen.height);
            if(scale<=0f||lastSafe.height<=0f)return;
            float panelHeight=lastSafe.height*.64f;
            if(settingsBackButton)
            {
                RectTransform rect=settingsBackButton.GetComponent<RectTransform>();
                if(rect)rect.sizeDelta=new Vector2(rect.sizeDelta.x,
                    Mathf.Max(0f,48f/scale-.18f*panelHeight/scale));
            }
            if(settingsSliderTrack)
            {
                settingsSliderTrack.anchorMin=new Vector2(settingsSliderTrack.anchorMin.x,.45f);
                settingsSliderTrack.anchorMax=new Vector2(settingsSliderTrack.anchorMax.x,.45f);
                settingsSliderTrack.sizeDelta=new Vector2(settingsSliderTrack.sizeDelta.x,
                    Mathf.Max(0f,48f/scale-.13f*panelHeight/scale));
            }
            if(settingsSliderHandle)
                settingsSliderHandle.sizeDelta=new Vector2(Mathf.Max(settingsSliderHandle.sizeDelta.x,48f/scale),
                    settingsSliderHandle.sizeDelta.y);
        }

        private static void ResizeActionButtons(GameObject panel)
        {
            if (!panel) return;
            foreach (Transform child in panel.transform)
                if (child.GetComponent<Button>()) SetHorizontalAnchors(child, .06f, .94f);
        }

        private static void SetHorizontalAnchors(Transform target, float min, float max)
        {
            if (!target) return;
            var rect = target.GetComponent<RectTransform>();
            if (!rect) return;
            rect.anchorMin = new Vector2(min, rect.anchorMin.y);
            rect.anchorMax = new Vector2(max, rect.anchorMax.y);
        }

        private void ShowSettings(bool show){ home.SetActive(!show);settings.SetActive(show); }
        private Image Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;
            var image=g.GetComponent<Image>();image.color=color;
            if(color==IslandTheme.Panel || color==IslandTheme.Surface) IslandTheme.StylePanel(image);
            return image;
        }
        private void Label(Transform parent,string value,int size,bool emphasis=false)
        {
            var g=new GameObject("Label",typeof(RectTransform),typeof(Text));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var t=g.GetComponent<Text>();t.text=value;t.alignment=TextAnchor.MiddleCenter;
            IslandTheme.StyleText(t,size,emphasis || size>=44);
        }
        private Button ButtonAt(Transform parent,string title,float y,Color color,UnityEngine.Events.UnityAction action)
        {
            bool portrait = Screen.height > Screen.width;
            bool homeButton = parent == (home ? home.transform : null);
            var horizontal = ButtonHorizontalAnchors(homeButton, portrait);
            Vector2 min = new Vector2(horizontal.x, y);
            Vector2 max = new Vector2(horizontal.y, y+.095f);
            if (homeButton)
            {
                Rect[] layout = HomeButtonLayout(portrait, Mathf.RoundToInt(Screen.safeArea.height > 0f
                    ? Screen.safeArea.height : Screen.height));
                int index = System.Array.IndexOf(HomeActionNames, title);
                if (index >= 0)
                {
                    min = new Vector2(layout[index].xMin, layout[index].center.y);
                    max = new Vector2(layout[index].xMax, layout[index].center.y);
                }
            }
            var image=Panel(parent,title,min,max,color);
            if (homeButton)
            {
                RectTransform rect = image.rectTransform;
                Rect[] layout = HomeButtonLayout(portrait, Mathf.RoundToInt(Screen.safeArea.height > 0f
                    ? Screen.safeArea.height : Screen.height));
                int index = System.Array.IndexOf(HomeActionNames, title);
                if (index >= 0) rect.sizeDelta = new Vector2(0f, layout[index].height * safe.rect.height);
            }
            var button=image.gameObject.AddComponent<Button>();
            IslandTheme.StyleAction(button,image,color==gold);
            Label(image.transform,action==null?title+" • Скоро":title,40,true);
            button.interactable=action!=null;if(action!=null)button.onClick.AddListener(action);
            return button;
        }
    }
}
