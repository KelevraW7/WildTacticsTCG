using System.Collections;
using UnityEngine;

namespace TcgEngine.Client
{
    /// <summary>
    /// Gestiona el fondo del tablero según el escenario activo.
    /// Cuando cambia el escenario hace crossfade: fade-out → swap sprite → fade-in.
    ///
    /// Setup en Unity:
    ///   1. Crea un GameObject hijo de Scene llamado "ScenarioBG" con SpriteRenderer.
    ///      - Sprite: vacío. Order in Layer: 0 (BG usa -1, así queda encima).
    ///      - Color inicial: (1,1,1,0) — transparente.
    ///   2. Añade este script a cualquier GameObject en escena (ej. Managers).
    ///   3. Asigna el SpriteRenderer de ScenarioBG al campo scenario_layer.
    /// </summary>
    public class BoardBackground : MonoBehaviour
    {
        [Tooltip("SpriteRenderer donde se pintará el arte de fondo del escenario.")]
        public SpriteRenderer scenario_layer;

        [Header("Transición")]
        public float fade_out_duration = 0.6f;
        public float fade_in_duration  = 1.0f;

        // ── Estado interno ─────────────────────────────────────────────────────────
        private string current_scenario_id = "";
        private bool   crossfading         = false;

        private static BoardBackground _instance;
        public  static BoardBackground Get() => _instance;

        // ─────────────────────────────────────────────────────────────────────────

        void Awake()
        {
            _instance = this;
        }

        void Start()
        {
            if (scenario_layer != null)
                scenario_layer.color = new Color(1, 1, 1, 0);
        }

        void Update()
        {
            if (!GameClient.Get().IsReady()) return;
            if (crossfading) return;

            CardData scenario = GameClient.Get().GetGameData()?.GetScenarioData();
            string new_id = scenario != null ? scenario.id : "";

            if (new_id != current_scenario_id)
            {
                current_scenario_id = new_id;
                StartCoroutine(CrossfadeScenario(scenario));
            }
        }

        private IEnumerator CrossfadeScenario(CardData scenario)
        {
            crossfading = true;

            // ── Fase 1: fade-out del fondo actual ─────────────────────────────────
            float start_alpha = scenario_layer != null ? scenario_layer.color.a : 0f;
            if (start_alpha > 0.01f)
            {
                float elapsed = 0f;
                while (elapsed < fade_out_duration)
                {
                    elapsed += Time.deltaTime;
                    SetAlpha(Mathf.Lerp(start_alpha, 0f, elapsed / fade_out_duration));
                    yield return null;
                }
                SetAlpha(0f);
            }

            // ── Fase 2: swap de sprite ─────────────────────────────────────────────
            if (scenario_layer != null)
            {
                scenario_layer.sprite = scenario?.scenario_background;
                SetAlpha(0f);
            }

            if (scenario == null || scenario.scenario_background == null)
            {
                crossfading = false;
                yield break;
            }

            // ── Fase 3: fade-in del nuevo fondo ───────────────────────────────────
            float elapsed2 = 0f;
            while (elapsed2 < fade_in_duration)
            {
                elapsed2 += Time.deltaTime;
                SetAlpha(Mathf.Lerp(0f, 1f, elapsed2 / fade_in_duration));
                yield return null;
            }
            SetAlpha(1f);

            crossfading = false;
        }

        private void SetAlpha(float a)
        {
            if (scenario_layer == null) return;
            Color c = scenario_layer.color;
            c.a = a;
            scenario_layer.color = c;
        }
    }
}
