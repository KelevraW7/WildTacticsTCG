using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    public class EffectLine : MonoBehaviour
    {
        public Image source_icon;
        public Text  title_text;
        public Text  desc_text;

        [Header("Layout (igual que las habilidades: icono + titulo arriba, texto debajo)")]
        public float header_spacing = 10f;      //Separacion entre icono y titulo
        public float desc_spacing = 4f;         //Separacion entre la fila icono+titulo y el texto

        private float timer = 0f;
        private string last_title = null;
        private string last_desc = null;

        void Awake()
        {
            BuildHeader();
        }

        //Originalmente: [icono] [columna: Title / Text]. Lo convertimos en: columna: [icono Title] / Text
        //asi el texto blanco empieza debajo del icono, como en las StatusLine de las habilidades.
        private void BuildHeader()
        {
            if (title_text == null || source_icon == null)
                return;

            Transform column = title_text.transform.parent;
            if (column == null || column == source_icon.transform.parent)
                return; //ya montado

            GameObject header = new GameObject("Header", typeof(RectTransform));
            header.transform.SetParent(column, false);
            header.transform.SetSiblingIndex(0);

            HorizontalLayoutGroup hlg = header.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = header_spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            source_icon.transform.SetParent(header.transform, false);
            title_text.transform.SetParent(header.transform, false);
            source_icon.transform.SetAsFirstSibling();

            //El titulo ocupa el ancho que queda y salta de linea si no cabe
            LayoutElement title_le = title_text.GetComponent<LayoutElement>();
            if (title_le == null)
                title_le = title_text.gameObject.AddComponent<LayoutElement>();
            title_le.flexibleWidth = 1f;

            VerticalLayoutGroup vlg = column.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
                vlg.spacing = desc_spacing;
        }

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
            }
        }

        public void Hide()
        {
            if (timer > 0.05f)
                gameObject.SetActive(false);
        }
    }
}
