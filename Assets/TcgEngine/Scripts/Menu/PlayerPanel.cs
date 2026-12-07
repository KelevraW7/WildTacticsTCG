using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Player panel appears when you click on your avatar in the menu
    /// it shows all stats related to your account, and let you change avatar/cardback
    /// </summary>

    public class PlayerPanel : UIPanel
    {
        [Header("Player")]
        public Text player_name;
        public Text player_level;
        public AvatarUI avatar;
        public CardbackUI cardback;
        public Text elo;
        public Text winrate;        // WINRATE ONLINE  → "—"
        public Text cards_all;
        // Estadísticas por modo (formato "V / D")
        public Text online_vd;      // ONLINE           → "— / —"
        public Text solo_vd;        // SOLO             → "X / X"
        public Text competitive_vd; // COMPETITIVO      → "X / X"
        public Text total_matches;  // PARTIDAS TOTALES → "X"
        // Campos legacy (pueden quedar sin asignar si se usan los nuevos)
        public Text victories;
        public Text defeats;

        [Header("Bottom bar")]
        public GameObject buttons_area;
        public GameObject account_button;
        public GameObject sell_button;

        [Header("Avatars")]
        public UIPanel avatar_panel;
        public AvatarUI[] avatars;
        [Tooltip("Texto donde se muestra la condición de desbloqueo al pulsar un avatar bloqueado.")]
        public TMP_Text avatar_lock_hint;

        [Header("Cardbacks")]
        public UIPanel cardback_panel;
        public CardbackUI[] cardbacks;

        [Header("Edit Panel")]
        public UIPanel edit_panel;
        public InputField user_email;
        public InputField user_password_prev;
        public InputField user_password_new;
        public InputField user_password_confirm;
        public Button edit_change_email;
        public Button edit_change_password;
        public Button resend_button;
        public Button confirm_button;
        public Text edit_error;

        private string username;
        private UserData user_data;

        //Elementos creados por código al restilizar la pantalla
        private Text events_all;
        private RectTransform creatures_fill;
        private RectTransform events_fill;
        private GameObject change_avatar_button;
        private GameObject change_cardback_button;
        private PickerWindow avatar_picker;
        private PickerWindow cardback_picker;
        private Text lock_hint;

        private const float BAR_WIDTH = 500f;

        private static PlayerPanel instance;

        protected override void Awake()
        {
            base.Awake();
            instance = this;

            foreach (AvatarUI icon in avatars)
                icon.onClick += OnClickAvatar;

            foreach (CardbackUI icon in cardbacks)
                icon.onClick += OnClickCardback;

            BuildLayout();
        }

        protected override void Update()
        {
            base.Update();

        }

        protected override void Start()
        {
            base.Start();
            // Ocultarse automáticamente al pulsar cualquier tab del grupo "menu"
            TabButton.onClickAny += OnAnyTabClicked;
        }

        private void OnDestroy()
        {
            TabButton.onClickAny -= OnAnyTabClicked;
        }

        private void OnAnyTabClicked(TabButton btn)
        {
            if (btn.group == "menu" && IsVisible())
                Hide();
        }

        private async void LoadData()
        {
            if (IsYou())
                user_data = Authenticator.Get().UserData;
            else
                user_data = await ApiClient.Get().LoadUserData(username);

            RefreshPanel();
        }

        private void ClearPanel()
        {
            player_name.text = "";
            player_level.text = "";
            solo_vd.text = "";
            competitive_vd.text = "";
            total_matches.text = "";
            cards_all.text = "";
            events_all.text = "";
            SetBar(creatures_fill, 0, 1);
            SetBar(events_fill, 0, 1);
            avatar.Hide();
            cardback.Hide();
        }

        private void RefreshPanel()
        {
            avatar_panel.Hide();
            //cardback_panel.Hide();

            if (user_data != null)
            {
                UserData user = user_data;
                player_name.text = user.username;
                player_level.text = "Nivel " + user.GetLevel();

                AvatarData avatar = AvatarData.Get(user.avatar);
                this.avatar.SetAvatar(avatar);

                CardbackData cb = CardbackData.Get(user.cardback);
                this.cardback.SetCardback(cb);

                // Estadísticas en formato "V / E / D"
                solo_vd.text        = user.victories + "V / " + user.draws + "E / " + user.defeats + "D";
                competitive_vd.text = user.competitive_victories + "V / " + user.competitive_draws + "E / " + user.competitive_defeats + "D";
                total_matches.text  = user.matches.ToString();

                RefreshCollection(user);

                change_avatar_button.SetActive(IsYou());
                change_cardback_button.SetActive(IsYou());
                buttons_area?.SetActive(IsYou());    //Buttons like logout only active if your account
                account_button?.SetActive(Authenticator.Get().IsApi());
                sell_button?.SetActive(Authenticator.Get().IsApi());
            }
        }

        //Igual que la Colección y la apertura de packs: variante normal, criaturas y eventos por separado
        private void RefreshCollection(UserData user)
        {
            VariantData def = VariantData.GetDefault();
            int creatures = 0, creatures_total = 0;
            int events = 0, events_total = 0;
            foreach (CardData card in CardData.GetAll())
            {
                bool owned = user.GetCardQuantity(card.id, def.id, true) > 0;
                if (card.IsCharacter())
                {
                    creatures_total++;
                    if (owned) creatures++;
                }
                else if (card.IsEvent())
                {
                    events_total++;
                    if (owned) events++;
                }
            }

            cards_all.text = creatures + " / " + creatures_total;
            events_all.text = events + " / " + events_total;
            SetBar(creatures_fill, creatures, creatures_total);
            SetBar(events_fill, events, events_total);
        }

        // ── Aspecto (kit WildTactics, montado por código) ─────────────────────

        private void BuildLayout()
        {
            ShopStyle style = ShopStyle.Get();

            HideChild("SettingsButton");    //El engranaje ya está en la barra superior
            HideChild("Frame");
            HideChild("PlayerName");
            HideChild("Stats");

            RectTransform root = ShopStyle.CreateRect("ProfileLayout", transform, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.SetSiblingIndex(1);        //Encima del fondo y debajo de las ventanas emergentes

            BuildIdentity(style, CreatePanel(style, root, "Identity", -340f));
            BuildStats(style, CreatePanel(style, root, "Statistics", 340f));
            BuildButtons(style, root);
            BuildPickers(style);
        }

        private Transform CreatePanel(ShopStyle style, Transform parent, string name, float x)
        {
            return ShopStyle.CreateImage(name, parent, new Vector2(x, -40f), new Vector2(640f, 640f), style.panel_frame).transform;
        }

        private void BuildIdentity(ShopStyle style, Transform panel)
        {
            player_name = ShopStyle.CreateText("Name", panel, new Vector2(0f, 264f), new Vector2(560f, 70f), style.title_font, 44, ShopStyle.Gold, FontStyle.Bold);

            Vector2 avatar_pos = new Vector2(-105f, 30f);
            Image border = ShopStyle.CreateImage("AvatarBorder", panel, avatar_pos, new Vector2(338f, 338f), null);
            border.color = ShopStyle.Bronze;
            Place(avatar.transform, panel, avatar_pos, new Vector2(330f, 330f));
            Place(cardback.transform, panel, new Vector2(180f, 30f), new Vector2(190f, 270f));
            foreach (Transform child in cardback.transform)
                child.gameObject.SetActive(false);    //Etiqueta antigua

            Button change_avatar = style.CreateButton("ChangeAvatar", panel, new Vector2(-105f, -185f), new Vector2(270f, 70f), "CAMBIAR AVATAR", 22);
            change_avatar.onClick.AddListener(OnClickAvatar);
            change_avatar_button = change_avatar.gameObject;

            Button change_cardback = style.CreateButton("ChangeCardback", panel, new Vector2(180f, -185f), new Vector2(230f, 70f), "CAMBIAR DORSO", 19);
            change_cardback.onClick.AddListener(OnClickCardBack);
            change_cardback_button = change_cardback.gameObject;

            player_level = ShopStyle.CreateText("Level", panel, new Vector2(0f, -260f), new Vector2(560f, 50f), style.text_font, 34, ShopStyle.Cream);
        }

        private void BuildStats(ShopStyle style, Transform panel)
        {
            Text title = ShopStyle.CreateText("Title", panel, new Vector2(0f, 264f), new Vector2(560f, 70f), style.title_font, 38, ShopStyle.Gold, FontStyle.Bold);
            title.text = "ESTADÍSTICAS";

            style.CreateSection(panel, "CONTRA LA IA", 170f, BAR_WIDTH);
            total_matches  = CreateRow(style, panel, "Partidas jugadas", 122f);
            solo_vd        = CreateRow(style, panel, "Resultados", 80f);
            competitive_vd = CreateRow(style, panel, "En Competitivo", 38f);

            style.CreateSection(panel, "COLECCIÓN", -35f, BAR_WIDTH);
            cards_all = CreateRow(style, panel, "Criaturas", -82f);
            creatures_fill = CreateBar(panel, -108f);
            events_all = CreateRow(style, panel, "Eventos", -148f);
            events_fill = CreateBar(panel, -174f);

            style.CreateSection(panel, "ONLINE", -235f, BAR_WIDTH);
            Text soon = ShopStyle.CreateText("Soon", panel, new Vector2(0f, -277f), new Vector2(BAR_WIDTH, 40f), style.text_font, 28, ShopStyle.Cream);
            soon.text = "Próximamente";
            soon.color = new Color(soon.color.r, soon.color.g, soon.color.b, 0.55f);
        }

        //Etiqueta a la izquierda y valor a la derecha. Devuelve el texto del valor.
        private Text CreateRow(ShopStyle style, Transform panel, string label, float y)
        {
            Vector2 size = new Vector2(BAR_WIDTH, 40f);
            Text name = ShopStyle.CreateText("Label", panel, new Vector2(0f, y), size, style.text_font, 28, ShopStyle.Cream);
            name.alignment = TextAnchor.MiddleLeft;
            name.text = label;

            Text value = ShopStyle.CreateText("Value", panel, new Vector2(0f, y), size, style.title_font, 26, Color.white, FontStyle.Bold);
            value.alignment = TextAnchor.MiddleRight;
            return value;
        }

        private RectTransform CreateBar(Transform panel, float y)
        {
            Image track = ShopStyle.CreateImage("Bar", panel, new Vector2(0f, y), new Vector2(BAR_WIDTH, 10f), null);
            track.color = new Color(0.17f, 0.13f, 0.09f);

            Image fill = ShopStyle.CreateImage("Fill", track.transform, Vector2.zero, new Vector2(0f, 10f), null);
            fill.color = ShopStyle.Gold;
            RectTransform rect = fill.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private void SetBar(RectTransform fill, int value, int total)
        {
            float ratio = total > 0 ? (float)value / total : 0f;
            fill.sizeDelta = new Vector2(BAR_WIDTH * ratio, fill.sizeDelta.y);
        }

        private void BuildButtons(ShopStyle style, Transform root)
        {
            Button back = style.CreateButton("Back", root, Vector2.zero, new Vector2(240f, 84f), "VOLVER", 32);
            RectTransform back_rect = back.GetComponent<RectTransform>();
            back_rect.anchorMin = back_rect.anchorMax = Vector2.zero;
            back_rect.anchoredPosition = new Vector2(150f, 70f);
            back.onClick.AddListener(() => Hide());

            if (buttons_area == null)
                return;

            //La barra de abajo se queda como fila de botones, sin su fondo azul
            Image bar = buttons_area.GetComponent<Image>();
            if (bar != null)
                bar.enabled = false;

            RectTransform area = buttons_area.GetComponent<RectTransform>();
            area.anchoredPosition = new Vector2(0f, -430f);
            area.sizeDelta = new Vector2(1300f, 84f);

            HorizontalLayoutGroup row = buttons_area.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 30f;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            Transform logout = area.Find("Logout-Icon");
            if (logout != null)
                logout.SetAsLastSibling();

            Vector2 size = new Vector2(280f, 84f);
            style.SkinButton(area.Find("FriendsBtn"), size, "AMIGOS", 22);
            style.SkinButton(account_button != null ? account_button.transform : null, size, "CUENTA", 22);
            style.SkinButton(sell_button != null ? sell_button.transform : null, size, "VENDER REPETIDAS", 20);
            style.SkinButton(logout, size, "CERRAR SESIÓN", 22);
        }

        private void HideChild(string child_name)
        {
            Transform child = transform.Find(child_name);
            if (child != null)
                child.gameObject.SetActive(false);
        }

        private static void Place(Transform obj, Transform parent, Vector2 pos, Vector2 size)
        {
            obj.SetParent(parent, false);
            ShopStyle.Place(obj, pos, size);
        }

        private void RefreshAvatarList()
        {
            UserData udata = Authenticator.Get()?.UserData;

            if (lock_hint != null)
                lock_hint.text = "";

            int index = 0;
            int selected = -1;
            foreach (AvatarData adata in AvatarData.GetAll())
            {
                if (index >= avatars.Length) break;
                if (adata == null) continue;

                AvatarUI line = avatars[index];
                line.gameObject.SetActive(true);
                line.SetAvatar(adata);
                line.SetLocked(!adata.IsUnlocked(udata), disable_button: false);
                if (udata != null && udata.avatar == adata.id)
                    selected = index;
                index++;
            }

            avatar_picker.Layout(avatars, index, selected);
        }

        private void RefreshCardBackList()
        {
            UserData udata = Authenticator.Get()?.UserData;

            int index = 0;
            int selected = -1;
            foreach (CardbackData cbdata in CardbackData.GetAll())
            {
                if (index >= cardbacks.Length) break;
                if (cbdata == null) continue;

                CardbackUI line = cardbacks[index];
                line.gameObject.SetActive(true);
                line.SetCardback(cbdata);
                if (udata != null && udata.cardback == cbdata.id)
                    selected = index;
                index++;
            }

            cardback_picker.Layout(cardbacks, index, selected);
        }

        private void BuildPickers(ShopStyle style)
        {
            avatar_picker = new PickerWindow(avatar_panel.transform, "AVATARES", new Vector2(1000f, 730f),
                new Vector2(0f, -30f), new Vector2(880f, 500f), 1f, 170f);
            cardback_picker = new PickerWindow(cardback_panel.transform, "DORSOS", new Vector2(760f, 700f),
                new Vector2(0f, -45f), new Vector2(640f, 480f), 200f / 284f, 400f);

            //El aviso de avatar bloqueado salía encima de la cuadrícula: ahora va al pie
            if (avatar_lock_hint != null)
                avatar_lock_hint.gameObject.SetActive(false);
            lock_hint = ShopStyle.CreateText("Hint", avatar_panel.transform, new Vector2(0f, -318f), new Vector2(860f, 50f), style.text_font, 28, ShopStyle.Cream);
        }

        private void OnClickAvatar(AvatarData avatar)
        {
            user_data = Authenticator.Get().UserData;
            if (avatar == null || user_data == null || !IsYou()) return;

            // Avatar bloqueado: mostrar pista de desbloqueo
            if (!avatar.IsUnlocked(user_data))
            {
                lock_hint.text = avatar.GetUnlockHint();
                return;
            }

            lock_hint.text = "";

            user_data.avatar = avatar.id;
            RefreshPanel();
            SaveUserAvatar(avatar);
            avatar_panel.Hide();
        }

        private void OnClickCardback(CardbackData cb)
        {
            user_data = Authenticator.Get().UserData;
            if (cb != null && user_data != null && IsYou())
            {
                user_data.cardback = cb.id;
                RefreshPanel();
                SaveUserCardback(cb);
                cardback_panel.Hide();
            }
        }

        private async void SaveUserAvatar(AvatarData avatar)
        {
            if (ApiClient.Get().IsConnected())
            {
                string url = ApiClient.ServerURL + "/users/edit/" + ApiClient.Get().UserID;
                EditUserRequest req = new EditUserRequest();
                req.avatar = avatar.id;
                string json_data = ApiTool.ToJson(req);
                await ApiClient.Get().SendRequest(url, "POST", json_data);
            }
            await Authenticator.Get().SaveUserData();
            MainMenu.Get().RefreshUserData();
            RefreshPanel();
        }

        private async void SaveUserCardback(CardbackData cardback)
        {
            if (ApiClient.Get().IsConnected())
            {
                string url = ApiClient.ServerURL + "/users/edit/" + ApiClient.Get().UserID;
                EditUserRequest req = new EditUserRequest();
                req.cardback = cardback.id;
                string json_data = ApiTool.ToJson(req);
                await ApiClient.Get().SendRequest(url, "POST", json_data);
            }
            await Authenticator.Get().SaveUserData();
            MainMenu.Get().RefreshUserData();
            RefreshPanel();
        }

        public void OnClickAvatar()
        {
            if (!IsYou())
                return;

            RefreshAvatarList();
            avatar_panel.Show();
        }

        public void OnClickCardBack()
        {
            if (!IsYou())
                return;

            RefreshCardBackList();
            cardback_panel.Show();
        }

        public void OnClickFriends()
        {
            FriendPanel.Get().Show();
        }

        public void OnClickDuplicates()
        {
            SellDuplicatePanel.Get().Show();
        }

        public void OnClickEdit()
        {
            user_email.readOnly = true;
            user_password_prev.readOnly = true;
            user_password_new.readOnly = true;
            user_password_confirm.readOnly = true;
            user_password_new.gameObject.SetActive(false);
            user_password_confirm.gameObject.SetActive(false);

            UserData udata = Authenticator.Get().UserData;
            user_email.text = udata.email;
            user_password_prev.text = "password";
            user_password_new.text = "password";
            user_password_confirm.text = "password";
            edit_change_email.gameObject.SetActive(true);
            edit_change_password.gameObject.SetActive(true);
            resend_button.gameObject.SetActive(udata.validation_level == 0);
            confirm_button.gameObject.SetActive(false);
            edit_error.text = "";
            edit_panel.Show();
        }

        public void OnClickChangePass()
        {
            OnClickEdit();
            user_password_prev.readOnly = false;
            user_password_new.readOnly = false;
            user_password_confirm.readOnly = false;
            user_password_prev.text = "";
            user_password_new.text = "";
            user_password_confirm.text = "";
            user_password_new.gameObject.SetActive(true);
            user_password_confirm.gameObject.SetActive(true);
            edit_change_email.gameObject.SetActive(false);
            edit_change_password.gameObject.SetActive(false);
            resend_button.gameObject.SetActive(false);
            confirm_button.gameObject.SetActive(true);
            user_password_prev.Select();
        }

        public void OnClickChangeEmail()
        {
            OnClickEdit();
            user_email.readOnly = false;
            edit_change_email.gameObject.SetActive(false);
            edit_change_password.gameObject.SetActive(false);
            resend_button.gameObject.SetActive(false);
            confirm_button.gameObject.SetActive(true);
            user_email.Select();
        }

        public async void OnClickResendConfirm()
        {
            edit_error.text = "";
            string url = ApiClient.ServerURL + "/users/email/resend";
            WebResponse res = await ApiClient.Get().SendPostRequest(url, "");
            if (res.success)
            {
                edit_panel.Hide();
            }
            else
            {
                edit_error.text = res.error;
            }
        }

        public async void OnClickEditConfirm()
        {
            edit_error.text = "";

            if (!user_email.readOnly && user_email.text.Length > 0)
            {
                EditEmailRequest req = new EditEmailRequest();
                req.email = user_email.text;
                string url = ApiClient.ServerURL + "/users/email/edit/";
                string json = ApiTool.ToJson(req);
                WebResponse res = await ApiClient.Get().SendPostRequest(url, json);
                if (res.success)
                {
                    edit_panel.Hide();
                    MainMenu.Get().RefreshUserData();
                }
                else
                {
                    edit_error.text = res.error;
                }
            }
            else if (!user_password_new.readOnly && user_password_new.text.Length > 0)
            {
                if (user_password_new.text == user_password_confirm.text)
                {
                    EditPasswordRequest req = new EditPasswordRequest();
                    req.password_previous = user_password_prev.text;
                    req.password_new = user_password_new.text;
                    string url = ApiClient.ServerURL + "/users/password/edit/";
                    string json = ApiTool.ToJson(req);
                    WebResponse res = await ApiClient.Get().SendPostRequest(url, json);
                    if (res.success)
                    {
                        edit_panel.Hide();
                    }
                    else
                    {
                        edit_error.text = res.error;
                    }
                }
            }
        }

        public bool IsYou()
        {
            return username == ApiClient.Get().Username;
        }

        public void ShowPlayer()
        {
            string user = ApiClient.Get().Username;
            ShowPlayer(user);
        }

        public void ShowPlayer(string user)
        {
            if (username != user)
                ClearPanel();
            username = user;
            LoadData();
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            ShowPlayer();
        }

        public override void Hide(bool instant = false)
        {
            base.Hide(instant);
            edit_panel.Hide();
        }

        public static PlayerPanel Get()
        {
            return instance;
        }
    }
}
