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

        [Header("Filtro maestría")]
        public GameObject mastery_filter_btn;       // Botón "Subida de nivel" — asignar en Inspector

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
        private bool     show_events            = false;
        private TeamData filter_team            = null;
        private bool     filter_mastery_pending = false;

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
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            show_events            = false;
            filter_mastery_pending = false;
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
            if (!spawned) return;

            UserData    udata = Authenticator.Get()?.UserData;
            VariantData def   = VariantData.GetDefault();

            int total = 0, unlocked_count = 0;

            RefreshTabColors();

            foreach (CollectionCard cc in all_cards)
            {
                CardData card        = cc.GetCard();
                bool     is_creature = card.IsCharacter();
                bool     is_event    = card.IsEvent();

                bool tab_match     = show_events ? is_event : is_creature;
                bool team_match    = !is_creature || filter_team == null || card.team == filter_team;
                bool mastery_match = !filter_mastery_pending || HasUnclaimedMasteryReward(card, udata);
                bool visible       = tab_match && team_match && mastery_match;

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
                }
                else
                {
                    Sprite sp = is_event ? locked_event_sprite : locked_creature_sprite;
                    cc.SetLocked(true, sp);
                }
            }

            if (counter_text != null)
            {
                counter_text.gameObject.SetActive(!filter_mastery_pending);
                if (!filter_mastery_pending)
                    counter_text.text = $"{unlocked_count} / {total}";
            }

            update_grid       = true;
            update_grid_timer = 0f;

            if (scroll_rect != null)
                scroll_rect.verticalNormalizedPosition = 1f;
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
            }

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
                redeem_text.text = $"{qty} / {REDEEM_THRESHOLD}";

            if (redeem_hint_text != null)
            {
                bool is_golden = selected_card.team != null &&
                                 selected_card.team.id.ToLower() == "gold";
                int reward = is_golden ? REDEEM_COINS_GOLDEN : REDEEM_COINS_NORMAL;
                redeem_hint_text.text = $"Cada 10 copias extra = {reward} WC\n(Siempre conservarás 1 copia)";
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

            RefreshCards();
            RefreshRedeemUI();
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
            show_events = false;
            if (factions_group != null) factions_group.SetActive(true);
            RefreshCards();
        }

        public void OnClickEvents()
        {
            show_events = true;
            filter_team            = null;
            filter_mastery_pending = false;
            if (factions_group != null) factions_group.SetActive(false);
            if (team_filters.Length > 0)
                IconButton.DeactivateAll(team_filters[0].group);
            RefreshCards();
        }

        private void RefreshTabColors()
        {
            if (mastery_filter_btn != null)
                mastery_filter_btn.SetActive(!show_events);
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
        }

        public void OnClickMaestrias()
        {
            if (selected_card == null) return;
            MasteryPanel.Get()?.ShowForCard(selected_card);
        }

        public void OnClickFilterMastery()
        {
            filter_mastery_pending = !filter_mastery_pending;
            // Al activar el filtro, forzar vista Criaturas
            if (filter_mastery_pending && show_events)
                OnClickCreatures();
            else
                RefreshCards();
        }

        public void OnClickBack()
        {
            filter_mastery_pending = false;
            Hide();
            MainMenu.Get()?.RefreshMasteryBadge();
        }

        // ── Helper maestría ───────────────────────────────────────────────

        public static bool HasUnclaimedMasteryReward(CardData card, UserData udata)
        {
            if (udata == null || !card.IsCharacter()) return false;
            int level = udata.GetMasteryLevel(card.id);
            for (int i = 1; i <= level; i++)
            {
                if (!udata.HasReward($"mastery_{card.id}_{i}"))
                    return true;
            }
            return false;
        }

        public static int CountUnclaimedMasteryRewards(UserData udata)
        {
            if (udata == null) return 0;
            int count = 0;
            foreach (CardData card in CardData.GetAll())
            {
                if (HasUnclaimedMasteryReward(card, udata))
                    count++;
            }
            return count;
        }
    }
}
