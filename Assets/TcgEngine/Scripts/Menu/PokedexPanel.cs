using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Pokédex — muestra todas las cartas del juego agrupadas por tipo de animal.
    /// Cartas desbloqueadas: arte completo en color.
    /// Cartas bloqueadas:    reverso negro (criaturas) o blanco (eventos).
    ///
    /// Jerarquía esperada en Unity:
    ///   PokedexPanel  (este script + UIPanel + CanvasGroup)
    ///   ├── TopBar
    ///   │   ├── Btn_Criaturas   → OnClick → PokedexPanel.OnClickCreatures()
    ///   │   ├── Btn_Eventos     → OnClick → PokedexPanel.OnClickEvents()
    ///   │   └── Counter_Text    (Text — "45 / 60")
    ///   ├── TeamFilters
    ///   │   └── IconButton × N  (group="pokedex_team", value=team.id)
    ///   ├── ScrollRect
    ///   │   └── Viewport → Content  (CardGrid + VerticalLayoutGroup)
    ///   └── Btn_Back            → OnClick → PokedexPanel.OnClickBack()
    /// </summary>
    public class PokedexPanel : UIPanel
    {
        [Header("Grid")]
        public ScrollRect    scroll_rect;
        public RectTransform scroll_content;
        public CardGrid      grid_content;
        public GameObject    card_prefab;           // CardCollection.prefab

        [Header("Sprites de carta bloqueada")]
        public Sprite locked_creature_sprite;       // reverse_black_card
        public Sprite locked_event_sprite;          // reverse_white_card

        [Header("Filtros de tipo animal")]
        public GameObject    factions_group;        // GameObject padre de los IconButtons de facción
        public IconButton[] team_filters;           // .value = TeamData.id

        [Header("Filtro de recompensas")]
        public GameObject mastery_filter_btn;       // Botón "Reclamar recompensas" — asignar en Inspector

        [Header("Botones de pestaña")]
        public Button btn_criaturas;
        public Button btn_eventos;

        [Header("Contador")]
        public TextMeshProUGUI counter_text;        // "45 / 60"

        [Header("Preview derecha")]
        public CardUI preview_card;                 // CardUI grande en SidebarRight

        [Header("Canje de duplicados")]
        public GameObject      redeem_panel;        // Panel que envuelve texto + botón (bajo el preview)
        public TextMeshProUGUI redeem_text;         // "X / 10"
        public Button          btn_redeem;          // Botón "Canjear"
        public TextMeshProUGUI redeem_hint_text;    // "10 copias → +100 WildCoins"

        [Header("Maestrías")]
        public GameObject      maestrias_panel;     // Panel que envuelve badge + botón (bajo Redeem)
        public MasteryIconUI   maestrias_badge;     // Instancia del prefab MasteryIcon (modo compacto)
        public Button          btn_maestrias;       // Botón "Maestrías"

        // ── Constantes de canje ───────────────────────────────────────────
        private const int REDEEM_THRESHOLD    = 10;  // copias necesarias para canjear
        private const int REDEEM_COINS_NORMAL = 100; // WC por criatura normal
        private const int REDEEM_COINS_GOLDEN = 200; // WC por criatura dorada

        // ── Estado ────────────────────────────────────────────────────────
        private bool     show_events      = false;
        private TeamData filter_team      = null;
        private bool     filter_claimable = false;  // solo cartas con algo por reclamar

        // Avisos montados por código
        private Image claim_badge;
        private Text  claim_badge_text;
        private Text  claim_empty_text;
        private Image redeem_dot;
        private Image maestrias_dot;
        private Color redeem_text_color;
        private Button     btn_skins;
        private SkinWindow skin_window;
        private Vector2    maestrias_pos;
        private Vector2    maestrias_size;

        private CardData    selected_card    = null;
        private VariantData selected_variant = null;

        private readonly List<CollectionCard> all_cards = new List<CollectionCard>();
        private bool  spawned           = false;
        private bool  update_grid       = false;
        private float update_grid_timer = 0f;

        private static PokedexPanel _instance;
        public  static PokedexPanel Get() => _instance;

        // ── Lifecycle ─────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            _instance = this;

            // Limpiar hijos del grid que pudieran existir en la escena
            for (int i = 0; i < grid_content.transform.childCount; i++)
                Destroy(grid_content.transform.GetChild(i).gameObject);

            foreach (IconButton btn in team_filters)
                btn.onClick += OnClickTeam;

            BuildSkinButton(); //Antes que BuildClaimUI para no copiar el punto rojo de Maestrías
            BuildClaimUI();
        }

        // Copia del botón Maestrías para que se vean iguales; comparten fila bajo la carta
        private void BuildSkinButton()
        {
            if (btn_maestrias == null) return;

            RectTransform rect = (RectTransform)btn_maestrias.transform;
            maestrias_pos = rect.anchoredPosition;
            maestrias_size = rect.sizeDelta;

            btn_skins = Instantiate(btn_maestrias, rect.parent);
            btn_skins.name = "Btn_Skins";
            btn_skins.onClick = new Button.ButtonClickedEvent(); //Sin el clic de Maestrías puesto en la escena
            btn_skins.onClick.AddListener(OnClickSkins);

            TextMeshProUGUI label = btn_skins.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.text = "Skins";
        }

        // Con skins van los dos en fila; sin ellas Maestrías vuelve a su sitio
        private void LayoutSkinButton(bool show)
        {
            if (btn_skins == null) return;

            btn_skins.gameObject.SetActive(show);

            RectTransform maestrias = (RectTransform)btn_maestrias.transform;
            RectTransform skins = (RectTransform)btn_skins.transform;
            Vector2 size = show ? new Vector2(192f, maestrias_size.y) : maestrias_size;
            Vector2 offset = show ? new Vector2(101f, 0f) : Vector2.zero;

            maestrias.sizeDelta = skins.sizeDelta = size;
            maestrias.anchoredPosition = maestrias_pos + offset;
            skins.anchoredPosition = maestrias_pos - offset;
        }

        private void OnClickSkins()
        {
            if (selected_card == null) return;

            if (skin_window == null)
                skin_window = SkinWindow.Create(GetComponentInParent<Canvas>().rootCanvas.transform);
            skin_window.Show(selected_card, OnSkinChanged);
        }

        private void OnSkinChanged()
        {
            preview_card.ApplySkin(selected_card.GetEquippedSkinIndex(Authenticator.Get()?.UserData));
            RefreshCards(true);
        }

        // El botón de reclamar va fijo abajo a la izquierda, fuera de la columna de filtros
        private void BuildClaimUI()
        {
            ShopStyle style = ShopStyle.Get();

            if (mastery_filter_btn != null)
            {
                RectTransform rect = mastery_filter_btn.GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(163f, 70f);
                rect.sizeDelta = new Vector2(286f, 80f);

                claim_badge = ShopStyle.CreateDot(rect, new Vector2(-40f, -8f), 36f);
                claim_badge_text = ShopStyle.CreateText("Count", claim_badge.transform, Vector2.zero, new Vector2(36f, 36f), style.title_font, 17, Color.white, FontStyle.Bold);
            }

            if (scroll_rect != null)
            {
                claim_empty_text = ShopStyle.CreateText("NothingToClaim", scroll_rect.transform, Vector2.zero, new Vector2(800f, 60f), style.text_font, 34, ShopStyle.Cream);
                claim_empty_text.text = "No tienes recompensas por reclamar";
                claim_empty_text.gameObject.SetActive(false);
            }

            if (btn_redeem != null)
                redeem_dot = ShopStyle.CreateDot(btn_redeem.transform, new Vector2(-12f, -8f), 26f);
            if (btn_maestrias != null)
                maestrias_dot = ShopStyle.CreateDot(btn_maestrias.transform, new Vector2(-12f, -8f), 26f);
            if (redeem_text != null)
                redeem_text_color = redeem_text.color;
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            show_events      = false;
            filter_claimable = false;
            if (!spawned) SpawnCards();
            RefreshCards();
            if (btn_criaturas != null) btn_criaturas.Select();
            if (preview_card != null)
                preview_card.gameObject.SetActive(false);
            selected_card    = null;
            selected_variant = null;
            if (redeem_panel    != null) redeem_panel.SetActive(false);
            if (maestrias_panel != null) maestrias_panel.SetActive(false);
        }

        private void LateUpdate()
        {
            update_grid_timer += Time.deltaTime;
            if (update_grid && update_grid_timer > 0.2f)
            {
                grid_content.GetColumnAndRow(out int rows, out int cols);
                if (cols > 0)
                {
                    float rh = grid_content.GetGrid().cellSize.y + grid_content.GetGrid().spacing.y;
                    scroll_content.sizeDelta = new Vector2(scroll_content.sizeDelta.x, rows * rh + 100f);
                    update_grid = false;
                }
            }
        }

        // ── Spawn ─────────────────────────────────────────────────────────

        private void SpawnCards()
        {
            spawned = true;
            foreach (CollectionCard c in all_cards) Destroy(c.gameObject);
            all_cards.Clear();

            var creatures = new List<CardData>();
            var events    = new List<CardData>();

            foreach (CardData card in CardData.GetAll())
            {
                if (card.IsCharacter()) creatures.Add(card);
                else if (card.IsEvent()) events.Add(card);
            }

            // Criaturas: primero por tipo de animal (team.title), luego alfabético
            creatures.Sort((a, b) =>
            {
                string ta = a.team != null ? a.team.title : "";
                string tb = b.team != null ? b.team.title : "";
                int cmp = string.Compare(ta, tb, System.StringComparison.OrdinalIgnoreCase);
                return cmp != 0 ? cmp
                    : string.Compare(a.title, b.title, System.StringComparison.OrdinalIgnoreCase);
            });

            // Eventos: alfabético
            events.Sort((a, b) =>
                string.Compare(a.title, b.title, System.StringComparison.OrdinalIgnoreCase));

            VariantData def = VariantData.GetDefault();
            foreach (CardData c in creatures) SpawnOne(c, def);
            foreach (CardData c in events)    SpawnOne(c, def);
        }

        private void SpawnOne(CardData card, VariantData variant)
        {
            GameObject     go = Instantiate(card_prefab, grid_content.transform);
            CollectionCard cc = go.GetComponent<CollectionCard>();
            cc.SetCard(card, variant, 0);
            cc.card_ui.SetStatsVisible(false);  // vista compacta: sin ataque ni HP en el grid
            cc.onClick += OnClickCard;
            all_cards.Add(cc);
            go.SetActive(false);
        }

        // ── Refresh ───────────────────────────────────────────────────────

        public void RefreshCards()
        {
            RefreshCards(false);
        }

        private void RefreshCards(bool keep_scroll)
        {
            if (!spawned) return;

            UserData    udata = Authenticator.Get()?.UserData;
            VariantData def   = VariantData.GetDefault();

            int total = 0, unlocked_count = 0;

            if (factions_group != null)
                factions_group.SetActive(!show_events && !filter_claimable);

            foreach (CollectionCard cc in all_cards)
            {
                CardData card        = cc.GetCard();
                bool     is_creature = card.IsCharacter();
                bool     is_event    = card.IsEvent();

                bool tab_match  = show_events ? is_event : is_creature;
                bool team_match = !is_creature || filter_team == null || card.team == filter_team;

                // El filtro de recompensas junta criaturas y eventos
                bool visible = filter_claimable ? HasSomethingToClaim(card, udata) : tab_match && team_match;

                cc.gameObject.SetActive(visible);
                if (!visible) continue;

                total++;
                int  qty   = udata != null ? udata.GetCardQuantity(card.id, def.id, true) : 0;
                bool owned = qty > 0;

                if (owned)
                {
                    unlocked_count++;
                    cc.SetQuantity(qty);        // muestra 1, 2, 3… según copias
                    cc.SetLocked(false, null);
                    cc.card_ui?.RefreshMastery();
                    if (is_creature)
                        cc.card_ui?.ApplySkin(card.GetEquippedSkinIndex(udata));
                }
                else
                {
                    Sprite sp = is_event ? locked_event_sprite : locked_creature_sprite;
                    cc.SetLocked(true, sp);
                }
            }

            if (counter_text != null)
            {
                counter_text.gameObject.SetActive(!filter_claimable);
                if (!filter_claimable)
                    counter_text.text = $"{unlocked_count} / {total}";
            }

            if (claim_empty_text != null)
                claim_empty_text.gameObject.SetActive(filter_claimable && total == 0);

            RefreshClaimButton(udata);

            update_grid       = true;
            update_grid_timer = 0f;

            if (scroll_rect != null && !keep_scroll)
                scroll_rect.verticalNormalizedPosition = 1f;
        }

        private void RefreshClaimButton(UserData udata)
        {
            if (claim_badge == null) return;

            int count = CountClaimableCards(udata);
            claim_badge.gameObject.SetActive(count > 0);
            claim_badge_text.text = count.ToString();
            MainMenu.Get()?.RefreshCollectionDot();

            // Mientras filtra, el botón se queda encendido
            ShopStyle style = ShopStyle.Get();
            Image image = mastery_filter_btn.GetComponent<Image>();
            image.sprite = filter_claimable ? style.button_hover : style.button;
        }

        /// <summary>Tras reclamar algo: actualiza el filtro, el número y los puntos rojos.</summary>
        public void OnRewardsChanged()
        {
            RefreshCards(true);
            RefreshRedeemUI();
            RefreshMaestrias();
        }

        // ── Callbacks ─────────────────────────────────────────────────────

        private void OnClickCard(CardUI card_ui)
        {
            CardData    card    = card_ui.GetCard();
            VariantData variant = card_ui.GetVariant();
            UserData    udata   = Authenticator.Get()?.UserData;

            bool owned = udata != null && udata.GetCardQuantity(card.id, variant.id, true) > 0;
            if (!owned) return; // bloqueada: no hacer nada

            selected_card    = card;
            selected_variant = variant;

            // Mostrar en el preview lateral derecho
            if (preview_card != null)
            {
                preview_card.gameObject.SetActive(true);
                preview_card.SetCard(card, variant);
                if (preview_card.card_text != null && card.IsEvent())
                    preview_card.card_text.text = card.desc;
                preview_card.ApplySkin(card.GetEquippedSkinIndex(udata));
            }

            // Las doradas aún no tienen skins
            LayoutSkinButton(card.IsCharacter() && !(card.team != null && card.team.id.ToLower() == "gold"));

            RefreshRedeemUI();
            RefreshMaestrias();
        }

        // ── Canje de duplicados ───────────────────────────────────────────

        private void RefreshRedeemUI()
        {
            if (redeem_panel == null) return;

            if (selected_card == null)
            {
                redeem_panel.SetActive(false);
                return;
            }

            UserData    udata = Authenticator.Get()?.UserData;
            VariantData def   = VariantData.GetDefault();

            if (udata == null) { redeem_panel.SetActive(false); return; }

            int qty = udata.GetCardQuantity(selected_card.id, def.id, true);

            redeem_panel.SetActive(true);

            if (redeem_text != null)
            {
                redeem_text.text = $"{qty} / {REDEEM_THRESHOLD}";
                redeem_text.color = qty >= REDEEM_THRESHOLD ? ShopStyle.Gold : redeem_text_color;
            }

            if (redeem_dot != null)
                redeem_dot.gameObject.SetActive(qty >= REDEEM_THRESHOLD);

            if (redeem_hint_text != null)
            {
                bool is_golden = selected_card.team != null &&
                                 selected_card.team.id.ToLower() == "gold";
                int reward = is_golden ? REDEEM_COINS_GOLDEN : REDEEM_COINS_NORMAL;
                redeem_hint_text.text = $"Con {REDEEM_THRESHOLD} copias = {reward} WC\n(Siempre conservarás 1 copia)";
            }

            if (btn_redeem != null)
            {
                bool can_redeem = qty >= REDEEM_THRESHOLD;
                btn_redeem.interactable = can_redeem;

                Image btn_img = btn_redeem.GetComponent<Image>();
                if (btn_img != null)
                    btn_img.color = can_redeem ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);

                TextMeshProUGUI btn_label = btn_redeem.GetComponentInChildren<TextMeshProUGUI>();
                if (btn_label != null)
                    btn_label.color = can_redeem ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            }
        }

        /// <summary>
        /// Canjea 9 copias de la carta seleccionada por WC.
        /// La décima copia se conserva (siempre queda al menos 1).
        /// Conectar al onClick del botón "Canjear" en Unity.
        /// </summary>
        public void OnClickRedeem()
        {
            if (selected_card == null) return;

            UserData    udata = Authenticator.Get()?.UserData;
            VariantData def   = VariantData.GetDefault();
            if (udata == null) return;

            int qty = udata.GetCardQuantity(selected_card.id, def.id, true);
            if (qty < REDEEM_THRESHOLD) return;

            bool is_golden = selected_card.team != null &&
                             selected_card.team.id.ToLower() == "gold";
            int reward = is_golden ? REDEEM_COINS_GOLDEN : REDEEM_COINS_NORMAL;

            // Quitar 9 copias → queda 1
            udata.RemoveCard(selected_card.id, def.id, REDEEM_THRESHOLD - 1);
            udata.coins += reward;

            _ = Authenticator.Get().SaveUserData();

            Debug.Log($"[Pokedex] Canje: {selected_card.title} → -{REDEEM_THRESHOLD - 1} copias, +{reward} WC");

            OnRewardsChanged();
        }

        private void OnClickTeam(IconButton btn)
        {
            // IconButton ya gestiona el toggle; si IsActive()=true el filtro se aplica, si false se quita
            filter_team = btn.IsActive() ? TeamData.Get(btn.value) : null;
            RefreshCards();
        }

        // ── Botones públicos (wired en Unity) ─────────────────────────────

        public void OnClickCreatures()
        {
            show_events      = false;
            filter_claimable = false;
            RefreshCards();
        }

        public void OnClickEvents()
        {
            show_events      = true;
            filter_team      = null;
            filter_claimable = false;
            if (team_filters.Length > 0)
                IconButton.DeactivateAll(team_filters[0].group);
            RefreshCards();
        }

        // ── Maestrías ─────────────────────────────────────────────────────

        private void RefreshMaestrias()
        {
            if (maestrias_panel == null) return;

            if (selected_card == null || !selected_card.IsCharacter())
            {
                maestrias_panel.SetActive(false);
                return;
            }

            maestrias_panel.SetActive(true);

            if (maestrias_badge != null)
            {
                UserData udata = Authenticator.Get()?.UserData;
                int level = udata?.GetMasteryLevel(selected_card.id) ?? 0;
                maestrias_badge.SetMastery(level);
            }

            if (maestrias_dot != null)
                maestrias_dot.gameObject.SetActive(HasUnclaimedMasteryReward(selected_card, Authenticator.Get()?.UserData));
        }

        public void OnClickMaestrias()
        {
            if (selected_card == null) return;
            MasteryPanel.Get()?.ShowForCard(selected_card);
        }

        // Botón "Reclamar recompensas" (el nombre se mantiene porque está conectado en la escena)
        public void OnClickFilterMastery()
        {
            filter_claimable = !filter_claimable;
            RefreshCards();
        }

        public void OnClickBack()
        {
            filter_claimable = false;
            Hide();
            MainMenu.Get()?.RefreshCollectionDot();
        }

        // ── Qué hay por reclamar ──────────────────────────────────────────

        /// <summary>Carta tuya con copias para canjear o con recompensas de maestría.</summary>
        public static bool HasSomethingToClaim(CardData card, UserData udata)
        {
            if (udata == null || !(card.IsCharacter() || card.IsEvent())) return false;
            int qty = udata.GetCardQuantity(card.id, VariantData.GetDefault().id, true);
            if (qty <= 0) return false;
            return qty >= REDEEM_THRESHOLD || HasUnclaimedMasteryReward(card, udata);
        }

        public static int CountClaimableCards(UserData udata)
        {
            int count = 0;
            foreach (CardData card in CardData.GetAll())
            {
                if (HasSomethingToClaim(card, udata))
                    count++;
            }
            return count;
        }

        public static bool HasUnclaimedMasteryReward(CardData card, UserData udata)
        {
            if (udata == null || !card.IsCharacter()) return false;
            int level = udata.GetMasteryLevel(card.id);
            for (int i = 1; i <= level; i++)
            {
                if (MasterySystem.HasPendingReward(udata, card, i))
                    return true;
            }
            return false;
        }
    }
}
