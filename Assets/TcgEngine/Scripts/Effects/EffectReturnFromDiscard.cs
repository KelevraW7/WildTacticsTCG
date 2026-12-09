using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/ReturnFromDiscard", order = 10)]
    public class EffectReturnFromDiscard : EffectData
    {
        // Works with AbilityTarget.None; uses caster.player_id to identify the owner.
        // Picks one random character from that player's cards_discard and moves it to deck bottom.
        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster)
        {
            Game data = logic.GetGameData();
            Player player = data.GetPlayer(caster.player_id);
            if (player == null)
                return;

            List<Card> candidates = new List<Card>();
            foreach (Card card in player.cards_discard)
            {
                if (card != null && card.CardData != null && card.CardData.IsCharacter())
                    candidates.Add(card);
            }

            if (candidates.Count == 0)
                return;

            int index = UnityEngine.Random.Range(0, candidates.Count);
            Card chosen = candidates[index];

            //Los huecos del tablero solo se rellenan cuando muere una criatura. Si el mazo estaba vacio en ese
            //momento, el hueco se quedo libre: esta carta es la que lo ocupa, en vez de esperar en el mazo
            bool deck_was_empty = player.cards_deck.Count == 0;

            player.RemoveCardFromAllGroups(chosen);
            player.cards_deck.Add(chosen);
            chosen.Clear();

            if (deck_was_empty)
            {
                List<Slot> empty_slots = player.GetEmptySlots();
                if (empty_slots.Count > 0)
                {
                    Slot free_slot = empty_slots[0];
                    logic.ResolveQueue.AddCallback(() => logic.DrawCardToBoard(player, free_slot));
                }
            }
        }
    }
}
