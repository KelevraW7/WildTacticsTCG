using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    public class AIEventModal : MonoBehaviour
    {
        [Header("Panel")]
        public UIPanel panel;

        [Header("Card info")]
        public Image            card_image;
        public Image            card_frame;     // Overlay del marco (silver_frame_card_board)
        public TextMeshProUGUI  card_title;
        public TextMeshProUGUI  card_desc;

        [Header("Timer")]
        public Image  timer_bar;
        public float  display_duration = 5f;

        // ── Estado interno ────────────────────────────────────────────────────────
        private float  timer   = 0f;
        private bool   showing = false;

        // UID de la última carta mostrada vía RequestShow; evita re-mostrar en OnCardPlayed
        private string last_request_uid = null;

        private static AIEventModal instance;
        public  static AIEventModal Get() => instance;

        // True mientras el modal está visible; la IA lo usa para esperar antes de jugar
        public static bool IsShowing => instance != null && instance.showing;

        void Awake() { instance = this; }

        void Start()
        {
            GameClient client = GameClient.Get();
            if (client != null)
                client.onCardPlayed += OnCardPlayed;

            if (panel != null) panel.Hide();
        }

        void OnDestroy()
        {
            GameClient client = GameClient.Get();
            if (client != null)
                client.onCardPlayed -= OnCardPlayed;
        }

        // ── API pública ───────────────────────────────────────────────────────────

        /// <summary>
        /// La IA llama esto ANTES de jugar la carta.
        /// El modal se muestra y cuenta atrás. La IA espera con WaitUntil(!IsShowing)
        /// y después llama gameplay.PlayCard() ella misma — el efecto se aplica tras el cierre.
        /// </summary>
        public static void RequestShow(Card card)
        {
            AIEventModal inst = Get();
            if (inst == null || inst.panel == null) return;
            inst.last_request_uid = card?.uid;
            inst.Show(card);
        }

        // ── Eventos del cliente ───────────────────────────────────────────────────

        private void OnCardPlayed(Card card, Slot slot)
        {
            if (showing) return;
            if (card == null || card.CardData == null) return;
            if (!card.CardData.IsEvent()) return;

            // Si esta carta ya fue mostrada por RequestShow, no duplicar
            if (card.uid == last_request_uid) { last_request_uid = null; return; }

            Game data = GameClient.Get()?.GetGameData();
            if (data == null) return;

            int local_id = GameClient.Get().GetPlayerID();
            if (card.player_id == local_id) return;

            Show(card);
        }

        // ── Lógica interna ────────────────────────────────────────────────────────

        private void Show(Card card)
        {
            CardData icard = card.CardData;

            if (card_image != null)
                card_image.sprite = icard.art_board != null
                    ? icard.art_board
                    : icard.GetFullArt(card.VariantData);

            if (card_title != null)
                card_title.text = icard.GetTitle().ToUpper();

            if (card_desc != null)
            {
                string desc = icard.GetDesc();
                card_desc.text = !string.IsNullOrWhiteSpace(desc) ? desc : icard.GetAbilitiesDesc();
            }

            if (timer_bar != null)
                timer_bar.fillAmount = 1f;

            timer   = 0f;
            showing = true;

            if (panel != null) panel.Show();
        }

        void Update()
        {
            if (!showing) return;

            timer += Time.deltaTime;
            if (timer_bar != null)
                timer_bar.fillAmount = Mathf.Clamp01(1f - timer / display_duration);

            if (timer >= display_duration)
            {
                showing = false;
                if (panel != null) panel.Hide();
                // La IA juega la carta ella misma tras WaitUntil(!IsShowing) + delay breve
            }
        }
    }
}
