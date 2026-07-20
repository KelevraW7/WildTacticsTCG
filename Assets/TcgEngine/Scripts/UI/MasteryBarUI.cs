using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TcgEngine.UI
{
    /// <summary>
    /// Barra de progreso de maestría por criatura.
    /// Muestra un porcentaje simple ("24%") sin exponer los valores raw de XP.
    ///
    /// ── Jerarquía esperada ────────────────────────────────────────────────
    ///  MasteryBar          [MasteryBarUI]
    ///  ├── Rail            [Image — fondo oscuro, stretch full]
    ///  ├── Fill            [Image — type=Filled, fillMethod=Horizontal]
    ///  └── PercentLabel    [TMP_Text — "24%"]
    /// </summary>
    public class MasteryBarUI : MonoBehaviour
    {
        [Header("Refs")]
        public Image    fill_image;
        public TMP_Text percent_label;

        [Header("Animación")]
        [Tooltip("Velocidad de llenado suave (0 = instantáneo).")]
        public float fill_speed = 0.8f;

        private float _target_fill  = 0f;
        private float _current_fill = 0f;

        private void Awake()
        {
            if (fill_image != null)
                fill_image.fillAmount = 0f;
        }

        private void Update()
        {
            if (fill_image != null && !Mathf.Approximately(_current_fill, _target_fill))
            {
                _current_fill = fill_speed <= 0f
                    ? _target_fill
                    : Mathf.MoveTowards(_current_fill, _target_fill, fill_speed * Time.deltaTime);
                fill_image.fillAmount = _current_fill;
            }
        }

        /// <summary>
        /// Refresca la barra con un progreso entre 0 y 1.
        /// Muestra solo el porcentaje redondeado ("24%"), no los valores raw.
        /// </summary>
        public void SetProgress(float progress_0_to_1)
        {
            _target_fill = Mathf.Clamp01(progress_0_to_1);

            if (percent_label != null)
            {
                int pct = Mathf.RoundToInt(_target_fill * 100f);
                percent_label.text = $"{pct}%";
            }
        }

        /// <summary>Oculta la barra (p.ej. cuando no hay criatura seleccionada).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }
    }
}
