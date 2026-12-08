using UnityEngine;

namespace TcgEngine
{
    /// <summary>
    /// Utilidad estática del sistema de maestrías.
    /// Tiers I-IV: 6 niveles cada uno (5 nodos de progreso + 1 nivel "tier completo").
    /// Master: estado independiente, sin niveles ni nodos.
    ///
    /// Nivel 0  → sin maestría (MasteryTier.None)
    /// Nivel 1-6  → Tier I   (nodes 0/5 … 5/5)
    /// Nivel 7-12 → Tier II
    /// Nivel 13-18→ Tier III
    /// Nivel 19-24→ Tier IV
    /// Nivel > 24 → Master
    /// </summary>
    public static class MasterySystem
    {
        public enum MasteryTier { None, I, II, III, IV, Master }

        public const int LEVELS_PER_TIER = 6;
        public const int NODES_PER_TIER  = 5;
        public const int MAX_LEVEL       = 24;

        //Premio de skin de cada tier, en orden (I-IV)
        public static readonly string[] SKIN_NAMES = { "Apex", "Crystal", "Exo", "Ancient" };

        public static MasteryTier GetTier(int level)
        {
            if (level <= 0)  return MasteryTier.None;
            if (level > MAX_LEVEL) return MasteryTier.Master;
            return (MasteryTier)(((level - 1) / LEVELS_PER_TIER) + 1);
        }

        /// <summary>
        /// Devuelve cuántos nodos deben estar activos (0-5) para un nivel dado.
        /// Nivel 0 o None → 0. Master → 0 (sin nodos).
        /// </summary>
        public static int GetNodesActive(int level)
        {
            if (level <= 0 || level > MAX_LEVEL) return 0;
            return (level - 1) % LEVELS_PER_TIER;
        }

        /// <summary>
        /// True si el nivel tiene recompensa que reclamar: los 5 nodos de cada tier y el Master.
        /// Los niveles de entrada a un tier (1, 7, 13, 19) no tienen fila en el panel.
        /// </summary>
        public static bool HasRewardAt(int level)
        {
            return GetNodesActive(level) > 0 || level == MAX_LEVEL + 1;
        }

        /// <summary>El último nivel de cada tier I-IV (6, 12, 18, 24) premia con una skin.</summary>
        public static bool IsSkinLevel(int level)
        {
            return level > 0 && level <= MAX_LEVEL && level % LEVELS_PER_TIER == 0;
        }

        //Las skins usan otra clave: lo reclamado en pruebas, antes de existir la skin, no cuenta
        public static string GetClaimKey(string card_id, int level)
        {
            string prefix = IsSkinLevel(level) ? "mastery_skin_" : "mastery_";
            return prefix + card_id + "_" + level;
        }

        /// <summary>False si el premio es una skin que esa criatura todavía no tiene dibujada.</summary>
        public static bool IsRewardAvailable(CardData card, int level)
        {
            return !IsSkinLevel(level) || (card != null && card.GetMasterySkin(level) != null);
        }

        /// <summary>Recompensa de un nivel ya alcanzado que se puede reclamar ahora mismo.</summary>
        public static bool HasPendingReward(UserData udata, CardData card, int level)
        {
            return HasRewardAt(level) && IsRewardAvailable(card, level)
                && !udata.HasReward(GetClaimKey(card.id, level));
        }

        public static string GetRomanNumeral(MasteryTier tier)
        {
            switch (tier)
            {
                case MasteryTier.I:   return "I";
                case MasteryTier.II:  return "II";
                case MasteryTier.III: return "III";
                case MasteryTier.IV:  return "IV";
                default:              return "";
            }
        }

        /// <summary>Color de referencia por tier (para tintado de sprites en código).</summary>
        public static Color GetTierColor(MasteryTier tier)
        {
            switch (tier)
            {
                case MasteryTier.I:      return new Color(0.78f, 0.78f, 0.78f); // gris
                case MasteryTier.II:     return new Color(0.35f, 0.80f, 0.35f); // verde
                case MasteryTier.III:    return new Color(0.30f, 0.55f, 1.00f); // azul
                case MasteryTier.IV:     return new Color(0.65f, 0.25f, 1.00f); // morado
                case MasteryTier.Master: return new Color(1.00f, 0.82f, 0.20f); // dorado
                default:                 return Color.clear;
            }
        }

        /// <summary>Índice de array 0-3 para tiers I-IV. Devuelve -1 si None o Master.</summary>
        public static int GetTierIndex(MasteryTier tier)
        {
            int t = (int)tier;
            return (t >= 1 && t <= 4) ? t - 1 : -1;
        }
    }
}
