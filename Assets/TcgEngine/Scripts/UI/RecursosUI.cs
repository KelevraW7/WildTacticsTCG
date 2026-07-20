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
                mazo_value.text = player.cards_deck.Count.ToString();

            if (eventos_value != null)
                eventos_value.text = player.events_drawn + "/" + Game.shared_events_max;

            if (derrotadas_value != null)
                derrotadas_value.text = player.cards_discard.Count.ToString();

            if (bendicion_value != null)
                bendicion_value.text = "Ninguna";
        }

        private void OnClickDerrotadas()
        {
            if (!GameClient.Get().IsReady()) return;

            int player_id = is_opponent
                ? GameClient.Get().GetOpponentPlayerID()
                : GameClient.Get().GetPlayerID();

            Player player = GameClient.Get().GetGameData().GetPlayer(player_id);
            if (player == null) return;

            CardSelector.Get().Show(player.cards_discard, "Derrotadas");
        }

        private void OnClickEventos()
        {
            if (!GameClient.Get().IsReady()) return;
            EventUsedPanel.Show(is_opponent);
        }

    }
}
