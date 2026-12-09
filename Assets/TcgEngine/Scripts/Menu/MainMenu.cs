using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Main script for the main menu scene
    /// </summary>

    public class MainMenu : MonoBehaviour
    {
        public AudioClip music;
        public AudioClip ambience;

        [Header("Player UI")]
        public Text username_txt;
        public Text credits_txt;
        public AvatarUI avatar;
        public GameObject loader;

        [Header("UI")]
        public Text version_text;
        public DeckSelector deck_selector;
        public DeckDisplay deck_preview;

        [Header("Abandono pendiente (cierre forzado)")]
        [Tooltip("Panel que aparece al detectar que el jugador cerró el juego en mitad de una partida Competitiva.")]
        public UIPanel pending_abandon_panel;
        [Tooltip("Texto informativo dentro del panel de abandono pendiente.")]
        public TMP_Text pending_abandon_text;

        private Text pending_abandon_label;
        private bool starting = false;
        private Image collection_dot;
        private static bool open_shop_on_load = false;

        private static MainMenu instance;

        void Awake()
        {
            instance = this;

            //Set default settings
            Application.targetFrameRate = 120;
            GameClient.game_settings = GameSettings.Default;
        }

        //Aviso de abandono con el aspecto del kit WildTactics (antes salía el cuadro azul por defecto)
        private void ApplyAbandonStyle()
        {
            ShopStyle style = ShopStyle.Get();
            if (pending_abandon_panel == null || style == null)
                return;

            Transform panel = pending_abandon_panel.transform;
            Image dim = panel.GetComponent<Image>();
            if (dim != null)
            {
                dim.sprite = null;
                dim.color = ShopStyle.Dim;
            }

            Transform box = panel.Find("Box");
            ShopStyle.Place(box, Vector2.zero, new Vector2(640f, 320f));
            style.SkinFrame(box);

            //La caja de la escena tiene un grupo de layout que recoloca a sus hijos: fuera, se coloca todo a mano
            LayoutGroup layout = box.GetComponent<LayoutGroup>();
            if (layout != null)
                layout.enabled = false;

            Text title = ShopStyle.CreateText("Title", box, new Vector2(0f, 132f), new Vector2(560f, 60f), style.title_font, 34, ShopStyle.Gold, FontStyle.Bold);
            title.text = "PARTIDA ABANDONADA";

            //El texto antiguo (TMP) se sustituye por uno con la tipografía del kit
            if (pending_abandon_text != null)
                pending_abandon_text.gameObject.SetActive(false);
            pending_abandon_label = ShopStyle.CreateText("Message", box, new Vector2(0f, 25f), new Vector2(540f, 100f), style.text_font, 30, ShopStyle.Cream);

            Transform ok = box.Find("BtnOk");
            style.SkinButton(ok, new Vector2(260f, 76f), "ENTENDIDO", 26);
            ShopStyle.Place(ok, new Vector2(0f, -94f), new Vector2(260f, 76f));
        }

        private void Start()
        {
            ApplyAbandonStyle();
            BlackPanel.Get().Show(true);
            AudioTool.Get().PlayMusic("music", music);
            AudioTool.Get().PlaySFX("ambience", ambience, 0.5f, true, true);

            username_txt.text = "";
            credits_txt.text = "";
            version_text.text = "Version " + Application.version;
            deck_selector.onChange += OnChangeDeck;

            if (Authenticator.Get().IsConnected())
                AfterLogin();
            else
                RefreshLogin();
        }

        void Update()
        {
            UserData udata = Authenticator.Get().UserData;
            if (udata != null)
            {
                credits_txt.text = GameUI.FormatNumber(udata.coins) + " WC";
            }

            bool matchmaking = GameClientMatchmaker.Get()?.IsMatchmaking() ?? false;
            if (loader.activeSelf != matchmaking)
                loader.SetActive(matchmaking);
            if (MatchmakingPanel.Get().IsVisible() != matchmaking)
                MatchmakingPanel.Get().SetVisible(matchmaking);
        }

        private async void RefreshLogin()
        {
            bool success = await Authenticator.Get().RefreshLogin();
            if (success)
                AfterLogin();
            else
                SceneNav.GoTo("LoginMenu");
        }

        private void AfterLogin()
        {
            BlackPanel.Get().Hide();

            //Events
            GameClientMatchmaker matchmaker = GameClientMatchmaker.Get();
            matchmaker.onMatchmaking += OnMatchmakingDone;
            matchmaker.onMatchList += OnReceiveObserver;

            //Deck
            GameClient.player_settings.deck.tid = PlayerPrefs.GetString("tcg_deck_" + Authenticator.Get().Username, "");

            //UserData
            RefreshUserData();

            //Friend list
            //FriendPanel.Get().Show();
        }

        /// <summary>La próxima vez que se cargue el menú, abrirlo en la pestaña TIENDA</summary>
        public static void OpenShopOnLoad()
        {
            open_shop_on_load = true;
        }

        private void OpenShopTab()
        {
            open_shop_on_load = false;
            foreach (TabButton btn in TabButton.GetAll("menu"))
            {
                if (btn.ui_panel is PackPanel)
                {
                    btn.Activate();
                    return;
                }
            }
        }

        public async void RefreshUserData()
        {
            UserData user = await Authenticator.Get().LoadUserData();
            if (user != null)
            {
                username_txt.text = user.username;
                credits_txt.text = GameUI.FormatNumber(user.coins) + " WC";

                AvatarData avatar = AvatarData.Get(user.avatar);
                this.avatar.SetAvatar(avatar);

                if (open_shop_on_load)
                    OpenShopTab();

                // Colección inicial (solo la primera vez)
                await StarterManager.TryGiveStarter(user);

                //Decks
                RefreshDeckList();

                // Detectar si el jugador cerró el juego a mitad de una partida Competitiva
                CheckPendingAbandon();

                RefreshCollectionDot();
            }
        }

        /// <summary>Punto rojo en la pestaña COLECCIÓN si hay algo que reclamar</summary>
        public void RefreshCollectionDot()
        {
            if (collection_dot == null)
                collection_dot = CreateCollectionDot();
            if (collection_dot != null)
                collection_dot.gameObject.SetActive(PokedexPanel.CountClaimableCards(Authenticator.Get()?.UserData) > 0);
        }

        private Image CreateCollectionDot()
        {
            foreach (TabButton btn in TabButton.GetAll("menu"))
            {
                Text label = btn.ui_panel is PokedexPanel ? btn.GetComponentInChildren<Text>() : null;
                if (label != null)
                {
                    //Pegado a la esquina de las letras, no a la del botón (que es mucho más ancho)
                    float margin = (label.rectTransform.rect.width - label.preferredWidth) * 0.5f;
                    return ShopStyle.CreateDot(label.transform, new Vector2(15f - margin, -14f), 22f);
                }
            }
            return null;
        }

        /// <summary>
        /// Si el jugador cerró el juego sin terminar una partida Competitiva,
        /// aplica la penalización de -50 WC y muestra un aviso.
        /// </summary>
        private void CheckPendingAbandon()
        {
            if (PlayerPrefs.GetInt("wt_competitive_pending", 0) != 1)
                return;

            // Limpiar el flag antes de nada para no penalizar dos veces
            PlayerPrefs.DeleteKey("wt_competitive_pending");
            PlayerPrefs.Save(); // forzar escritura en disco para que no persista si la app vuelve a cerrarse

            // Aplicar -50 WC
            UserData udata = Authenticator.Get().UserData;
            int penalty = 50;
            if (udata != null)
            {
                int old_coins = udata.coins;
                udata.coins = Mathf.Max(0, udata.coins - penalty);
                _ = Authenticator.Get().SaveUserData();
                Debug.Log($"[MainMenu] Cierre forzado detectado. Coins: {old_coins} → {udata.coins}");
            }

            // Mostrar aviso
            if (pending_abandon_panel != null)
            {
                string message = "Cerraste una partida Competitiva.\nSe han descontado −50 WC.";
                if (pending_abandon_label != null)
                    pending_abandon_label.text = message;
                else if (pending_abandon_text != null)
                    pending_abandon_text.text = message;
                //Va el último de la jerarquía: la barra superior y otros paneles cuelgan del mismo canvas
                //y, si quedaran por encima, se podría pulsar lo de detrás mientras el aviso está abierto
                pending_abandon_panel.transform.SetAsLastSibling();
                pending_abandon_panel.Show();
            }
        }

        public void OnClickPendingAbandonOk()
        {
            pending_abandon_panel?.Hide();
        }

        public void RefreshDeckList()
        {
            deck_selector.SetupUserDeckList();
            deck_selector.SelectDeck(GameClient.player_settings.deck.tid);
            RefreshDeck(deck_selector.GetDeckID());
        }

        private void RefreshDeck(string tid)
        {
            if (deck_preview != null)
            {
                deck_preview.SetDeck(tid);
            }
        }

        private void OnChangeDeck(string tid)
        {
            GameClient.player_settings.deck = deck_selector.GetDeck();
            PlayerPrefs.SetString("tcg_deck_" + Authenticator.Get().Username, tid);
            RefreshDeck(tid);
        }

        private void OnMatchmakingDone(MatchmakingResult result)
        {
            if (result == null)
                return;

            if (result.success)
            {
                Debug.Log("Matchmaking found: " + result.success + " " + result.server_url + "/" + result.game_uid);
                StartGame(GameType.Multiplayer, result.game_uid, result.server_url);
            }
            else
            {
                MatchmakingPanel.Get().SetCount(result.players);
            }
        }

        private void OnReceiveObserver(MatchList list)
        {
            MatchListItem target = null;
            foreach (MatchListItem item in list.items)
            {
                if (item.username == GameClient.observe_user)
                    target = item;
            }

            if (target != null)
            {
                StartGame(GameType.Observer, target.game_uid, target.game_url);
            }
        }

        public void StartGame(GameType type, GameMode mode)
        {
            string uid = GameTool.GenerateRandomID();
            GameClient.game_settings.game_type = type;
            GameClient.game_settings.game_mode = mode;
            StartGame(uid); 
        }

        public void StartGame(GameType type, string game_uid, string server_url = "")
        {
            GameClient.game_settings.game_type = type;
            StartGame(game_uid, server_url);
        }

        public void StartGame(string game_uid, string server_url = "")
        {
            if (!starting)
            {
                starting = true;
                GameClient.game_settings.server_url = server_url; //Empty server_url will use the default one in NetworkData
                GameClient.game_settings.game_uid = game_uid;
                GameClientMatchmaker.Get().Disconnect();
                FadeToScene(GameClient.game_settings.GetScene());
            }
        }

        public void StartObserve(string user)
        {
            GameClient.observe_user = user;
            GameClientMatchmaker.Get().StopMatchmaking();
            GameClientMatchmaker.Get().RefreshMatchList(user);
        }

        public void StartChallenge(string user)
        {
            string self = Authenticator.Get().Username;
            if (self == user)
                return; //Cant challenge self

            string key;
            if (self.CompareTo(user) > 0)
                key = self + "-" + user;
            else
                key = user + "-" + self;

            StartMathmaking(GameMode.Casual, key);
        }

        public void StartMathmaking(GameMode mode, string group)
        {
            UserDeckData deck = deck_selector.GetDeck();
            if (deck != null)
            {
                GameClient.game_settings.game_type = GameType.Multiplayer;
                GameClient.game_settings.game_mode = mode;
                GameClient.player_settings.deck = deck;
                GameClient.game_settings.scene = GameplayData.Get().GetRandomArena();
                GameClientMatchmaker.Get().StartMatchmaking(group, GameClient.game_settings.nb_players);
            }
        }

        public void OnClickSolo()
        {
            if (!Authenticator.Get().IsConnected())
            {
                FadeToScene("LoginMenu");
                return;
            }

            DesafioPanelUI.Get()?.Hide();
            OnlinePanelUI.Get()?.Hide();
            WipPanel.Get()?.Hide();
            DifficultyPanel.Get()?.Show();
        }

        public void OnClickPvP()
        {
            if (!Authenticator.Get().IsConnected())
            {
                FadeToScene("LoginMenu");
                return;
            }

            UserDeckData deck = deck_selector.GetDeck();
            if (deck == null || !deck.IsValid())
                return;

            StartMathmaking(GameMode.Ranked, "");
        }

        public void OnClickDesafio()
        {
            DifficultyPanel.Get()?.Hide();
            OnlinePanelUI.Get()?.Hide();
            DesafioPanelUI.Get()?.Show();
        }

        public void OnClickOnline()
        {
            DifficultyPanel.Get()?.Hide();
            DesafioPanelUI.Get()?.Hide();
            OnlinePanelUI.Get()?.Show();
        }

        public void OnClickAdventure()
        {
            AdventurePanel.Get().Show();
        }

        public void OnClickCollection()
        {
            PokedexPanel.Get()?.Show();
        }

        public void OnClickPlayCode()
        {
            JoinCodePanel.Get().Show();
        }
        
        public void OnClickCancelMatch()
        {
            GameClientMatchmaker.Get().StopMatchmaking();
        }

        public void OnClickSettings()
        {
            SettingsPanel.Get().Show();
        }

        public void FadeToScene(string scene)
        {
            StartCoroutine(FadeToRun(scene));
        }

        private IEnumerator FadeToRun(string scene)
        {
            BlackPanel.Get().Show();
            AudioTool.Get().FadeOutMusic("music");
            yield return new WaitForSeconds(1f);
            SceneNav.GoTo(scene);
        }

        public void OnClickLogout()
        {
            TcgNetwork.Get().Disconnect();
            Authenticator.Get().Logout();
            FadeToScene("LoginMenu");
        }

        public void OnClickQuit()
        {
            Application.Quit();
        }

        public static MainMenu Get()
        {
            return instance;
        }
    }
}
