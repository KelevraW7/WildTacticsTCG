using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    /// <summary>
    /// Cambia de forma permanente el elemento (team) de una carta durante la partida.
    /// Las criaturas doradas no se pueden transmutar.
    /// </summary>

    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/ChangeTeam", order = 10)]
    public class EffectChangeTeam : EffectData
    {
        public TeamData new_team;

        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster, Card target)
        {
            if (new_team == null || target == null)
                return;

            TeamData current = target.GetTeam();
            if (current != null && current.id == "gold")
                return; //Las doradas no se transmutan

            target.team_override = new_team.id;
        }
    }
}
