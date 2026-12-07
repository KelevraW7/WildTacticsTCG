using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    public class RecursosUI : MonoBehaviour
    {
        [Header("Es del rival?")]
        public bool is_opponent;

        [Header("Values")]
        public TextMeshProUGUI mazo_value;
        public TextMeshProUGUI eventos_value;
        public TextMeshProUGUI derrotadas_value;
        public TextMeshProUGUI bendicion_value;

        [Header("Botones")]
        public Button derrotadas_button;
        public Button eventos_button;

        private int last_deck_count = -1;

        void Start()
        {
            if (derrotadas_button != null)
                derrotadas_button.onClick.AddListener(OnClickDerrotadas);
            if (eventos_button != null)
                eventos_button.onClick.AddListener(OnClickEventos);
        }

        void Update()
        {
            if (!GameClient.Get().IsReady())
                return;

            int player_id = is_opponent
                ? GameClient.Get().GetOpponentPlayerID()
                : GameClient.Get().GetPlayerID();

            Game data = GameClient.Get().GetGameData();
            Player player = data.GetPlayer(player_id);

            if (player == null)
                return;

            if (mazo_value != null)
            {
                int deck_count = player.cards_deck.Count;
                //Si el mazo crece durante la partida (ej: Retorno de las sombras), avisamos con un "+N" flotante.
                //turn_count > 0 evita animar el reparto inicial de cartas.
                if (last_deck_count >= 0 && deck_count > last_deck_count && data.turn_count > 0)
                    StartCoroutine(DeckGainAnimation(deck_count - last_deck_count));
                last_deck_count = deck_count;
                mazo_value.text = deck_count.ToString();
            }

            if (eventos_value != null)
                eventos_value.text = player.events_drawn + "/" + Game.shared_events_max;

            if (derrotadas_value != null)
                derrotadas_value.text = player.cards_discard.Count.ToString();

            //Bonus pendiente de Golpe del destino. Mientras el dado rueda no se desvela el resultado.
            if (bendicion_value != null)
                bendicion_value.text = player.next_attack_bonus > 0 && !DiceRollUI.IsRolling
                    ? "Dado +" + player.next_attack_bonus
                    : "Ninguna";
        }

        //Texto "+N" que sube y se desvanece junto al contador del mazo, y "latido" del propio contador.
        private IEnumerator DeckGainAnimation(int amount)
        {
            TextMeshProUGUI fx = Instantiate(mazo_value, mazo_value.transform.parent);
            fx.gameObject.name = "MazoGainFX";
            fx.text = "+" + amount;
            fx.color = new Color(0.45f, 1f, 0.45f, 1f);
            fx.raycastTarget = false;
            LayoutElement fx_layout = fx.gameObject.AddComponent<LayoutElement>();
            fx_layout.ignoreLayout = true; //que no altere el layout del panel

            RectTransform fx_rect = fx.rectTransform;
            RectTransform value_rect = mazo_value.rectTransform;
            Vector2 start_pos = value_rect.anchoredPosition + new Vector2(-45f, 0f);
            Vector3 base_scale = mazo_value.transform.localScale;

            float duration = 1.4f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);

                fx_rect.anchoredPosition = start_pos + new Vector2(0f, 40f * k);
                Color c = fx.color;
                c.a = 1f - Mathf.Clamp01((k - 0.5f) / 0.5f); //se desvanece en la segunda mitad
                fx.color = c;

                //latido del contador durante el primer 0.4 s
                float pulse = t < 0.4f ? 1f + 0.35f * Mathf.Sin(t / 0.4f * Mathf.PI) : 1f;
                mazo_value.transform.localScale = base_scale * pulse;
                yield return null;
            }

            mazo_value.transform.localScale = base_scale;
            Destroy(fx.gameObject);
        }

        private void OnClickDerrotadas()
        {
            if (!GameClient.Get().IsReady()) return;

            int player_id = is_opponent
                ? GameClient.Get().GetOpponentPlayerID()
                : GameClient.Get().GetPlayerID();

            Player player = GameClient.Get().GetGameData().GetPlayer(player_id);
            if (player == null) return;

            CardSelector.Get().Show(player.cards_discard, "Cementerio");
        }

        private void OnClickEventos()
        {
            if (!GameClient.Get().IsReady()) return;
            EventUsedPanel.Show(is_opponent);
        }

    }
}
