using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using UnityEngine.SceneManagement;

namespace IslandSurvival.UI
{
    public sealed partial class MainMenu : MonoBehaviour
    {
        private static string DefaultApiBaseUrl => "https://" + IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName + ":8010";
        private const string ServerListLoadingDetails = "Проверяем адрес игрового сервера…";
        private const string ServerListLoadingStatus = "Проверяем учётную запись…";
        private const string ServerListSessionError = "Не удалось проверить учётную запись. Проверьте сеть и снова нажмите «Сетевая игра».";
        internal struct ServerListLoadingState
        {
            internal bool ShowCatalog, ShowAuthentication, CanConnect;
            internal string Details, Status;
        }
        public Sprite background, logo;
        public string islandScene;
        private bool island39Online;
        private string island39Host;
        private ushort island39Port = 7777;
        [System.Serializable] private class Credentials {public string username,password;}
        [System.Serializable] private class PasswordChange {public string current_password, new_password;}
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
        private void LaunchIsland(int mode,string configuredAddress=null,bool requireSession=false,bool offlineSandbox=false)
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
                // Hosting binds the transport to all local interfaces; no user address is needed.
                host = "127.0.0.1";
            }
            else if(mode==2)
            {
                if(requireSession && !LocalSession.Active)
                {
                    IslandSurvival.Player.SandboxNetwork.RequestedMode = 0;
                    IslandSurvival.Player.SandboxNetwork.ClearPendingSecureJoin();
                    ReturnToAuthentication("Для сетевой игры сначала войдите в учётную запись", NoticeTone.Info);
                    return;
                }
                host=configuredAddress;
                if(!TryNormalizeLaunchHost(host, requireSession, out host, out string hostError))
                {
                    if (requireSession)
                    {
                        if (servers) SetScreen(servers, true);
                        SetServerNotice(hostError, NoticeTone.Error);
                    }
                    else SetNotice(lanNotice, hostError, NoticeTone.Error);
                    return;
                }
            }
            StartCoroutine(LoadIsland(scene, mode, host, requireSession, offlineSandbox));
        }

        private void RecoverFromIslandLaunchFailure(int mode, bool requireSession, string message)
        {
            launchBusy = false;
            IslandSurvival.Player.SandboxNetwork.RequestedMode = 0;
            IslandSurvival.Player.SandboxNetwork.ClearPendingSecureJoin();
            if (loadingPanel) SetScreen(loadingPanel, false);

            if (mode == 2 && requireSession)
            {
                if (home) SetScreen(home, false);
                if (lan) SetScreen(lan, false);
                if (auth) SetScreen(auth, false);
                if (servers) SetScreen(servers, true);
                SetServerNotice(message, NoticeTone.Error);
                if (connectToIslandButton)
                    connectToIslandButton.interactable = CanConnectToIsland(island39Online, AuthBusy, island39Port) && LocalSession.Active;
                return;
            }

            if (mode == 1 || mode == 2)
            {
                if (home) SetScreen(home, false);
                if (servers) SetScreen(servers, false);
                if (auth) SetScreen(auth, false);
                if (lan) SetScreen(lan, true);
                SetNotice(lanNotice, message, NoticeTone.Error);
                return;
            }

            if (lan) SetScreen(lan, false);
            if (servers) SetScreen(servers, false);
            if (auth) SetScreen(auth, false);
            if (home) SetScreen(home, true);
            SetNotice(homeNotice, message, NoticeTone.Error);
        }

        private IEnumerator LoadIsland(string scene, int mode, string host, bool requireSession, bool offlineSandbox)
        {
            launchBusy = true;
            SetNotice(homeNotice, "", NoticeTone.Info);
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
            IslandSurvival.Player.SandboxNetwork.OfflineSandbox = mode == 0 && offlineSandbox;
            IslandSurvival.Player.SandboxNetwork.RequireSecureGameTransport = mode == 2 && requireSession;
            if (mode != 0)
            {
                IslandSurvival.Player.SandboxNetwork.RequestedAddress = host;
                if (mode == 2 && !requireSession)
                {
                    PlayerPrefs.SetString("lan.address", host);
                    PlayerPrefs.Save();
                }
            }
            SetLoadingProgress(0f);
            SetScreen(loadingPanel, true);
            while (!operation.isDone)
            {
                SetLoadingProgress(Mathf.Clamp01(operation.progress / .9f));
                yield return null;
            }
        }
        private void OpenAuth()
        {
            SetScreen(home, false);
            SetScreen(auth, true);
            SetAccountSessionUi(LocalSession.Active);
            if (LocalSession.Active) StartCoroutine(ValidateSession());
            else SetAuthNotice("Войдите или зарегистрируйтесь для сетевой игры", NoticeTone.Info);
        }

        private void OpenPassword()
        {
            if (!LocalSession.Active || AuthBusy) return;
            SetScreen(auth, false);
            currentPassword.text = "";
            newPassword.text = "";
            SetNotice(passwordNotice, "После смены пароля войдите снова на всех устройствах.", NoticeTone.Info);
            SetScreen(passwordScreen, true);
        }

        private IEnumerator ChangePassword()
        {
            if (AuthBusy || !LocalSession.Active) yield break;
            if (!TryNormalizeSecureApiBase(LocalSession.Url, out string apiBase, out string urlError))
            {
                SetNotice(passwordNotice, urlError, NoticeTone.Error);
                yield break;
            }
            string current = currentPassword.text;
            string next = newPassword.text;
            if (current.Length < 10 || current.Length > 128)
            {
                SetNotice(passwordNotice, "Текущий пароль: от 10 до 128 символов", NoticeTone.Error);
                yield break;
            }
            if (next.Length < 10 || next.Length > 128)
            {
                SetNotice(passwordNotice, "Новый пароль: от 10 до 128 символов", NoticeTone.Error);
                yield break;
            }
            if (string.Equals(current, next, System.StringComparison.Ordinal))
            {
                SetNotice(passwordNotice, "Новый пароль должен отличаться от текущего", NoticeTone.Error);
                yield break;
            }
            AuthBusy = true;
            SetNotice(passwordNotice, "Смена пароля…", NoticeTone.Waiting);
            using (var req = new UnityWebRequest(apiBase + "/v2/password", "PUT"))
            {
                LocalSession.PreventRedirects(req);
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                    new PasswordChange { current_password = current, new_password = next })));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", "Bearer " + LocalSession.Token);
                req.timeout = 10;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    LocalSession.Clear();
                    currentPassword.text = "";
                    newPassword.text = "";
                    password.text = "";
                    SetNotice(passwordNotice, "Пароль изменён. Все сессии завершены — войдите с новым паролем.", NoticeTone.Success);
                    AuthBusy = false;
                    SetScreen(passwordScreen, false);
                    SetScreen(auth, true);
                    SetAccountSessionUi(false);
                    SetAuthNotice("Войдите с новым паролем", NoticeTone.Info);
                    yield break;
                }
                if (req.responseCode == 401) SetNotice(passwordNotice, "Неверный текущий пароль", NoticeTone.Error);
                else if (req.responseCode == 422) SetNotice(passwordNotice, "Сервер отклонил данные пароля. Проверьте длину пароля.", NoticeTone.Error);
                else SetNotice(passwordNotice, AuthenticationError(req), NoticeTone.Error);
            }
            AuthBusy = false;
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

        internal static void CheckPasswordChangeUiState()
        {
            var entryButton = new GameObject("Проверка входа в смену пароля");
            var description = new GameObject("Проверка описания входа");
            try
            {
                ApplyPasswordChangeEntryUi(true, entryButton, description);
                if (!entryButton.activeSelf || description.activeSelf)
                    throw new System.InvalidOperationException("Активная сессия должна показывать вход в смену пароля и скрывать описание входа");

                ApplyPasswordChangeEntryUi(false, entryButton, description);
                if (entryButton.activeSelf || !description.activeSelf)
                    throw new System.InvalidOperationException("Без сессии должно отображаться описание входа, а вход в смену пароля — скрываться");
            }
            finally
            {
                DestroyImmediate(entryButton);
                DestroyImmediate(description);
            }
        }
