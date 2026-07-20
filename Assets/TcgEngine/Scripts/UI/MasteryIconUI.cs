using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TcgEngine.UI
{
    /// <summary>
    /// Icono de maestría modular.
    ///
    /// ── Jerarquía del prefab MasteryIcon ──────────────────────────────────
    ///  MasteryIcon        [MasteryIconUI] [RectTransform — tamaño del badge]
    ///  ├── Badge          [Image] — PNG base del tier (256×295) o Master
    ///  ├── Nodes          [RectTransform vacío — solo contenedor]
    ///  │   ├── Node0      [Image] — glow joya (128×128), posición top
    ///  │   ├── Node1      [Image] — top-right
    ///  │   ├── Node2      [Image] — bottom-right
    ///  │   ├── Node3      [Image] — bottom-left
    ///  │   └── Node4      [Image] — top-left
    ///  └── RomanLabel     [TMP_Text] — centrado sobre el diamante central
    ///
    /// ── Modos de presentación ────────────────────────────────────────────
    ///  • show_roman=false + show_nodes=false  → modo BoardCard (solo badge)
    ///  • show_roman=true  + show_nodes=true   → modo Colección / CardUI mesa
    ///
    /// ── Sprites requeridos ───────────────────────────────────────────────
    ///  tier_badges[0..3]  : badge Tier I–IV (256×295 px, con diamante y nodos vacíos)
    ///  jewel_sprites[0..3]: joya activa por tier (128×128 px con glow)
    ///  master_sprite      : icono Master completo (256×295 px, standalone)
    ///
    /// ── Material TMP para RomanLabel ─────────────────────────────────────
    ///  Crear en Unity: Assets → Create → TextMeshPro → Font Asset
    ///  Luego en el material del TMP:
    ///    • Face Color: blanco/dorado según tier
    ///    • Outline: Width 0.15, Color oscuro
    ///    • Underlay: Type=Normal, Offset X=0.5 Y=-0.5, Dilate=0, Softness=0.5
    ///  Esto da profundidad sin relieve 3D real, integrándose con el grabado del diamante.
    /// </summary>
    public class MasteryIconUI : MonoBehaviour
    {
        [Header("Badge base por tier")]
        [Tooltip("Índice 0=Tier I, 1=II, 2=III, 3=IV. PNG 256x295 con diamante central y 5 nodos vacíos.")]
        public Sprite[] tier_badges = new Sprite[4];

        [Tooltip("Icono Master completo. Standalone, sin nodos ni romano.")]
        public Sprite master_sprite;

        [Header("Joyas activas por tier")]
        [Tooltip("Índice 0=Tier I, 1=II, 2=III, 3=IV. PNG 128x128 con glow.")]
        public Sprite[] jewel_sprites = new Sprite[4];

        [Header("Componentes")]
        public Image      badge_image;
        public Image[]    node_images = new Image[5];
        public TMP_Text   roman_label;

        [Header("Modo de presentación")]
        [Tooltip("false en BoardCard — solo muestra el badge sin número romano.")]
        public bool show_roman = true;

        [Tooltip("false en BoardCard — oculta los nodos de progreso.")]
        public bool show_nodes = true;

        // ── Estado ────────────────────────────────────────────────────────

        private int _current_level = 0;

        // ── API pública ───────────────────────────────────────────────────

        /// <summary>
        /// Actualiza el icono completo según el nivel de maestría.
        /// Llama a este método desde el sistema de colección, CardUI, etc.
        /// </summary>
        public void SetMastery(int level)
        {
            _current_level = level;

            MasterySystem.MasteryTier tier    = MasterySystem.GetTier(level);
            int                       nodes   = MasterySystem.GetNodesActive(level);
            int                       tIdx    = MasterySystem.GetTierIndex(tier);
            bool                      isMaster = (tier == MasterySystem.MasteryTier.Master);
            bool                      isNone   = (tier == MasterySystem.MasteryTier.None);

            // ── Visibilidad del icono completo ────────────────────────────
            gameObject.SetActive(true);
            if (isNone)
            {
                // Sin maestría: muestra badge Tier I vacío (0 nodos, sin romano)
                if (badge_image != null && tier_badges.Length > 0)
                    badge_image.sprite = tier_badges[0];
                foreach (var n in node_images)
                    if (n != null) n.gameObject.SetActive(false);
                if (roman_label != null) roman_label.gameObject.SetActive(false);
                return;
            }

            // ── Badge ─────────────────────────────────────────────────────
            if (badge_image != null)
            {
                if (isMaster)
                    badge_image.sprite = master_sprite;
                else if (tIdx >= 0 && tIdx < tier_badges.Length)
                    badge_image.sprite = tier_badges[tIdx];
            }

            // ── Nodos ─────────────────────────────────────────────────────
            Sprite jewel = (!isMaster && tIdx >= 0 && tIdx < jewel_sprites.Length)
                ? jewel_sprites[tIdx]
                : null;

            for (int i = 0; i < node_images.Length; i++)
            {
                if (node_images[i] == null) continue;

                bool active = !isMaster && show_nodes && (i < nodes);
                node_images[i].gameObject.SetActive(active);
                if (active && jewel != null)
                    node_images[i].sprite = jewel;
            }

            // ── Romano ────────────────────────────────────────────────────
            if (roman_label != null)
            {
                bool showText = show_roman && !isMaster;
                roman_label.gameObject.SetActive(showText);
                if (showText)
                    roman_label.text = MasterySystem.GetRomanNumeral(tier);
            }
        }

        public int GetLevel() => _current_level;
    }
}
