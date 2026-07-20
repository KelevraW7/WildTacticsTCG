using System.Collections.Generic;

namespace TcgEngine
{
    public struct ActiveEffect
    {
        public CardData source;
        public string   label;
        public string   tooltip;
    }

    /// <summary>
    /// Central logic for detecting active effects applied to a card by any external source
    /// (active scenario, equipped cards, etc.). Add new cases here when new event/equipment cards
    /// are created — CardPreviewUI and BoardCard pick them up automatically.
    /// </summary>
    public static class ActiveEffectHelper
    {
        public static List<ActiveEffect> GetActiveEffects(Game game, Card card)
        {
            var list = new List<ActiveEffect>();
            if (game == null || card?.CardData == null) return list;

            // ── Scenario effects ──────────────────────────────────────────────────
            string scenario_id = game.active_scenario_id;
            if (!string.IsNullOrEmpty(scenario_id))
            {
                CardData scenario = CardData.Get(scenario_id);
                if (scenario != null)
                    AddScenarioEffect(list, scenario, card);
            }

            // ── Equipment effects ────────────────────────────────────────────────
            foreach (string equip_uid in card.equipped_uids)
            {
                Card equip = game.GetEquipCard(equip_uid);
                if (equip?.CardData != null)
                    AddEquipmentEffect(list, equip.CardData);
            }

            return list;
        }

        private static void AddEquipmentEffect(List<ActiveEffect> list, CardData equipment)
        {
            list.Add(new ActiveEffect
            {
                source  = equipment,
                label   = string.IsNullOrEmpty(equipment.desc) ? equipment.title : equipment.desc,
                tooltip = equipment.title + (string.IsNullOrEmpty(equipment.desc) ? "" : ": " + equipment.desc)
            });
        }

        private static void AddScenarioEffect(List<ActiveEffect> list, CardData scenario, Card card)
        {
            string team = card.CardData?.team?.id?.ToLower();
            if (string.IsNullOrEmpty(team)) return;

            bool applies = false;
            switch (scenario.id)
            {
                case "ev_7": applies = team == "fire";  break;
                case "ev_8": applies = team == "water"; break;
                case "ev_9": applies = team == "plant"; break;
            }

            if (!applies) return;

            list.Add(new ActiveEffect
            {
                source  = scenario,
                label   = "+1 vida/turno",
                tooltip = scenario.title + ": +1 vida a criaturas de " + TeamName(team) + " al inicio de cada turno"
            });
        }

        private static string TeamName(string id)
        {
            switch (id)
            {
                case "fire":  return "fuego";
                case "water": return "agua";
                case "plant": return "planta";
                default:      return id;
            }
        }
    }
}