#endif
        private void OpenMatchBrowser()
        {
            if (LocalSession.Active) { OpenNetworkServers(); return; }
            ClearServerEndpointState(ref island39Online, ref island39Host, ref island39Port);
            SetScreen(home, false);
            SetScreen(servers, true);
            connectCaption.text = "Войти";
            serverDetails.text = "Домашний сервер  •  Wi-Fi";
            SetServerNotice("Войдите в аккаунт для игры на сервере Mac. Песочница доступна без входа.", NoticeTone.Info);
            connectToIslandButton.interactable = true;
        }

        private void OpenNetworkServers()
        {
            SetScreen(home, false);
            SetScreen(servers, false);
            if(!LocalSession.Active)
            {
                SetScreen(auth, true);
                SetAccountSessionUi(false);
                SetAuthNotice("Для сетевой игры войдите или зарегистрируйтесь", NoticeTone.Info);
                return;
            }
            ShowSessionValidationLoading();
            StartCoroutine(ValidateServerSession());
        }
        private void ShowServerListLoading()
        {
            if (connectCaption) connectCaption.text = "Подключиться";
            ServerListLoadingState state=CreateServerListLoadingState();
            island39Online=false;
            island39Host=null;
            if(connectToIslandButton)connectToIslandButton.interactable=state.CanConnect;
            if(serverDetails)serverDetails.text=state.Details;
            SetServerNotice(state.Status, NoticeTone.Waiting);
            ApplyServerListScreens(state.ShowCatalog, servers, auth);
        }
        private void ShowSessionValidationLoading()
        {
            ClearServerEndpointState(ref island39Online, ref island39Host, ref island39Port);
            if(connectToIslandButton)connectToIslandButton.interactable=false;
            ApplyServerListScreens(false, servers, auth);
            SetAccountSessionUi(LocalSession.Active);
            SetAuthNotice(ServerListLoadingStatus, NoticeTone.Waiting);
        }
        private IEnumerator ValidateServerSession()
        {
            if(AuthBusy || !LocalSession.Active) yield break;
            ShowSessionValidationLoading();
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                LocalSession.Clear();
                SetScreen(servers, false);
                SetAccountSessionUi(false);
                SetScreen(auth, true);
                SetAuthNotice(urlError, NoticeTone.Error);
                yield break;
            }
            AuthBusy=true;
            SetServerNotice("Проверка учётной записи…", NoticeTone.Waiting);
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
                        SetServerNotice("Проверка игрового сервера…", NoticeTone.Waiting);
                        using (var statusRequest = UnityWebRequest.Get(apiBase+"/v2/game-server/island-39/status"))
                        {
                            LocalSession.PreventRedirects(statusRequest);
                            statusRequest.SetRequestHeader("Authorization", "Bearer " + LocalSession.Token);
                            statusRequest.timeout=8;
                            yield return statusRequest.SendWebRequest();
                            if (statusRequest.responseCode == 401)
                            {
                                LocalSession.Clear();
                                AuthBusy = false;
                                ReturnToAuthentication("Сессия истекла. Войдите снова.");
                                yield break;
                            }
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
                                    SetServerNotice(FormatGameServerStatus(gameStatus.online,
                                        gameStatus.players_known, gameStatus.players), gameStatus.online ? NoticeTone.Success : NoticeTone.Offline);
                                }
                                else
                                {
                                    island39Host=null;
                                    serverDetails.text="Адрес игрового сервера не подтверждён";
                                    SetServerNotice("Не удалось прочитать состояние игрового сервера. Обновите список.", NoticeTone.Error);
                                }
                            }
                            else
                            {
                                serverDetails.text="Адрес игрового сервера недоступен";
                                SetServerNotice("Состояние игрового сервера недоступно. Обновите список.", NoticeTone.Error);
                            }
                        }
                        SetScreen(servers, true);
                    }
                    else
                    {
                        LocalSession.Clear();
                        SetScreen(servers, false);
                        SetAccountSessionUi(false);
                        SetScreen(auth, true);
                        SetAuthNotice("Ответ сервера некорректен. Войдите снова.", NoticeTone.Error);
                    }
                }
                else if(req.responseCode==401)
                {
                    LocalSession.Clear();
                    SetScreen(servers, false);
                    SetAccountSessionUi(false);
                    SetScreen(auth, true);
                    SetAuthNotice("Сессия истекла. Войдите снова.", NoticeTone.Error);
                }
                else
                {
                    ApplyServerListScreens(false, servers, auth);
                    SetAccountSessionUi(LocalSession.Active);
                    SetAuthNotice(ServerListSessionError, NoticeTone.Error);
                }
            }
            AuthBusy=false;
        }
        private void RefreshServerList()
        {
            if(!LocalSession.Active)
            {
                SetScreen(servers, false);SetScreen(auth, true);
                SetAccountSessionUi(false);
                SetAuthNotice("Для сетевой игры войдите или зарегистрируйтесь", NoticeTone.Info);
                return;
            }
            StartCoroutine(ValidateServerSession());
        }
        private void ConnectToIsland()
        {
            if(AuthBusy)return;
            if(!LocalSession.Active)
            {
                SetScreen(servers, false);SetScreen(auth, true);
                SetAccountSessionUi(false);
                SetAuthNotice("Сначала войдите в учётную запись", NoticeTone.Info);
                return;
            }
            if (!island39Online)
            {
                SetServerNotice("Сервер недоступен. Обновите список позже.", NoticeTone.Offline);
                return;
            }
            if (!TryNormalizeGameHost(island39Host, out string host, out string hostError) || island39Port == 0)
            {
                SetServerNotice(hostError ?? "Игровой порт не указан. Обновите список.", NoticeTone.Error);
                return;
            }
            StartCoroutine(AuthorizeAndConnect(host, island39Port));
        }
        private void ReturnToAuthentication(string message, NoticeTone tone = NoticeTone.Error)
        {
            if (servers) SetScreen(servers, false);
            if (auth) SetScreen(auth, true);
            SetAccountSessionUi(LocalSession.Active);
            SetAuthNotice(message, tone);
        }
        private IEnumerator AuthorizeAndConnect(string gameHost, ushort gamePort)
        {
            if(AuthBusy)yield break;
            if (!TryNormalizeGameHost(gameHost, out gameHost, out string hostError))
            {
                SetServerNotice(hostError, NoticeTone.Error);
                yield break;
            }
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                LocalSession.Clear();
                ReturnToAuthentication(urlError);
                yield break;
            }
            AuthBusy=true;
            SetServerNotice("Проверка учётной записи…", NoticeTone.Waiting);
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
                AuthBusy=false;
                if (LocalSession.Active)
                    SetServerNotice("Сессию проверить не удалось. Повторите попытку.", NoticeTone.Error);
                else
                    ReturnToAuthentication("Сессия истекла. Войдите снова.");
                yield break;
            }
            if (!LocalSession.Active)
            {
                AuthBusy=false;
                ReturnToAuthentication("Сессия завершена. Войдите снова.");
                yield break;
            }
            SetServerNotice("Проверка доступности острова…", NoticeTone.Waiting);
            using (var statusRequest=UnityWebRequest.Get(apiBase+"/v2/game-server/island-39/status"))
            {
                LocalSession.PreventRedirects(statusRequest);
                statusRequest.SetRequestHeader("Authorization", "Bearer " + LocalSession.Token);
                statusRequest.timeout=8;
                yield return statusRequest.SendWebRequest();
                if (statusRequest.responseCode == 401)
                {
                    LocalSession.Clear();
                    AuthBusy = false;
                    ReturnToAuthentication("Сессия истекла. Войдите снова.");
                    yield break;
                }
                GameServerStatusResponse live=null;
                if(statusRequest.result==UnityWebRequest.Result.Success)
                {
                    try{live=JsonUtility.FromJson<GameServerStatusResponse>(statusRequest.downloadHandler.text);}
                    catch(System.Exception exception){Debug.LogWarning("Не удалось прочитать состояние игрового сервера: "+exception.GetType().Name);}
                }
                if(!TryReadGameServerEndpoint(live,out gameHost,out ushort livePort) || !live.online)
                {
                    island39Online=false;
                    AuthBusy=false;
                    SetServerNotice(live!=null && !live.online
                        ? "Сервер недоступен. Обновите список позже."
                        : "Не удалось подтвердить адрес игрового сервера. Обновите список.", live!=null && !live.online ? NoticeTone.Offline : NoticeTone.Error);
                    yield break;
                }
                gamePort=livePort;
                island39Host=gameHost;
                island39Port=gamePort;
            }
            SetServerNotice("Получение одноразового допуска…", NoticeTone.Waiting);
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
                    AuthBusy=false;
                    if (expired) ReturnToAuthentication("Сессия истекла. Войдите снова.");
                    else SetServerNotice(AuthenticationError(ticketRequest), NoticeTone.Error);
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
                    AuthBusy=false;
                    SetServerNotice("Сервер авторизации вернул некорректный допуск. Повторите попытку.", NoticeTone.Error);
                    yield break;
                }
                IslandSurvival.Player.SandboxNetwork.RequestedAdmissionTicket = ticket.ticket;
            }
            AuthBusy=false;
            SetScreen(servers, false);
            IslandSurvival.Player.SandboxNetwork.RequestedGamePort=gamePort;
            LaunchIsland(2,gameHost,true);
        }
        private IEnumerator ValidateSession()
        {
            if (AuthBusy || !LocalSession.Active) yield break;
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                LocalSession.Clear();
                SetAccountSessionUi(false);
                SetAuthNotice(urlError, NoticeTone.Error);
                yield break;
            }
            AuthBusy=true;
            SetAuthNotice("Проверка сессии…", NoticeTone.Waiting);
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
                        SetAuthNotice("Сессия активна", NoticeTone.Success);
                    else
                    {
                        LocalSession.Clear();
                        SetAuthNotice("Сервер вернул некорректное состояние сессии. Войдите снова.", NoticeTone.Error);
                    }
                }
                else if (req.responseCode==401)
                {
                    LocalSession.Clear();
                    SetAuthNotice("Сессия истекла. Войдите снова.", NoticeTone.Error);
                }
                else SetAuthNotice("Не удалось проверить сессию. Проверьте сеть и повторите.", NoticeTone.Error);
            }
            AuthBusy=false;
            SetAccountSessionUi(LocalSession.Active);
        }
        private IEnumerator Logout()
        {
            if (AuthBusy) yield break;
            if (!LocalSession.Active)
            {
                SetAccountSessionUi(false);
                SetAuthNotice("Активной сессии нет", NoticeTone.Info);
                yield break;
            }
            if(!TryNormalizeSecureApiBase(LocalSession.Url,out string apiBase,out string urlError))
            {
                SetAuthNotice(urlError+" Токен не отправлен.", NoticeTone.Error);
                yield break;
            }
            AuthBusy=true;
            SetAuthNotice("Завершение сессии…", NoticeTone.Waiting);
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
                    SetAuthNotice("Сессия завершена", NoticeTone.Success);
                }
                else SetAuthNotice("Не удалось завершить сессию на сервере. Проверьте сеть и повторите.", NoticeTone.Error);
            }
            AuthBusy=false;
        }
        private IEnumerator Authenticate(bool register)
        {
            if(AuthBusy)yield break;
            if(!CanBeginAuthentication(LocalSession.Active))
            {
                SetAuthNotice("Сначала завершите текущую сессию, чтобы войти в другой аккаунт.", NoticeTone.Error);
                yield break;
            }
            if(!TryNormalizeSecureApiBase(DefaultApiBaseUrl,out string url,out string urlError))
            {SetAuthNotice(urlError, NoticeTone.Error);yield break;}
            string login=username.text.Trim();
            if(!System.Text.RegularExpressions.Regex.IsMatch(login,@"\A[a-zA-Z0-9_-]{3,40}\z"))
            {SetAuthNotice("Логин: 3–40 символов, латиница, цифры, дефис или подчёркивание", NoticeTone.Error);yield break;}
            string secret=password.text;
            if(register && !string.Equals(secret,confirmPassword.text,System.StringComparison.Ordinal))
            {SetAuthNotice("Пароли не совпадают. Повторите пароль.", NoticeTone.Error);yield break;}
            if(secret.Length<10||secret.Length>128)
            {SetAuthNotice("Пароль должен содержать от 10 до 128 символов", NoticeTone.Error);yield break;}
            bool sessionCreated=false;
            AuthBusy=true;SetAuthNotice(register ? "Регистрация…" : "Вход в учётную запись…", NoticeTone.Waiting);
            using(var req=new UnityWebRequest(url+(register?"/v2/register":"/v2/login"),"POST"))
            {
                LocalSession.PreventRedirects(req);
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Credentials{username=login,password=secret})));
                req.downloadHandler=new DownloadHandlerBuffer();req.SetRequestHeader("Content-Type","application/json");req.timeout=10;
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success)
                {
                    SessionResponse session=null;
                    try{session=JsonUtility.FromJson<SessionResponse>(req.downloadHandler.text);}
                    catch(System.Exception exception){Debug.LogWarning("Не удалось прочитать ответ входа: "+exception.GetType().Name);}
                    if(session!=null && System.Guid.TryParse(session.player_id,out var id) && id != System.Guid.Empty &&
                       System.Text.RegularExpressions.Regex.IsMatch(session.token ?? "", @"\A[A-Za-z0-9_-]{43}\z"))
                    {
                        LocalSession.Set(url,session.player_id,session.token);
                        password.text=confirmPassword.text="";creatingAccount=false;SetAuthNotice("Вход выполнен. Проверка сессии…", NoticeTone.Waiting);sessionCreated=true;
                    }
                    else SetAuthNotice("Некорректный ответ сервера", NoticeTone.Error);
                }
                else if(req.responseCode==422)SetAuthNotice("Сервер отклонил данные. Проверьте логин и пароль.", NoticeTone.Error);
                else if(req.responseCode==409)SetAuthNotice("Этот логин уже занят", NoticeTone.Error);
                else if(req.responseCode==401)SetAuthNotice("Неверный логин или пароль", NoticeTone.Error);
                else SetAuthNotice(AuthenticationError(req), NoticeTone.Error);
            }
            AuthBusy=false;
            if(sessionCreated)
            {
                SetScreen(auth, false);
                yield return ValidateServerSession();
            }
        }

        internal static string AuthenticationError(UnityWebRequest request)
        {
            if (request != null && request.responseCode == 429) return "Слишком много попыток. Подождите минуту.";
            if (request == null) return "Не удалось выполнить запрос. Повторите попытку.";
            if (request.responseCode == 0)
                return "Не удалось связаться с сервером. Подключитесь к той же сети Wi-Fi, что и Mac.";
            if (request.responseCode == 400)
                return "Сервер не принял запрос. Проверьте введённые данные.";
            if (request.responseCode == 401)
                return "Сессия недействительна. Войдите снова.";
            if (request.responseCode == 409)
                return "Этот логин уже занят.";
            if (request.responseCode == 422)
                return "Сервер отклонил данные. Проверьте логин и пароль.";
            if (request.responseCode == 426)
                return "Сервер требует защищённое подключение.";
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
                error="Некорректный адрес защищённой авторизации. Проверьте конфигурацию игры.";
                return false;
            }

            normalized=uri.GetLeftPart(System.UriPartial.Path).TrimEnd('/');
            if(string.IsNullOrEmpty(normalized) ||
               !string.Equals(normalized,DefaultApiBaseUrl,System.StringComparison.OrdinalIgnoreCase))
            {
                normalized=null;
                error="Адрес сервера «Остров 39» не совпадает с защищённой конфигурацией игры.";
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

            error = "Для локальной игры введите корректный сетевой адрес сервера (четыре числа через точку).";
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
               !TryNormalizeSecureApiBase(DefaultApiBaseUrl.ToUpperInvariant()+"/",out var accepted,out _) ||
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
                host != IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName ||
                !TryNormalizeLaunchHost(IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName, true, out string authenticatedHost, out _) ||
                authenticatedHost != IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName ||
                TryNormalizeLaunchHost(IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName, false, out _, out _) ||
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
                {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=true,players_known=true,players=0},out string advertisedHost,out ushort advertisedPort) ||
                advertisedHost!=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName || advertisedPort!=7777 ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=true,players_known=false,players=-1},out _,out _) ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=true,players_known=false,players=0},out _,out _) ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName.ToUpperInvariant()+".",port=7777,online=true,players_known=true,players=1},out string normalizedHost,out _) ||
                normalizedHost!=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName.ToUpperInvariant() ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=true,players_known=true,players=64},out _,out _) ||
                TryReadGameServerEndpoint(null,out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Other",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="bad..local",port=7777},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=true,players_known=true,players=-1},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=true,players_known=true,players=65},out _,out _) ||
                !TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=false,players=-1},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=7777,online=false,players=65},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="192.168.0.121",port=7777,online=true},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host="another-island39.local",port=7777,online=true},out _,out _) ||
                TryReadGameServerEndpoint(new GameServerStatusResponse
                    {world_id="Island 39",host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName,port=0},out _,out _) ||
                CanConnectToIsland(false,false,7777) || CanConnectToIsland(true,true,7777) ||
                CanConnectToIsland(true,false,0) || !CanConnectToIsland(true,false,7777) ||
                FormatGameServerDetails(7777)!="Игровой порт: 7777" ||
                FormatGameServerDetails(24000)!="Игровой порт: 24000" ||
                FormatGameServerDetails(0)!="Игровой порт не указан" ||
                FormatGameServerStatus(false, true, 2)!="Сервер недоступен" ||
                FormatGameServerStatus(true, true, 0)!="Сервер доступен • 0 игроков" ||
                FormatGameServerStatus(true, true, 1)!="Сервер доступен • 1 игрок" ||
                FormatGameServerStatus(true, true, 2)!="Сервер доступен • 2 игрока" ||
                FormatGameServerStatus(true, true, 4)!="Сервер доступен • 4 игрока" ||
                FormatGameServerStatus(true, true, 5)!="Сервер доступен • 5 игроков" ||
                FormatGameServerStatus(true, true, 21)!="Сервер доступен • 21 игрок" ||
                FormatGameServerStatus(true, false, 0)!="Сервер доступен" ||
                FormatGameServerStatus(true, false, 2)!="Сервер доступен" ||
                FormatGameServerStatus(true, true, -1)!="Сервер доступен" ||
                FormatGameServerStatus(true, true, 65)!="Сервер доступен")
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
            if (connectCaption) connectCaption.text = "Подключиться";
            ServerListLoadingState state=CreateServerListLoadingState();
            bool online=true;
            string host=IslandSurvival.Player.NetworkTransportSecurity.ServerCommonName;
            ushort port=7788;
            ClearServerEndpointState(ref online,ref host,ref port);
            if(!state.ShowCatalog || state.ShowAuthentication || state.CanConnect ||
               state.Details!="Проверяем адрес игрового сервера…" ||
               state.Status!="Проверяем учётную запись…" ||
               !ServerListSessionError.Contains("снова нажмите «Сетевая игра»") || CanConnectToIsland(false,false,7777) ||
               online || host!=null || port!=7777 || CanConnectToIsland(online,false,port))
                throw new System.InvalidOperationException("Проверка состояния загрузки списка серверов");
        }
        internal static string FormatGameServerDetails(ushort port) => port == 0
            ? "Игровой порт не указан"
            : "Игровой порт: " + port.ToString(System.Globalization.CultureInfo.InvariantCulture);

        internal static string FormatGameServerStatus(bool online, bool playersKnown, int players)
        {
            if (!online) return "Сервер недоступен";
            if (!playersKnown || players < 0 || players > 64) return "Сервер доступен";
            int count = players;
            int lastTwo = count % 100;
            int last = count % 10;
            string noun = lastTwo >= 11 && lastTwo <= 14 ? "игроков" :
                last == 1 ? "игрок" : last >= 2 && last <= 4 ? "игрока" : "игроков";
            return "Сервер доступен • " +
                   count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + noun;
        }

    }
}
