using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IslandSurvival.UI
{
    public sealed partial class MainMenu
    {
        private sealed class ConnectionNotice
        {
            public Image Plate, Icon;
            public Text Label;
            public NoticeTone Tone;
            public bool UsesSystemArtwork;
            public float ChangedAt;
        }

        private ConnectionNotice authNotice, serverNotice, passwordNotice;

        private static Sprite AccessSprite(string name) => Resources.Load<Sprite>("IslandUI/Access/" + name);

        private static Image AccessImage(Transform parent, string name, string sprite, bool sliced)
        {
            var image = Panel(parent, name, Color.white);
            image.sprite = sprite == "panel" ? IslandArt.Sprite(ArtSurface.AccessPanel) : AccessSprite(sprite);
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.raycastTarget = false;
            return image;
        }

        private void AccessBackplates(Transform parent, float split)
        {
            var info = AccessImage(parent, "Information plate", "panel", true);
            Place(info.rectTransform, R(.025f, .025f, .475f, .975f), R(.025f, split, .975f, .985f));
            var controls = AccessImage(parent, "Controls plate", "panel", true);
            Place(controls.rectTransform, R(.485f, .025f, .975f, .975f), R(.025f, .005f, .975f, split - .008f));
        }

        private IslandButton AccessButton(Transform parent, string title, string icon, bool primary, UnityAction action,
            Rect wide, Rect narrow, int size = 34)
        {
            return MenuButton(parent, title, primary, action, wide, narrow, size, icon,
                primary ? ArtSurface.MenuPrimary : ArtSurface.MenuSecondary, customIcon: AccessSprite("icon_" + icon));
        }

        private InputField AccountField(Transform parent, string title, string hint, string icon, bool secret, Rect wide, Rect narrow)
        {
            var row = Panel(parent, title, Color.clear);
            row.raycastTarget = false;
            Place(row.rectTransform, wide, narrow, true);
            var image = Panel(row.transform, "Input", IslandTheme.Surface);
            var field = image.gameObject.AddComponent<InputField>();
            IslandTheme.StyleField(field, image, ArtSurface.AccountField);

            var glyph = AccessImage(image.transform, "Field icon", "icon_" + icon, false);
            SetRect(glyph.rectTransform, R(.037f, .29f, .131f, .71f));
            glyph.color = IslandTheme.Accent;
            var caption = Label(image.transform, title, 16, true, TextAnchor.MiddleLeft);
            caption.color = IslandTheme.MutedText;
            SetRect(caption.rectTransform, R(.167f, .57f, .966f, .935f));
            var text = Label(image.transform, "", 19, false, TextAnchor.MiddleLeft);
            text.resizeTextForBestFit = false;
            text.supportRichText = false;
            SetRect(text.rectTransform, R(.167f, .065f, .966f, .564f));
            var placeholder = Label(image.transform, hint, 18, false, TextAnchor.MiddleLeft);
            placeholder.color = IslandTheme.MutedText;
            SetRect(placeholder.rectTransform, R(.167f, .065f, .966f, .564f));
            field.textComponent = text;
            field.placeholder = placeholder;
            field.contentType = secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
            if (!secret) field.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = secret ? 128 : 40;
            field.asteriskChar = '•';
            field.caretColor = IslandTheme.Accent;
            field.customCaretColor = true;
            field.selectionColor = new Color32(255,154,74,85);
            return field;
        }

        private ConnectionNotice BuildNotice(Transform parent, string name, Rect wide, Rect narrow, bool system = false)
        {
            var plate = AccessImage(parent, name, "notice_info", true);
            Place(plate.rectTransform, wide, narrow, layoutContent: system);
            var icon = AccessImage(plate.transform, "Status symbol", "status_info", false);
            SetRect(icon.rectTransform, R(.04f, .25f, .125f, .75f));
            var text = Label(plate.transform, "", 19, false, TextAnchor.MiddleLeft);
            SetRect(text.rectTransform, R(.16f, .08f, .951f, .92f));
            return new ConnectionNotice { Plate = plate, Icon = icon, Label = text, UsesSystemArtwork = system };
        }

        private static void SetNotice(ConnectionNotice notice, string message, NoticeTone tone)
        {
            if (notice == null) return;
            notice.Plate.sprite = IslandArt.Sprite(notice.UsesSystemArtwork ? SystemArtwork.NoticeSurface(tone) : ConnectionArtwork.Surface(tone));
            notice.Icon.sprite = notice.UsesSystemArtwork ? SystemArtwork.NoticeIcon(tone) : ConnectionArtwork.Icon(tone);
            if (notice.UsesSystemArtwork) notice.Plate.gameObject.SetActive(!string.IsNullOrEmpty(message));
            notice.Icon.rectTransform.localRotation = Quaternion.identity;
            notice.Icon.color = notice.UsesSystemArtwork ? SystemArtwork.NoticeColor(tone) : Color.white;
            notice.Label.text = message;
            notice.Tone = tone;
            notice.ChangedAt = Time.unscaledTime;
            if (tone == NoticeTone.Error) IslandUiAudio.Error();
            else if (tone == NoticeTone.Success) IslandUiAudio.Confirm();
        }

        private void SetAuthNotice(string message, NoticeTone tone) => SetNotice(authNotice, message, tone);
        private void SetServerNotice(string message, NoticeTone tone) => SetNotice(serverNotice, message, tone);

        private static void AnimateNotice(ConnectionNotice notice)
        {
            if (notice == null || !notice.Plate.gameObject.activeInHierarchy) return;
            float age = Mathf.Max(0f, Time.unscaledTime - notice.ChangedAt);
            if (notice.Tone == NoticeTone.Waiting)
                notice.Icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(age * 180f, 360f));
            float pulse = IslandMotion.Pulse(age);
            Color tint = Color.Lerp(notice.UsesSystemArtwork ? SystemArtwork.NoticeColor(notice.Tone) : Color.white, IslandTheme.Accent, pulse * .32f);
            if (notice.Icon.color != tint) notice.Icon.color = tint;
        }

        private InputField confirmPassword;
        private Button submitAccount;
        private Text submitCaption, loginHint, connectCaption, refreshCaption;
        private Image loginMarker, registerMarker;
        private bool creatingAccount;

        private void SelectAccessMode(bool create)
        {
            if (AuthBusy || LocalSession.Active || creatingAccount == create) return;
            creatingAccount = create;
            password.text = confirmPassword.text = "";
            SetAccountSessionUi(false);
            SetAuthNotice(create ? "Используйте латиницу, цифры, дефис или подчёркивание."
                : "Войдите, чтобы выбрать сервер.", NoticeTone.Info);
        }

        private void CloseAccess()
        {
            if (AuthBusy) return;
            creatingAccount = false;
            username.text = password.text = confirmPassword.text = "";
            SetScreen(auth, false);
            if (accountFromBrowser) OpenMatchBrowser();
            else SetScreen(home, true);
        }

        private void ClosePassword()
        {
            if (AuthBusy) return;
            currentPassword.text = newPassword.text = "";
            SetScreen(passwordScreen, false);
            SetScreen(auth, true);
            SetAccountSessionUi(LocalSession.Active);
        }

        private void BuildAuth()
        {
            auth = ScreenPanel("Account");
            var root = auth.transform;
            // Cut the form out of the panorama with a dark solid panel and a copper rail.
            var shade = Panel(root, "Coast shadow", new Color32(10,16,20,218));
            shade.raycastTarget = false;
            Place(shade.rectTransform, R(.022f,.024f,.49f,.976f), R(.03f,.603f,.97f,.983f));
            var card = Panel(root, "Account form", new Color32(19,25,30,251));
            card.raycastTarget = false;
            Place(card.rectTransform, R(.49f,.024f,.978f,.976f), R(.03f,.016f,.97f,.603f));
            var rail = Panel(card.transform, "Copper", IslandTheme.Accent);
            rail.raycastTarget = false;
            SetRect(rail.rectTransform, R(.06f,.985f,.25f,1f));
            var seal = AccessImage(root, "Account seal", "account_seal", false);
            Place(seal.rectTransform,R(.055f,.79f,.126f,.928f),R(.07f,.912f,.176f,.967f));
            authTitle = MenuText(root, "ОСТРОВ 39", 29, true,
                R(.144f,.79f,.466f,.93f),R(.20f,.905f,.93f,.968f));
            authDescription = MenuText(root, "Личный профиль", 17, false,
                R(.061f,.656f,.451f,.774f),R(.07f,.85f,.93f,.901f));
            authDescription.color = IslandTheme.MutedText;
            loginButton = MenuButton(root, "Вход", false, () => SelectAccessMode(false),
                R(.06f,.428f,.22f,.632f),R(.07f,.745f,.42f,.835f),18);
            registerButton = MenuButton(root, "Регистрация", false, () => SelectAccessMode(true),
                R(.23f,.428f,.452f,.632f),R(.435f,.745f,.93f,.835f),18);
            Image Marker(Button button)
            {
                var bar = Panel(button.transform, "Selected tab", IslandTheme.Accent);
                bar.raycastTarget = false;
                SetRect(bar.rectTransform,R(.08f,.015f,.92f,.065f));
                return bar;
            }
            loginMarker = Marker(loginButton);
            registerMarker = Marker(registerButton);
            authNotice = BuildNotice(auth.transform, "Account status",
                R(.06f,.078f,.452f,.385f),R(.07f,.618f,.93f,.73f),system: true);
            SetAuthNotice("Войдите, чтобы выбрать сервер.", NoticeTone.Info);

            username = AccountField(root, "Логин", "3–40 символов", "person", false,
                R(.52f,.737f,.948f,.94f),R(.07f,.453f,.93f,.574f));
            password = AccountField(root, "Пароль", "10–128 символов", "lock", true,
                R(.52f,.511f,.948f,.714f),R(.07f,.319f,.93f,.44f));
            confirmPassword = AccountField(root, "Повторите пароль", "Ещё раз", "lock", true,
                R(.52f,.285f,.948f,.488f),R(.07f,.185f,.93f,.306f));
            loginHint = MenuText(root, "Нет аккаунта? Выберите «Регистрация».", 16, false,
                R(.53f,.301f,.94f,.46f),R(.08f,.185f,.92f,.30f));
            loginHint.color = IslandTheme.MutedText;
            submitAccount = MenuButton(root, "Войти", true, () => StartCoroutine(Authenticate(creatingAccount)),
                R(.655f,.057f,.948f,.261f),R(.34f,.045f,.93f,.161f),20);
            submitCaption = submitAccount.GetComponentInChildren<Text>(true);
            accountActions.Add(MenuButton(root, "Назад", false, CloseAccess,
                R(.52f,.057f,.644f,.261f),R(.07f,.045f,.325f,.161f),17));

            var session = AccessImage(root, "Account session", "panel", true);
            Place(session.rectTransform,R(.52f,.511f,.948f,.94f),R(.07f,.319f,.93f,.574f));
            var sessionSeal = AccessImage(session.transform, "Account symbol", "account_seal", false);
            SetRect(sessionSeal.rectTransform,R(.06f,.20f,.29f,.80f));
            var caption = Label(session.transform, "Вы вошли в игру. Выберите сервер для подключения.", 19, true, TextAnchor.MiddleLeft);
            SetRect(caption.rectTransform,R(.34f,.09f,.95f,.91f));
            authSessionState = session.gameObject;
            changePasswordEntryButton = AccessButton(root,"Сменить пароль","unlock",false,OpenPassword,
                R(.06f,.428f,.452f,.632f),R(.07f,.745f,.93f,.835f));
            accountNetworkButton = MenuButton(root,"К серверам",true,OpenNetworkServers,
                R(.655f,.057f,.948f,.261f),R(.34f,.045f,.93f,.161f));
            logoutButton = AccessButton(root,"Выйти из аккаунта","logout",false,() => StartCoroutine(Logout()),
                R(.52f,.285f,.948f,.488f),R(.07f,.185f,.93f,.306f),18);
            accountActions.AddRange(new[] { loginButton, registerButton, submitAccount, logoutButton,
                accountNetworkButton, changePasswordEntryButton });
            SetAccountSessionUi(LocalSession.Active);
            auth.SetActive(false);
        }

        private void BuildPassword()
        {
            passwordScreen = ScreenPanel("Password");
            AccessBackplates(passwordScreen.transform, .50f);
            MenuText(passwordScreen.transform, "Смена пароля", 42, true,
                R(.055f, .84f, .445f, .96f), R(.06f, .87f, .94f, .97f));
            var description = MenuText(passwordScreen.transform,
                "После смены пароля войдите снова на всех устройствах.", 29, false,
                R(.055f, .68f, .445f, .82f), R(.06f, .74f, .94f, .86f));
            description.color = IslandTheme.MutedText;
            currentPassword = AccountField(passwordScreen.transform, "Текущий пароль", "10–128 символов", "lock", true,
                R(.51f, .74f, .95f, .95f), R(.06f, .58f, .94f, .70f));
            newPassword = AccountField(passwordScreen.transform, "Новый пароль", "10–128 символов", "lock", true,
                R(.51f, .51f, .95f, .72f), R(.06f, .45f, .94f, .57f));
            passwordNotice = BuildNotice(passwordScreen.transform, "Password status",
                R(.51f, .05f, .95f, .26f), R(.06f, .12f, .94f, .29f), system: true);
            SetNotice(passwordNotice, "Пароль должен содержать от 10 до 128 символов.", NoticeTone.Info);
            changePasswordButton = AccessButton(passwordScreen.transform, "Сменить пароль", "unlock", true,
                () => StartCoroutine(ChangePassword()),
                R(.51f, .28f, .95f, .49f), R(.06f, .30f, .94f, .42f));
            passwordActions.Add(changePasswordButton);
            passwordActions.Add(AccessButton(passwordScreen.transform, "Назад", "back", false,
                ClosePassword,
                R(.055f, .05f, .445f, .26f), R(.06f, .01f, .49f, .11f)));
            passwordScreen.SetActive(false);
        }

        private void BuildServers()
        {
            servers = ScreenPanel("Servers");
            var root = servers.transform;
            var backdrop = Panel(root, "Server browser", new Color32(10, 15, 20, 244));
            backdrop.raycastTarget = false;
            Place(backdrop.rectTransform, R(.022f,.021f,.978f,.979f), R(.03f,.025f,.97f,.975f));
            MenuText(root, "Список серверов", 30, true,
                R(.055f,.736f,.47f,.94f), R(.07f,.862f,.93f,.96f));
            var card = Panel(root, "Island card", new Color32(28, 38, 44, 255));
            card.raycastTarget = false;
            Place(card.rectTransform, R(.055f,.314f,.945f,.71f), R(.07f,.326f,.93f,.738f));
            var illustration = AccessImage(root, "Island illustration", "island_card", false);
            Place(illustration.rectTransform, R(.065f,.342f,.404f,.683f), R(.09f,.58f,.91f,.721f));
            var name = MenuText(root, "Остров 39", 28, true,
                R(.429f,.59f,.925f,.694f), R(.101f,.508f,.899f,.578f));
            name.color = IslandTheme.Accent;
            serverDetails = MenuText(root, ServerListLoadingDetails, 17, false,
                R(.429f,.504f,.925f,.59f), R(.101f,.453f,.899f,.507f));
            serverDetails.color = IslandTheme.MutedText;
            serverNotice = BuildNotice(servers.transform, "Server status",
                R(.429f,.333f,.925f,.49f), R(.092f,.344f,.908f,.444f), system: true);
            SetServerNotice(ServerListLoadingStatus, NoticeTone.Waiting);
            connectToIslandButton = AccessButton(servers.transform, "Подключиться", "network", true, ConnectToIsland,
                R(.517f,.065f,.945f,.282f), R(.07f,.193f,.93f,.304f));
            connectCaption = connectToIslandButton.GetComponentInChildren<Text>(true);
            connectToIslandButton.interactable = false;
            serverActions.Add(connectToIslandButton);
            serverActions.Add(AccessButton(servers.transform, "Локальная сеть", "lan", false,
                () => { if (!AuthBusy) { SetScreen(servers, false); SetScreen(lan, true); } },
                R(.055f,.065f,.5f,.282f), R(.07f,.06f,.93f,.171f)));
            refreshServersButton = AccessButton(servers.transform, "Обновить", "refresh", false, RefreshServerList,
                R(.494f,.736f,.763f,.94f), R(.07f,.754f,.597f,.846f), 18);
            refreshCaption = refreshServersButton.GetComponentInChildren<Text>(true);
            serverActions.Add(refreshServersButton);
            serverActions.Add(AccessButton(servers.transform, "Назад", "back", false, CloseServers,
                R(.779f,.736f,.945f,.94f), R(.616f,.754f,.93f,.846f), 17));
            servers.SetActive(false);
        }

#if UNITY_EDITOR
        private void CheckAccessArtwork()
        {
            foreach (var field in new[] { username, password, confirmPassword, currentPassword, newPassword })
            {
                var image = field.targetGraphic as Image;
                if (!image || image.sprite != IslandArt.Sprite(ArtSurface.AccountField) ||
                    field.spriteState.pressedSprite != IslandArt.Sprite(ArtSurface.AccountField, ArtState.Pressed) ||
                    field.spriteState.selectedSprite != IslandArt.Sprite(ArtSurface.AccountField, ArtState.Active) ||
                    field.spriteState.disabledSprite != IslandArt.Sprite(ArtSurface.AccountField, ArtState.Disabled))
                    throw new System.InvalidOperationException("Не подключены состояния поля учётной записи");
            }
            foreach (var secretField in new[] { password, confirmPassword, currentPassword, newPassword })
                if (secretField.contentType != InputField.ContentType.Password)
                    throw new System.InvalidOperationException("Пароль должен быть скрыт");
            foreach (var notice in new[] { authNotice, serverNotice, passwordNotice })
            {
                foreach (NoticeTone tone in System.Enum.GetValues(typeof(NoticeTone)))
                {
                    SetNotice(notice, "Проверка оформления", tone);
                    if (notice.Plate.sprite != IslandArt.Sprite(SystemArtwork.NoticeSurface(tone)) ||
                        notice.Icon.sprite != SystemArtwork.NoticeIcon(tone) || notice.Tone != tone ||
                        notice.Plate.raycastTarget || notice.Icon.raycastTarget || notice.Label.raycastTarget)
                        throw new System.InvalidOperationException("Состояние подключения не оформлено: " + tone);
                }
            }
            if (servers.transform.Find("Island illustration").GetComponent<Image>().sprite != AccessSprite("island_card"))
                throw new System.InvalidOperationException("Не подключена иллюстрация сервера");
        }
#endif
    }
}
