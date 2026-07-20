using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/DestroyEquip", order = 10)]
    public class EffectDestroyEquip : EffectData
    {
        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster, Card target)
        {
            if (target.CardData.IsEquipment())
            {
                logic.DiscardCard(target);
            }
            else
            {
                // Destruye todos los items equipados en el objetivo (copia de la lista porque
                // DiscardCard() elimina el uid de target.equipped_uids mientras se itera).
                List<string> equip_uids = new List<string>(target.equipped_uids);
                foreach (string equip_uid in equip_uids)
                {
                    Card etarget = logic.GameData.GetCard(equip_uid);
                    logic.DiscardCard(etarget);
                }
            }
        }

    }
}