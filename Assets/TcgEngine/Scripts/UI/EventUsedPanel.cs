using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Panel de eventos (cartas jugadas + en mano), abierto al pulsar EVENTOS en RecursosUI.
    /// Reutiliza el mismo card_prefab de CardSelector (CardSelectorCard) con carousel idéntico.
    /// Las cartas ya usadas se muestran face-up; las que siguen en mano muestran el reverso blanco.
    ///
    /// Setup en Unity:
    ///   • Duplicar el GO CardSelector → renombrar EventUsedPanel.
    ///   • Eliminar/desactivar el hijo SelectOk.
    ///   • Asignar este script al GO raíz y rellenar los campos de Inspector.
    ///   • Botón X → OnClickClose() | ArrowNext → OnClickNext() | ArrowPrev → OnClickPrev()
    /// </summary>
    public class EventUsedPanel : MonoBehaviour
    {
        [Header("Panel")]
        public UIPanel panel;

        [Header("Carousel (mismo prefab que CardSelector)")]
        public GameObject    card_prefab;
        public RectTransform content;
        public Text          title;
        public Text          subtitle;
        public float         card_spacing = 100f;

        [Header("Reverso")]
        public Sprite reverse_card_sprite;  // Asignar: reverse_white_card

        // ── Estado ────────────────────────────────────────────────────────────────
        private List<Card> card_list   = new List<Card>();
        private List<bool> card_hidden = new List<bool>(); // true → mostrar reverso

        private List<CardSelectorCard> selector_list = new List<CardSelectorCard>();

        private Vector2 mouse_start;
        private int     mouse_start_index;
        private int     selection_index = 0;
        private bool    drag            = false;
        private float   mouse_scroll    = 0f;
        private bool    is_showing      = false;

        private static EventUsedPanel instance;

        // ── Unity ─────────────────────────────────────────────────────────────────

        void Awake() { instance = this; }
        void Start()  { panel?.Hide(); }

        void Update()
        {
            if (!is_showing) return;

            // Drag
            Vector2 mouse_pos = GetMouseRectPosition();
            Vector2 move = mouse_pos - mouse_start;
            if (drag && move.magnitude > 0.1f)
            {
                selection_index = mouse_start_index - Mathf.RoundToInt(move.x / card_spacing);
                selection_index = Mathf.Clamp(selection_index, 0, selector_list.Count - 1);
            }

            // Scroll
            mouse_scroll += -Input.mouseScrollDelta.y;
            if (mouse_scroll > 0.5f)  { OnClickNext(); mouse_scroll -= 1f; }
            else if (mouse_scroll < -0.5f) { OnClickPrev(); mouse_scroll += 1f; }

            // Animar posición / escala de cada slot
            foreach (CardSelectorCard card in selector_list)
            {
                bool selected = card.GetIndex() == selection_index;
                card.SetTargetPos(GetCardPosition(card));
                card.SetTargetScale(selected ? Vector3.one : Vector3.one * 0.5f);
            }

            // Cerrar con clic derecho
            if (Input.GetMouseButtonDown(1))
                ClosePanel();
        }

        // ── API pública ───────────────────────────────────────────────────────────

        public static void Show(bool is_opponent)
        {
            if (instance == null) return;
            instance.Populate(is_opponent);
            instance.panel?.Show();
            instance.is_showing = true;
        }

        public static void Hide()
        {
            if (instance != null) instance.ClosePanel();
        }

        // ── Lógica interna ────────────────────────────────────────────────────────

        private void Populate(bool is_opponent)
        {
            card_list.Clear();
            card_hidden.Clear();

            Game gdata = GameClient.Get()?.GetGameData();
            if (gdata == null) return;

            int local_id  = GameClient.Get().GetPlayerID();
            int target_id = is_opponent ? (1 - local_id) : local_id;
            Player player = gdata.GetPlayer(target_id);
            if (player == null) return;

            int used = player.cards_event_discard.Count;
            int hand = player.cards_event_hand.Count;

            if (title != null)
                title.text = is_opponent ? "RIVAL — EVENTOS" : "EVENTOS";
            if (subtitle != null)
                subtitle.text = used + " usada" + (used != 1 ? "s" : "") +
                                (hand > 0 ? "  ·  " + hand + " en mano" : "");

            foreach (Card card in player.cards_event_discard)
            { card_list.Add(card); card_hidden.Add(false); }

            foreach (Card card in player.cards_event_hand)
            { card_list.Add(card); card_hidden.Add(true); }

            selection_index = 0;
            RefreshPanel();
        }

        private void RefreshPanel()
        {
            foreach (CardSelectorCard c in selector_list)
                Destroy(c.gameObject);
            selector_list.Clear();
            drag = false;
            mouse_scroll = 0f;

            for (int i = 0; i < card_list.Count; i++)
            {
                Card card = card_list[i];
                if (CardData.Get(card.card_id) == null) continue;

                GameObject obj = Instantiate(card_prefab, content.transform);
                CardSelectorCard sc = obj.GetComponent<CardSelectorCard>();
                sc.SetIndex(i);

                if (card_hidden[i])
                    sc.SetHidden(reverse_card_sprite);
                else
                    sc.SetCard(card);

                Vector3 pos   = GetCardPosition(sc);
                Vector3 scale = (i == selection_index ? 1f : 0.5f) * Vector3.one;
                sc.SetTargetPos(pos);
                sc.SetTargetScale(scale);
                obj.GetComponent<RectTransform>().anchoredPosition = pos;

                selector_list.Add(sc);
            }
        }

        private void ClosePanel()
        {
            is_showing = false;
            panel?.Hide();
        }

        private Vector2 GetCardPosition(CardSelectorCard card)
        {
            int offset = card.GetIndex() - selection_index;
            Vector2 pos = new Vector2(offset * card_spacing, offset != 0 ? 50f : 0f);
            pos += Vector2.right * (offset != 0 ? Mathf.Sign(offset) * 140f : 0f);
            return pos;
        }

        private Vector2 GetMouseRectPosition()
        {
            Vector2 localpoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                content, Input.mousePosition,
                GetComponentInParent<Canvas>().worldCamera,
                out localpoint);
            return localpoint;
        }

        // ── Botones UI (asignar en Inspector) ─────────────────────────────────────

        public void OnClickNext()
        {
            selection_index = Mathf.Clamp(selection_index + 1, 0, selector_list.Count - 1);
        }

        public void OnClickPrev()
        {
            selection_index = Mathf.Clamp(selection_index - 1, 0, selector_list.Count - 1);
        }

        public void OnClickClose()
        {
            ClosePanel();
        }

        public void OnClickMouseDown()
        {
            mouse_start = GetMouseRectPosition();
            mouse_start_index = selection_index;
            drag = true;
        }

        public void OnClickMouseUp()
        {
            drag = false;
        }

        public static EventUsedPanel Get() => instance;
    }
}
