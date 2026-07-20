using UnityEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// Controla la aparición/desaparición suave (fade) y un parpadeo sutil en reposo
    /// para un botón opcional como "Pasar turno". Requiere un CanvasGroup en el mismo
    /// GameObject (se añade automáticamente si falta).
    ///
    /// El GameObject debe permanecer activo (SetActive(true)) siempre: la visibilidad
    /// se controla con SetVisible(bool), no con SetActive.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FadePulseButton : MonoBehaviour
    {
        [Header("Fade")]
        public float fade_speed = 6f;   // velocidad de aparición/desaparición

        [Header("Parpadeo (mientras visible)")]
        public float pulse_min = 0.55f; // alpha mínimo del parpadeo
        public float pulse_speed = 1.2f; // ciclos por segundo aprox

        private CanvasGroup canvas_group;
        private bool target_visible;
        private float fade_alpha;
        private float pulse_timer;

        void Awake()
        {
            canvas_group = GetComponent<CanvasGroup>();
            fade_alpha = 0f;
            canvas_group.alpha = 0f;
            canvas_group.interactable = false;
            canvas_group.blocksRaycasts = false;
        }

        public void SetVisible(bool visible)
        {
            target_visible = visible;
        }

        void Update()
        {
            fade_alpha = Mathf.MoveTowards(fade_alpha, target_visible ? 1f : 0f, fade_speed * Time.deltaTime);

            pulse_timer += Time.deltaTime * pulse_speed;
            float pulse = Mathf.Lerp(pulse_min, 1f, (Mathf.Sin(pulse_timer * Mathf.PI * 2f) + 1f) * 0.5f);

            canvas_group.alpha = fade_alpha * pulse;

            // Solo clicable una vez terminó de aparecer, para evitar clics accidentales a mitad de fade.
            bool ready = fade_alpha > 0.95f;
            canvas_group.interactable = ready;
            canvas_group.blocksRaycasts = ready;
        }
    }
}
