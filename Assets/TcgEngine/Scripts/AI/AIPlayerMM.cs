using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine.AI
{
    /// <summary>
    /// AI player using the MinMax AI algorithm
    /// </summary>

    public class AIPlayerMM : AIPlayer
    {
        private AILogic ai_logic;

        private bool is_playing      = false;
        private int  last_event_turn = -1; // evita jugar evento entre ataques de GOLPEAR

        public AIPlayerMM(GameLogic gameplay, int id, int level)
        {
            this.gameplay = gameplay;
            player_id = id;
            ai_level = Mathf.Clamp(level, 1, 10);
            ai_logic = AILogic.Create(id, ai_level);
        }

        public override void Update()
        {
            Game game_data = gameplay.GetGameData();
            Player player = game_data.GetPlayer(player_id);

            if (!is_playing && game_data.IsPlayerTurn(player))
            {
                is_playing = true;
                TimeTool.StartCoroutine(AiTurn());
            }

            if (!game_data.IsPlayerTurn(player) && ai_logic.IsRunning())
                Stop();
        }

        private IEnumerator AiTurn()
        {
            yield return new WaitForSeconds(1f);

            // Esperar a que se resuelvan todos los efectos de inicio de turno
            // (VOLAR, escenarios elementales, recuperación de parálisis EMBESTIR, etc.)
            yield return new WaitUntil(() => !gameplay.IsResolving());
            yield return new WaitForSeconds(0.3f);

            // Evaluar y jugar carta de evento — solo una vez por turno de juego
            // (evita que GOLPEAR permita usar el evento entre sus dos ataques)
            Game _gd = gameplay.GetGameData();
            if (_gd.turn_count != last_event_turn)
                last_event_turn = _gd.turn_count;
            else
                _gd = null;

            Card ev = _gd != null ? FindEventCardToPlay() : null;
            if (ev != null)
            {
                TcgEngine.UI.AIEventModal.RequestShow(ev);
                if (TcgEngine.UI.AIEventModal.IsShowing)
                    yield return new WaitUntil(() => !TcgEngine.UI.AIEventModal.IsShowing);
                yield return new WaitForSeconds(0.5f); // esperar fade-out del panel
                gameplay.PlayCard(ev, Slot.None);
                yield return new WaitForSeconds(0.5f);
            }

            Game game_data = gameplay.GetGameData();
            ai_logic.RunAI(game_data);

            while (ai_logic.IsRunning())
            {
                yield return new WaitForSeconds(0.1f);
            }

            AIAction best = ai_logic.GetBestAction();

            if (best != null)
            {
                Debug.Log("Execute AI Action: " + best.GetText(game_data) + "\n" + ai_logic.GetNodePath());
                ExecuteAction(best);
            }

            ai_logic.ClearMemory();

            yield return new WaitForSeconds(0.5f);
            is_playing = false;
        }

        // ── Lógica de cartas de evento ─────────────────────────────────────────────

        private Card FindEventCardToPlay()
        {
            Game game_data  = gameplay.GetGameData();
            Player player   = game_data.GetPlayer(player_id);
            Player opponent = game_data.GetOpponentPlayer(player_id);

            foreach (Card card in player.cards_event_hand)
            {
                if (card?.CardData == null) continue;
                if (ShouldPlayEventCard(card, player, opponent))
                    return card;
            }
            return null;
        }

        private bool ShouldPlayEventCard(Card card, Player player, Player opponent)
        {
            switch (card.card_id)
            {
                case "ev_5": // BENDICIÓN DE LOS ANCESTROS — cura 2 HP a todas las criaturas propias
                {
                    int damaged = player.cards_board.FindAll(c => c.damage > 0).Count;
                    bool critical = player.cards_board.Count == 1 && damaged == 1;
                    return damaged >= 2 || critical;
                }

                case "ev_11": // ESPIONAJE MILITAR — roba carta de evento del rival
                {
                    // Jugar si el rival tiene al menos 1 carta de evento en mano
                    return opponent.cards_event_hand.Count > 0;
                }

                case "ev_6": // MALDICIÓN DEL VACÍO — 2 daño a todas las criaturas enemigas
                {
                    int enemyCount = opponent.cards_board.Count;
                    if (enemyCount >= 2) return true;
                    if (enemyCount == 1 && opponent.cards_board[0].GetHP() <= 2) return true;
                    return false;
                }

                case "ev_7": // VOLCÁN DESTRUCTOR — cura criaturas de fuego
                    return CountTeamCards(player.cards_board, "fire") > CountTeamCards(opponent.cards_board, "fire");

                case "ev_8": // MAREMOTO DESOLADOR — cura criaturas de agua
                    return CountTeamCards(player.cards_board, "water") > CountTeamCards(opponent.cards_board, "water");

                case "ev_9": // JUNGLA FRONDOSA — cura criaturas de planta
                    return CountTeamCards(player.cards_board, "plant") > CountTeamCards(opponent.cards_board, "plant");

                default:
                    return false;
            }
        }

        private int CountTeamCards(List<Card> cards, string team_id)
        {
            int count = 0;
            foreach (Card c in cards)
                if (c?.CardData?.team?.id?.ToLower() == team_id) count++;
            return count;
        }

        private void Stop()
        {
            ai_logic.Stop();
            is_playing = false;
        }

        //----------

        private void ExecuteAction(AIAction action)
        {
            if (!CanPlay())
                return;

            if (action.type == GameAction.PlayCard)
            {
                PlayCard(action.card_uid, action.slot);
            }

            if (action.type == GameAction.Attack)
            {
                AttackCard(action.card_uid, action.target_uid);
            }

            if (action.type == GameAction.Move)
            {
                MoveCard(action.card_uid, action.slot);
            }

            if (action.type == GameAction.CastAbility)
            {
                CastAbility(action.card_uid, action.ability_id);
            }

            if (action.type == GameAction.SelectCard)
            {
                SelectCard(action.target_uid);
            }

            if (action.type == GameAction.SelectSlot)
            {
                SelectSlot(action.slot);
            }

            if (action.type == GameAction.SelectChoice)
            {
                SelectChoice(action.value);
            }

            if (action.type == GameAction.CancelSelect)
            {
                CancelSelect();
            }

            if (action.type == GameAction.EndTurn)
            {
                EndTurn();
            }

            if (action.type == GameAction.Resign)
            {
                Resign();
            }
        }

        private void PlayCard(string card_uid, Slot slot)
        {
            Game game_data = gameplay.GetGameData();
            Card card = game_data.GetCard(card_uid);
            if (card != null)
            {
                gameplay.PlayCard(card, slot);
            }
        }

        private void MoveCard(string card_uid, Slot slot)
        {
            Game game_data = gameplay.GetGameData();
            Card card = game_data.GetCard(card_uid);
            if (card != null)
            {
                gameplay.MoveCard(card, slot); 
            }
        }

        private void AttackCard(string attacker_uid, string target_uid)
        {
            Game game_data = gameplay.GetGameData();
            Card card = game_data.GetCard(attacker_uid);
            Card target = game_data.GetCard(target_uid);
            if (card != null && target != null)
            {
                gameplay.AttackTarget(card, target);
            }
        }

        private void CastAbility(string caster_uid, string ability_id)
        {
            Game game_data = gameplay.GetGameData();
            Card caster = game_data.GetCard(caster_uid);
            AbilityData iability = AbilityData.Get(ability_id);
            if (caster != null && iability != null)
            {
                gameplay.CastAbility(caster, iability);
            }
        }

        private void SelectCard(string target_uid)
        {
            Game game_data = gameplay.GetGameData();
            Card target = game_data.GetCard(target_uid);
            if (target != null)
            {
                gameplay.SelectCard(target);
            }
        }

        private void SelectSlot(Slot slot)
        {
            if (slot != Slot.None)
            {
                gameplay.SelectSlot(slot);
            }
        }

        private void SelectChoice(int choice)
        {
            gameplay.SelectChoice(choice);
        }

        private void CancelSelect()
        {
            if (CanPlay())
            {
                gameplay.CancelSelection();
            }
        }

        private void EndTurn()
        {
            if (CanPlay())
            {
                gameplay.EndTurn();
            }
        }

        private void Resign()
        {
            int other = player_id == 0 ? 1 : 0;
            gameplay.EndGame(other);
        }

    }

}