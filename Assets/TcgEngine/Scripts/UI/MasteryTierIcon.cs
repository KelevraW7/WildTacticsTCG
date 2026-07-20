using UnityEngine;
using UnityEngine.UI;
using TcgEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// Icono simple de rombo para BoardCard.
    /// Siempre muestra algún rombo en criaturas reveladas (Tier I si no hay maestría).
    /// La visibilidad (boca arriba/abajo) la controla BoardCard externamente.
    /// </summary>
    public class MasteryTierIcon : MonoBehaviour
    {
        public Image icon;

        [Tooltip("Índice 0=Tier I, 1=II, 2=III, 3=IV")]
        public Sprite[] tier_sprites = new Sprite[4];
        public Sprite   master_sprite;

        private void Awake()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Actualiza el sprite según el nivel. Tier None → muestra Tier I.
        /// No modifica SetActive — eso lo gestiona BoardCard.
        /// </summary>
        public void SetMastery(int level)
        {
            if (icon == null) return;

            MasterySystem.MasteryTier tier = MasterySystem.GetTier(level);

            if (tier == MasterySystem.MasteryTier.Master)
            {
                if (master_sprite != null) icon.sprite = master_sprite;
                return;
            }

            // None → Tier I por defecto
            int idx = (tier == MasterySystem.MasteryTier.None) ? 0 : MasterySystem.GetTierIndex(tier);
            if (idx >= 0 && idx < tier_sprites.Length && tier_sprites[idx] != null)
                icon.sprite = tier_sprites[idx];
        }
    }
}
