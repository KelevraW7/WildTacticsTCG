using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    /// <summary>
    /// Impacto devastador (ev_3): efecto de un equipo de un solo uso.
    ///   revert = false (OnBeforeAttack): duplica el ataque del portador. El extra se guarda en el propio equipo (caster.attack).
    ///   revert = true  (OnAfterAttack):  devuelve el ataque del portador a su valor y consume (descarta) el equipo.
    /// </summary>

    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/DoubleAttack", order = 10)]
    public class EffectDoubleAttack : EffectData
    {
        public bool revert = false;

        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster, Card target)
        {
            if (!revert)
            {
                if (caster.attack == 0)
                {
                    int bonus = target.GetAttack();
                    caster.attack = bonus;
                    target.attack += bonus;
                }
            }
            else
            {
                target.attack = Mathf.Max(target.attack - caster.attack, 0);
                caster.attack = 0;
                logic.DiscardCard(caster);
            }
        }
    }
}
