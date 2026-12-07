using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TcgEngine.Gameplay;

namespace TcgEngine
{
    /// <summary>
    /// Golpe del destino (ev_16): tira un dado y suma el resultado al dano del proximo ataque del jugador.
    /// </summary>

    [CreateAssetMenu(fileName = "effect", menuName = "TcgEngine/Effect/DestinyRoll", order = 10)]
    public class EffectDestinyRoll : EffectData
    {
        public int dice = 6;

        //Sin objetivo (AbilityTarget.None): GameLogic no resuelve habilidades que apuntan a un jugador
        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster)
        {
            Player player = logic.GameData.GetPlayer(caster.player_id);
            player.next_attack_bonus += logic.RollRandomValue(dice);
        }
    }
}
