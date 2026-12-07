using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    /// <summary>
    /// Impacto devastador (ev_3): efecto de un equipo de un solo uso.
    ///   revert = false (OnBeforeAttack): arma el equipo (marca caster.attack = 1). GameLogic duplica entonces el dano final del ataque.
    ///   revert = true  (OnAfterAttack):  desarma y consume (descarta) el equipo.
    /// </summary>

    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/DoubleAttack", order = 10)]
    public class EffectDoubleAttack : EffectData
    {
        public bool revert = false;

        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster, Card target)
        {
            if (!revert)
            {
                caster.attack = 1;
            }
            else
            {
                caster.attack = 0;
                logic.DiscardCard(caster);
            }
        }
    }
}
