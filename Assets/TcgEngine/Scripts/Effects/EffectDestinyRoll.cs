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

        [Header("Pop-up de la tirada")]
        public Texture2D dice_sheet;    //Lamina con las 6 caras (3 columnas x 2 filas)
        public Sprite glow;             //Destello detras del dado al pararse
        public Sprite popup_frame;      //Marco del pop-up, sin el circulo de la X

        //Sin objetivo (AbilityTarget.None): GameLogic no resuelve habilidades que apuntan a un jugador
        public override void DoEffect(GameLogic logic, AbilityData ability, Card caster)
        {
            Player player = logic.GameData.GetPlayer(caster.player_id);
            player.next_attack_bonus += logic.RollRandomValue(dice);
            logic.ResolveQueue.SetDelay(2.2f); //Para que el rival no ataque antes de que se vea el resultado
        }
    }
}
