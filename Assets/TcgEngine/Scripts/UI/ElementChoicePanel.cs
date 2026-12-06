using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace TcgEngine.UI
{
    /// <summary>
    /// Modal visual para elegir un elemento (Trasmutacion elemental).
    /// Se construye en tiempo de ejecucion clonando el marco, la tipografia y el boton de cerrar
    /// del panel "TIPOS" (TypesPanel), y muestra una tarjeta grande con el icono por cada elemento disponible.
    /// No requiere tocar la escena: lo crea ChoiceSelector cuando las opciones son EffectChangeTeam.
    /// </summary>

    public class ElementChoicePanel : MonoBehaviour
    {
        public UnityAction<int> onChoose;   //Indice original en ability.chain_abilities
        public UnityAction onCancel;

        private RectTransform box;
        private TMP_Text title_text;
        private TMP_Text subtitle_text;
        private RectTransform cards_root;
        private readonly List<GameObject> cards = new List<GameObject>();

        private const float box_width = 650f;
        private const float box_height = 560f;

        //Busca el panel TIPOS de la escena (aunque este oculto) para copiar su estilo
        private static Transform FindTypesBox()
        {
            foreach (UIPanel panel in Resources.FindObjectsOfTypeAll<UIPanel>())
            {
                if (panel.name == "TypesPanel" && panel.gameObject.scene.IsValid())
                    return panel.transform.Find("Box");
            }
            return null;
        }

        public static ElementChoicePanel Create(Transform parent)
        {
            Transform source = FindTypesBox();
            if (source == null)
                return null;

            GameObject go = new GameObject("ElementChoicePanel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            ElementChoicePanel panel = go.AddComponent<ElementChoicePanel>();
            panel.Build(source);
            go.SetActive(false);
            return panel;
        }

        private void Build(Transform source)
        {
            //Fondo oscuro a pantalla completa (como el Overlay del panel TIPOS)
            GameObject overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(transform, false);
            RectTransform ort = overlay.GetComponent<RectTransform>();
            ort.anchorMin = Vector2.zero;
            ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

            //Clon del marco del panel TIPOS
            GameObject clone = Instantiate(source.gameObject, transform, false);
            clone.name = "Box";
            box = clone.GetComponent<RectTransform>();
            box.sizeDelta = new Vector2(box_width, box_height);

            //Quitamos lo que es especifico del panel de tipos
            Transform matchups = box.Find("MatchupList");
            if (matchups != null)
                Destroy(matchups.gameObject);

            //Icono decorativo, titulo y subtitulo: se reutilizan tal cual
            Transform icon = box.Find("Icon");
            if (icon != null)
                icon.GetComponent<RectTransform>().anchoredPosition = new Vector2(-250f, box_height * 0.5f - 65f);

            title_text = box.Find("Title").GetComponent<TMP_Text>();
            subtitle_text = box.Find("Subtitle").GetComponent<TMP_Text>();
            RectTransform srt = subtitle_text.rectTransform;
            srt.anchoredPosition = new Vector2(0f, -102f);
            srt.sizeDelta = new Vector2(560f, 40f);
            subtitle_text.alignment = TextAlignmentOptions.Center;
            RectTransform trt = title_text.rectTransform;
            trt.anchoredPosition = new Vector2(0f, -55f);
            trt.sizeDelta = new Vector2(420f, 50f);
            title_text.alignment = TextAlignmentOptions.Center;

            //Boton de cerrar: mismo aspecto, pero cancela la seleccion
            Transform close = box.Find("BtnClose");
            if (close != null)
            {
                close.GetComponent<RectTransform>().anchoredPosition = new Vector2(292f, box_height * 0.5f - 44f);
                Button btn = close.GetComponent<Button>();
                int count = btn.onClick.GetPersistentEventCount();
                for (int i = 0; i < count; i++)
                    btn.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => onCancel?.Invoke());
            }

            //Zona de tarjetas
            GameObject root = new GameObject("Cards", typeof(RectTransform));
            root.transform.SetParent(box, false);
            cards_root = root.GetComponent<RectTransform>();
            cards_root.anchorMin = new Vector2(0.5f, 0.5f);
            cards_root.anchorMax = new Vector2(0.5f, 0.5f);
            cards_root.anchoredPosition = new Vector2(0f, -40f);
            cards_root.sizeDelta = new Vector2(560f, 380f);
        }

        /// <summary>
        /// options: pares (indice original, elemento) de las opciones a mostrar.
        /// </summary>
        public void Setup(string card_title, string target_name, List<KeyValuePair<int, TeamData>> options, List<string> descriptions)
        {
            title_text.text = card_title.ToUpper();
            subtitle_text.text = string.IsNullOrEmpty(target_name)
                ? "Elige el nuevo tipo"
                : "Elige el nuevo tipo de " + target_name;

            foreach (GameObject c in cards)
                Destroy(c);
            cards.Clear();

            int n = options.Count;
            float card_w = n <= 2 ? 250f : 170f;
            float card_h = 360f;
            float spacing = 24f;
            float total = n * card_w + (n - 1) * spacing;
            float start = -total * 0.5f + card_w * 0.5f;

            for (int i = 0; i < n; i++)
            {
                TeamData team = options[i].Value;
                string desc = i < descriptions.Count ? descriptions[i] : "";
                int choice_index = options[i].Key;
                cards.Add(BuildCard(team, desc, choice_index, new Vector2(start + i * (card_w + spacing), 0f), new Vector2(card_w, card_h)));
            }
        }

        private GameObject BuildCard(TeamData team, string desc, int choice_index, Vector2 pos, Vector2 size)
        {
            Color tint = team != null ? team.color : Color.white;

            GameObject go = new GameObject("Option_" + (team != null ? team.id : choice_index.ToString()), typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(cards_root, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image bg = go.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.35f);

            Button button = go.GetComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(tint.r * 0.6f + 0.4f, tint.g * 0.6f + 0.4f, tint.b * 0.6f + 0.4f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => onChoose?.Invoke(choice_index));

            go.AddComponent<ElementOptionHover>();

            //Borde del color del elemento
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(tint.r, tint.g, tint.b, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            //Icono grande
            GameObject icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(go.transform, false);
            RectTransform irt = icon.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1f);
            float isize = Mathf.Min(size.x - 40f, 170f);
            irt.sizeDelta = new Vector2(isize, isize);
            irt.anchoredPosition = new Vector2(0f, -30f - isize * 0.5f);
            Image iimg = icon.GetComponent<Image>();
            iimg.sprite = team != null ? team.icon : null;
            iimg.preserveAspect = true;
            iimg.raycastTarget = false;
            iimg.enabled = iimg.sprite != null;

            //Nombre del elemento (misma tipografia que el titulo del panel TIPOS)
            TMP_Text name_txt = BuildText(go.transform, "Name", title_text, team != null ? team.title.ToUpper() : "", 30f, tint);
            RectTransform nrt = name_txt.rectTransform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.sizeDelta = new Vector2(size.x - 20f, 44f);
            nrt.anchoredPosition = new Vector2(0f, -30f - isize - 36f);

            //Descripcion (misma tipografia que el subtitulo)
            TMP_Text desc_txt = BuildText(go.transform, "Desc", subtitle_text, desc, 15f, Color.white);
            RectTransform drt = desc_txt.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1f);
            drt.sizeDelta = new Vector2(size.x - 30f, 70f);
            drt.anchoredPosition = new Vector2(0f, -30f - isize - 90f);
            desc_txt.alignment = TextAlignmentOptions.Top;

            return go;
        }

        private static TMP_Text BuildText(Transform parent, string name, TMP_Text style, string text, float size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
            t.font = style.font;
            t.fontSharedMaterial = style.fontSharedMaterial;
            t.fontStyle = style.fontStyle;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }
    }

    /// <summary>Pequeño efecto de zoom al pasar el raton por una opcion.</summary>
    public class ElementOptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Vector3 target_scale = Vector3.one;

        private void OnEnable()
        {
            transform.localScale = Vector3.one;
            target_scale = Vector3.one;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, target_scale, 12f * Time.unscaledDeltaTime);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            target_scale = Vector3.one * 1.06f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            target_scale = Vector3.one;
        }
    }
}
