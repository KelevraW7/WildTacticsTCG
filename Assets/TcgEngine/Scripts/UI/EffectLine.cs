using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    public class EffectLine : MonoBehaviour
    {
        public Image source_icon;
        public Text  title_text;
        public Text  desc_text;

        [Header("Separacion Title / Desc")]
        public float spacing_one_line = 4f;     //Titulo de 1 linea
        public float spacing_multi_line = 20f;  //Titulo que salta a 2 o mas lineas

        private float timer = 0f;
        private string last_title = null;
        private string last_desc = null;

        void Start()
        {
            gameObject.SetActive(false);
        }

        void Update()
        {
            timer += Time.deltaTime;
        }

        public void SetLine(ActiveEffect effect)
        {
            if (source_icon != null)
            {
                source_icon.sprite         = effect.source?.art_full;
                source_icon.enabled        = effect.source?.art_full != null;
                source_icon.preserveAspect = true;
            }
            string new_title = effect.source?.title ?? "";
            string new_desc = effect.label;
            bool changed = !gameObject.activeSelf || new_title != last_title || new_desc != last_desc;

            if (title_text != null)
                title_text.text = new_title;
            if (desc_text != null)
                desc_text.text = new_desc;

            gameObject.SetActive(true);
            timer = 0f;

            //Un titulo largo salta a 2 lineas: forzamos recalcular el layout para que Desc no se quede pegado/solapado al Title
            if (changed)
            {
                last_title = new_title;
                last_desc = new_desc;
                RectTransform layout_root = transform.parent as RectTransform;
                RectTransform root = layout_root != null ? layout_root : (RectTransform)transform;
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);

                //Mas separacion si el titulo ocupa 2 lineas (primero medimos, luego ajustamos y recalculamos)
                if (title_text != null && title_text.transform.parent != null)
                {
                    VerticalLayoutGroup column = title_text.transform.parent.GetComponent<VerticalLayoutGroup>();
                    if (column != null)
                    {
                        bool multi_line = title_text.cachedTextGenerator.lineCount > 1;
                        float spacing = multi_line ? spacing_multi_line : spacing_one_line;
                        if (!Mathf.Approximately(column.spacing, spacing))
                        {
                            column.spacing = spacing;
                            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
                        }
                    }
                }
            }
        }

        public void Hide()
        {
            if (timer > 0.05f)
                gameObject.SetActive(false);
        }
    }
}
