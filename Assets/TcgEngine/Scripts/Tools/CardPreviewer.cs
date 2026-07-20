using UnityEngine;
using TcgEngine.Client;

namespace TcgEngine
{
    /// <summary>
    /// Inicializa un BoardCard en la escena de prueba con una carta real.
    /// Pon el id de cualquier carta (ej. "10" = León-fuego) y dale al Play.
    /// </summary>
    [RequireComponent(typeof(BoardCard))]
    public class CardPreviewer : MonoBehaviour
    {
        public string card_id = "10";

        private void Start()
        {
            CardData.Load();
            VariantData.Load();

            CardData data = CardData.Get(card_id);
            if (data == null)
            {
                Debug.LogWarning($"[CardPreviewer] No se encontró CardData con id: {card_id}");
                return;
            }

            Player player = new Player(0);
            Card card = Card.Create(data, VariantData.GetDefault(), player);
            card.revealed = true;

            BoardCard bc = GetComponent<BoardCard>();
            bc.SetCard(card);
        }
    }
}
