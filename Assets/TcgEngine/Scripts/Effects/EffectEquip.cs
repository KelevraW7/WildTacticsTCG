using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    //Effect used by event cards that grant equipment: crea una carta de Equipamiento real
    //y la vincula a la criatura objetivo mediante el flujo normal de EquipCard, para que
    //reutilice el visual ya existente (icono bajo la carta, glow, badge de vida, preview grande al pasar el ratón).

    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/Equip", order = 10)]
    public class EffectEquip : EffectData
    {
        public CardData equipment;

        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster, Card target)
        {
            if (equipment == null || target == null)
                return;

            Player player = logic.GameData.GetPlayer(target.player_id);
            Card equip = logic.SummonCardHand(player, equipment, caster.VariantData);
            logic.EquipCard(target, equip);
        }
    }
}
