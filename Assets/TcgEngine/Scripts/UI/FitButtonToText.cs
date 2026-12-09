using TMPro;
using UnityEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// Ajusta el ancho de un botón al texto que tenga en ese momento, para que el hueco no cambie
    /// al traducir (por ejemplo "Pasar turno" → "End turn"). El ancho de la escena es el máximo,
    /// el borde izquierdo no se mueve y el texto queda centrado.
    /// Se ejecuta después del traductor para ver ya el texto final.
    /// </summary>
    [DefaultExecutionOrder(32001)]
    public class FitButtonToText : MonoBehaviour
    {
        public TMP_Text label;
        public float padding = 18f;     //Margen a cada lado del texto
        public float min_width = 100f;
        public float text_offset_y = -2f;   //Las mayúsculas quedan algo altas dentro de la línea; se baja un poco

        private RectTransform rect;
        private float full_width;
        private float left_edge;
        private string last_text;

        private void Awake()
        {
            rect = (RectTransform)transform;
            if (label == null)
                label = GetComponentInChildren<TMP_Text>(true);

            full_width = rect.sizeDelta.x;
            left_edge = rect.anchoredPosition.x - full_width * rect.pivot.x;

            //Texto centrado en todo el botón (en la escena iba a la izquierda con un desplazamiento fijo)
            if (label != null)
            {
                RectTransform text_rect = label.rectTransform;
                text_rect.anchorMin = Vector2.zero;
                text_rect.anchorMax = Vector2.one;
                text_rect.offsetMin = new Vector2(0f, text_offset_y);
                text_rect.offsetMax = new Vector2(0f, text_offset_y);
                label.horizontalAlignment = HorizontalAlignmentOptions.Center;
                label.verticalAlignment = VerticalAlignmentOptions.Middle; //En la escena iba arriba, compensado con un desplazamiento
            }
        }

        private void LateUpdate()
        {
            if (label == null || label.text == last_text)
                return;

            last_text = label.text;
            float width = label.GetPreferredValues(last_text).x + padding * 2f;
            width = Mathf.Clamp(width, min_width, full_width);

            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(left_edge + width * rect.pivot.x, rect.anchoredPosition.y);
        }
    }
}
