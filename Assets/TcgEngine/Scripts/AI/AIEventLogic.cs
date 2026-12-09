using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine.AI
{
    /// <summary>
    /// Decision para jugar una carta de evento: que carta, sobre que slot y (si procede) que elemento elegir.
    /// </summary>
    public class AIEventPlan
    {
        public Card card;
        public Slot slot = Slot.None;     //Slot de la criatura objetivo (eventos con PlayTarget). Slot.None si no hay objetivo
        public bool needs_choice = false; //La carta abre un selector de opciones despues de jugarla (ev_1)
        public string element_id = null;  //Elemento elegido (solo IA logica). null = la IA aleatoria elige al azar
        public float score = 0f;
    }

    /// <summary>
    /// Logica compartida de la IA para jugar cartas de evento (todas las dificultades).
    ///   · Facil   -> PlanRandom: carta al azar y objetivo al azar entre los validos, sin pensar.
    ///   · Medio / Dificil -> PlanLogical: evalua cada carta segun el estado de la partida y elige objetivo/elemento con logica.
    ///     Medio juega la primera carta util; Dificil juega la de mayor puntuacion.
    /// Cartas cubiertas: ev_1, ev_5, ev_6, ev_7, ev_8, ev_9, ev_10, ev_11, ev_12, ev_13, ev_17, ev_19, ev_3, ev_16, ev_34.
    /// </summary>
    public static class AIEventLogic
    {
        public const int MaxEventsPerTurn = 3;

        private static readonly string[] elements = { "fire", "water", "plant" };

        // ── Facil: todo aleatorio ──────────────────────────────────────────────────

        public static AIEventPlan PlanRandom(GameLogic gameplay, int player_id, System.Random rand)
        {
            Game g = gameplay.GetGameData();
            Player me = g.GetPlayer(player_id);
            Player opp = g.GetOpponentPlayer(player_id);

            List<Card> hand = new List<Card>(me.cards_event_hand);
            while (hand.Count > 0)
            {
                int i = rand.Next(hand.Count);
                Card card = hand[i];
                hand.RemoveAt(i);
                if (card == null || card.CardData == null)
                    continue;

                AIEventPlan plan = new AIEventPlan();
                plan.card = card;
                plan.needs_choice = HasChoice(card);

                if (NeedsPlayTarget(card))
                {
                    List<Card> pool = new List<Card>(me.cards_board);
                    pool.AddRange(opp.cards_board);
                    List<Card> valid = ValidTargets(g, card, pool);
                    if (valid.Count == 0)
                        continue; //Sin objetivo valido, prueba otra carta
                    plan.slot = valid[rand.Next(valid.Count)].slot;
                    return plan;
                }

                if (g.CanPlayCard(card, Slot.None))
                    return plan;
            }
            return null;
        }

        // ── Medio / Dificil: logica ────────────────────────────────────────────────

        public static AIEventPlan PlanLogical(GameLogic gameplay, int player_id, bool pick_best)
        {
            Game g = gameplay.GetGameData();
            Player me = g.GetPlayer(player_id);
            Player opp = g.GetOpponentPlayer(player_id);

            AIEventPlan best = null;
            foreach (Card card in new List<Card>(me.cards_event_hand))
            {
                if (card == null || card.CardData == null)
                    continue;

                AIEventPlan plan = Evaluate(g, me, opp, card);
                if (plan == null || plan.score <= 0f)
                    continue;

                if (!pick_best)
                    return plan; //Medio: la primera que tenga sentido jugar
                if (best == null || plan.score > best.score)
                    best = plan;
            }
            return best; //Dificil: la de mayor valor
        }

        private static AIEventPlan Evaluate(Game g, Player me, Player opp, Card card)
        {
            switch (card.card_id)
            {
                case "ev_5": return EvalHeal(g, me, card);
                case "ev_6": return EvalCurse(g, opp, card);
                case "ev_7": return EvalScenario(g, me, opp, card, "fire");
                case "ev_8": return EvalScenario(g, me, opp, card, "water");
                case "ev_9": return EvalScenario(g, me, opp, card, "plant");
                case "ev_10": return EvalReturn(g, me, card);
                case "ev_11": return EvalSteal(g, opp, card);
                case "ev_12": return EvalStorm(g, me, opp, card);
                case "ev_13": return EvalRitual(g, opp, card);
                case "ev_3": return EvalDevastating(g, me, opp, card);
                case "ev_16": return EvalDestiny(g, me, opp, card);
                case "ev_17": return EvalEquip(g, me, opp, card, false);
                case "ev_19": return EvalEquip(g, me, opp, card, true);
                case "ev_1": return EvalTransmute(g, me, opp, card);
                case "ev_34": return EvalQuake(g, me, opp, card);
            }
            return null; //Carta sin logica definida: la IA no la juega
        }

        //ev_5 Bendicion: +2 HP a todas mis criaturas
        private static AIEventPlan EvalHeal(Game g, Player me, Card card)
        {
            int heal = 0;
            bool saves_low = false;
            foreach (Card c in me.cards_board)
            {
                int missing = Mathf.Min(c.damage, 2);
                heal += missing;
                if (missing > 0 && c.GetHP() <= 2)
                    saves_low = true;
            }
            if (heal >= 3 || (saves_low && heal >= 1))
                return MakePlan(g, card, Slot.None, heal + (saves_low ? 2f : 0f));
            return null;
        }

        //ev_6 Maldicion: 2 de dano a todas las criaturas enemigas
        private static AIEventPlan EvalCurse(Game g, Player opp, Card card)
        {
            int count = opp.cards_board.Count;
            int dmg = 0, kills = 0;
            foreach (Card c in opp.cards_board)
            {
                dmg += Mathf.Min(2, c.GetHP());
                if (c.GetHP() <= 2)
                    kills++;
            }
            bool worth = count >= 2 || (count == 1 && opp.cards_board[0].GetHP() <= 2);
            if (worth)
                return MakePlan(g, card, Slot.None, dmg + kills * 2f);
            return null;
        }

        //ev_7/8/9 Escenarios: curan a TODAS las criaturas del tipo (mias y rivales), asi que solo si tengo mas que el rival
        private static AIEventPlan EvalScenario(Game g, Player me, Player opp, Card card, string team_id)
        {
            if (g.active_scenario_id == card.card_id)
                return null; //Ya esta activo

            int diff = CountTeam(me.cards_board, team_id) - CountTeam(opp.cards_board, team_id);
            if (diff <= 0)
                return null;

            //No pisar un escenario activo que ya me favorece igual o mas
            if (g.HasActiveScenario())
            {
                string active_team = ScenarioTeam(g.active_scenario_id);
                if (active_team != null)
                {
                    int active_diff = CountTeam(me.cards_board, active_team) - CountTeam(opp.cards_board, active_team);
                    if (active_diff >= diff)
                        return null;
                }
            }
            return MakePlan(g, card, Slot.None, diff * 2f);
        }

        //ev_10 Retorno de las sombras: devuelve una criatura del cementerio al mazo
        private static AIEventPlan EvalReturn(Game g, Player me, Card card)
        {
            int candidates = 0;
            foreach (Card c in me.cards_discard)
            {
                if (c != null && c.CardData != null && c.CardData.IsCharacter())
                    candidates++;
            }
            if (candidates >= 1 && (candidates >= 2 || me.cards_deck.Count <= 10))
                return MakePlan(g, card, Slot.None, 1f + candidates * 0.5f);
            return null;
        }

        //ev_11 Espionaje: roba un evento del rival
        private static AIEventPlan EvalSteal(Game g, Player opp, Card card)
        {
            if (opp.cards_event_hand.Count > 0)
                return MakePlan(g, card, Slot.None, 3f + opp.cards_event_hand.Count);
            return null;
        }

        //ev_34 Terremoto desgarrador: 2 de dano a TODAS las criaturas (tambien las mias). El caparazon
        //y la invencibilidad absorben el golpe; solo se juega si el balance de dano y bajas es claramente favorable
        private static AIEventPlan EvalQuake(Game g, Player me, Player opp, Card card)
        {
            float foe_score = QuakeScore(opp.cards_board);
            float my_score = QuakeScore(me.cards_board);

            float net = foe_score - my_score;
            if (net >= 2f)
                return MakePlan(g, card, Slot.None, net);
            return null;
        }

        //Valor del golpe del terremoto sobre un tablero: 1 por punto de dano real, +2 por baja
        private static float QuakeScore(List<Card> board)
        {
            float score = 0f;
            foreach (Card c in board)
            {
                if (c.HasStatus(StatusType.Shell) || c.HasStatus(StatusType.Invincibility))
                    continue;
                score += Mathf.Min(2, c.GetHP());
                if (c.GetHP() <= 2)
                    score += 2f;
            }
            return score;
        }

        //ev_12 Tormenta arcana: destruye TODAS las criaturas con 3 o menos HP (tambien las mias)
        private static AIEventPlan EvalStorm(Game g, Player me, Player opp, Card card)
        {
            int foes = 0, mine = 0;
            foreach (Card c in opp.cards_board)
                if (c.GetHP() <= 3) foes++;
            foreach (Card c in me.cards_board)
                if (c.GetHP() <= 3) mine++;

            int net = foes - mine;
            if (net >= 1)
                return MakePlan(g, card, Slot.None, net * 2f);
            return null;
        }

        //ev_13 Ritual de sacrificio: destruye una criatura rival al azar
        private static AIEventPlan EvalRitual(Game g, Player opp, Card card)
        {
            if (opp.cards_board.Count == 0)
                return null;
            return MakePlan(g, card, Slot.None, 2f + (opp.cards_board.Count == 1 ? 1f : 0f));
        }

        //ev_17 Hachas (+2 dano) y ev_19 Armadura de espinas: equipar a la mejor criatura propia
        private static AIEventPlan EvalEquip(Game g, Player me, Player opp, Card card, bool thorns)
        {
            Card best = null;
            float best_value = float.MinValue;
            foreach (Card c in ValidTargets(g, card, me.cards_board))
            {
                if (c.equipped_uids.Count >= Card.MaxEquipCount)
                    continue;

                float value = c.GetHP();
                foreach (Card enemy in opp.cards_board)
                {
                    int m = Matchup(c, enemy);
                    if (thorns)
                        value += m < 0 ? 2f : 0f; //Espinas: la criatura que mas ataques va a recibir
                    else
                        value += m > 0 ? 2f : 0f; //Hachas: la que tiene ventaja de tipo ataca mejor
                }
                if (!thorns)
                    value += c.GetAttack();
                value -= c.equipped_uids.Count * 0.5f; //Repartir equipamiento

                if (value > best_value)
                {
                    best_value = value;
                    best = c;
                }
            }
            if (best == null)
                return null;
            return MakePlan(g, card, best.slot, 5f + best_value * 0.1f);
        }

        //ev_3 Impacto devastador: el proximo ataque de la criatura hace el doble. Mejor en la que mas dano va a hacer
        private static AIEventPlan EvalDevastating(Game g, Player me, Player opp, Card card)
        {
            if (opp.cards_board.Count == 0)
                return null; //Nadie a quien golpear
            Card best = null;
            float best_value = float.MinValue;
            foreach (Card c in ValidTargets(g, card, me.cards_board))
            {
                if (c.equipped_uids.Count >= Card.MaxEquipCount || c.exhausted)
                    continue;

                float value = c.GetAttack() * 2f;
                foreach (Card enemy in opp.cards_board)
                {
                    int m = Matchup(c, enemy);
                    value += m > 0 ? 1f : (m < 0 ? -1f : 0f);
                    if (c.GetAttack() * 2 >= enemy.GetHP())
                        value += 1f; //Con el doble de dano mata a esta criatura
                }
                value -= c.equipped_uids.Count * 0.5f;

                if (value > best_value)
                {
                    best_value = value;
                    best = c;
                }
            }
            if (best == null)
                return null;
            return MakePlan(g, card, best.slot, 5f + best_value * 0.1f);
        }

        //ev_16 Golpe del destino: dado que suma al proximo ataque. Solo si puede atacar ahora y no tiene ya un bonus
        private static AIEventPlan EvalDestiny(Game g, Player me, Player opp, Card card)
        {
            if (me.next_attack_bonus > 0)
                return null;
            foreach (Card attacker in me.cards_board)
            {
                foreach (Card target in opp.cards_board)
                {
                    if (g.CanAttackTarget(attacker, target))
                        return MakePlan(g, card, Slot.None, 5.5f);
                }
            }
            return null;
        }

        //ev_1 Trasmutacion: busca la criatura y el elemento que mas mejoran el cruce de tipos
        private static AIEventPlan EvalTransmute(Game g, Player me, Player opp, Card card)
        {
            List<Card> pool = new List<Card>(me.cards_board);
            pool.AddRange(opp.cards_board);

            Card best_target = null;
            string best_element = null;
            int best_delta = 0;

            foreach (Card t in ValidTargets(g, card, pool))
            {
                bool mine = t.player_id == me.player_id;
                List<Card> others = mine ? opp.cards_board : me.cards_board;
                string current = t.GetTeamId();
                int current_value = MatchupValue(current, others);

                foreach (string e in elements)
                {
                    if (e == current)
                        continue;
                    int diff = MatchupValue(e, others) - current_value;
                    int delta = mine ? diff : -diff; //Aliada: quiero ventaja; rival: quiero que quede en desventaja
                    if (delta > best_delta)
                    {
                        best_delta = delta;
                        best_target = t;
                        best_element = e;
                    }
                }
            }

            if (best_target == null)
                return null;
            AIEventPlan plan = MakePlan(g, card, best_target.slot, best_delta);
            if (plan != null)
            {
                plan.needs_choice = true;
                plan.element_id = best_element;
            }
            return plan;
        }

        // ── Ejecucion ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Muestra la carta al jugador, la juega y, si abre un selector de elemento, resuelve la eleccion.
        /// handle_selector=false: la IA (Facil) deja que su propio Update resuelva el selector al azar.
        /// </summary>
        public static IEnumerator PlayPlan(GameLogic gameplay, int player_id, AIEventPlan plan, bool handle_selector)
        {
            Game g = gameplay.GetGameData();

            TcgEngine.UI.AIEventModal.RequestShow(plan.card);
            if (TcgEngine.UI.AIEventModal.IsShowing)
                yield return new WaitUntil(() => !TcgEngine.UI.AIEventModal.IsShowing);
            yield return new WaitForSeconds(0.5f); //esperar fade-out del panel

            gameplay.PlayCard(plan.card, plan.slot);
            yield return new WaitForSeconds(0.5f);

            if (plan.needs_choice)
            {
                //Esperar a que se abra el selector (hasta 2 s)
                float wait = 0f;
                while (g.selector == SelectorType.None && wait < 2f)
                {
                    wait += 0.1f;
                    yield return new WaitForSeconds(0.1f);
                }

                if (handle_selector && g.selector == SelectorType.SelectorChoice && g.selector_player_id == player_id)
                {
                    AbilityData ability = AbilityData.Get(g.selector_ability_id);
                    int index = FindElementChoice(ability, plan.element_id);
                    if (index < 0)
                        index = 0;
                    gameplay.SelectChoice(index);
                    yield return new WaitForSeconds(0.5f);
                }
                else if (!handle_selector)
                {
                    //Facil: su Update elige al azar; esperamos a que termine antes de seguir
                    wait = 0f;
                    while (g.selector != SelectorType.None && wait < 8f)
                    {
                        wait += 0.1f;
                        yield return new WaitForSeconds(0.1f);
                    }
                }
            }

            yield return new WaitUntil(() => !gameplay.IsResolving());
        }

        /// <summary>true si la carta sigue en la mano de eventos (la jugada fue rechazada).</summary>
        public static bool StillInHand(Game g, int player_id, AIEventPlan plan)
        {
            Player me = g.GetPlayer(player_id);
            return me != null && me.HasCard(me.cards_event_hand, plan.card);
        }

        // ── Helpers ────────────────────────────────────────────────────────────────

        private static AIEventPlan MakePlan(Game g, Card card, Slot slot, float score)
        {
            if (!g.CanPlayCard(card, slot))
                return null;
            AIEventPlan plan = new AIEventPlan();
            plan.card = card;
            plan.slot = slot;
            plan.score = score;
            return plan;
        }

        private static bool NeedsPlayTarget(Card card)
        {
            return card.CardData.HasAbility(AbilityTrigger.OnPlay, AbilityTarget.PlayTarget);
        }

        //La carta abre un ChoiceSelector (ev_1) tras elegir el objetivo
        private static bool HasChoice(Card card)
        {
            foreach (AbilityData ability in card.CardData.abilities)
            {
                if (ability == null || ability.chain_abilities == null)
                    continue;
                foreach (AbilityData chain in ability.chain_abilities)
                {
                    if (chain != null && chain.target == AbilityTarget.ChoiceSelector)
                        return true;
                }
            }
            return false;
        }

        //Objetivos del pool que la condiciones de la carta aceptan (es_criatura, no dorada, aliada...)
        private static List<Card> ValidTargets(Game g, Card card, List<Card> pool)
        {
            List<Card> list = new List<Card>();
            foreach (Card c in pool)
            {
                if (c != null && g.CanPlayCard(card, c.slot))
                    list.Add(c);
            }
            return list;
        }

        //Indice de la opcion del selector que cambia al elemento indicado
        private static int FindElementChoice(AbilityData ability, string element_id)
        {
            if (ability == null || ability.chain_abilities == null || element_id == null)
                return -1;
            for (int i = 0; i < ability.chain_abilities.Length; i++)
            {
                AbilityData choice = ability.chain_abilities[i];
                if (choice == null)
                    continue;
                foreach (EffectData effect in choice.effects)
                {
                    EffectChangeTeam change = effect as EffectChangeTeam;
                    if (change != null && change.new_team != null && change.new_team.id != null
                        && change.new_team.id.ToLower() == element_id)
                        return i;
                }
            }
            return -1;
        }

        private static int CountTeam(List<Card> cards, string team_id)
        {
            int count = 0;
            foreach (Card c in cards)
                if (c != null && c.GetTeamId() == team_id) count++;
            return count;
        }

        private static string ScenarioTeam(string scenario_id)
        {
            switch (scenario_id)
            {
                case "ev_7": return "fire";
                case "ev_8": return "water";
                case "ev_9": return "plant";
            }
            return null;
        }

        //Triangulo: fuego > planta, agua > fuego, planta > agua
        private static string Beats(string team_id)
        {
            switch (team_id)
            {
                case "fire": return "plant";
                case "water": return "fire";
                case "plant": return "water";
            }
            return null;
        }

        //+1 si a tiene ventaja sobre b, -1 si b la tiene sobre a, 0 en otro caso
        private static int Matchup(Card a, Card b)
        {
            string ta = a.GetTeamId();
            string tb = b.GetTeamId();
            if (Beats(ta) == tb) return 1;
            if (Beats(tb) == ta) return -1;
            return 0;
        }

        //Ventaja total de un elemento frente a una lista de criaturas
        private static int MatchupValue(string team_id, List<Card> others)
        {
            int value = 0;
            foreach (Card o in others)
            {
                string to = o.GetTeamId();
                if (Beats(team_id) == to) value++;
                if (Beats(to) == team_id) value--;
            }
            return value;
        }
    }
}
