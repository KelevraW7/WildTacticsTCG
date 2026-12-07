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
    /// del panel "TIPOS" (TypesPanel), y muestra un boton redondo con el icono por cada elemento disponible.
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

        private const float box_width = 720f;
        private const float box_height = 460f;
        private const float frame_scale = 1.35f;    //Escala a la que se dibujan esquinas y bordes del marco
        private const float icon_size = 130f;

        private static Sprite disc_sprite;          //Circulo blanco generado por codigo (aro, sombra y brillo)
        private Sprite sliced_frame;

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
            SliceFrame(box.GetComponent<Image>());

            //Quitamos lo que es especifico del panel de tipos (lista e icono de la esquina)
            Transform matchups = box.Find("MatchupList");
            if (matchups != null)
                Destroy(matchups.gameObject);
            Transform icon = box.Find("Icon");
            if (icon != null)
                Destroy(icon.gameObject);

            //Titulo en una sola linea y subtitulo, dentro de la cabecera del marco
            title_text = box.Find("Title").GetComponent<TMP_Text>();
            PlaceTop(title_text.rectTransform, -52f, new Vector2(box_width - 150f, 44f));
            title_text.alignment = TextAlignmentOptions.Center;
            title_text.textWrappingMode = TextWrappingModes.NoWrap;
            title_text.enableAutoSizing = true;
            title_text.fontSizeMin = 20f;
            title_text.fontSizeMax = 30f;

            subtitle_text = box.Find("Subtitle").GetComponent<TMP_Text>();
            PlaceTop(subtitle_text.rectTransform, -94f, new Vector2(box_width - 150f, 30f));
            subtitle_text.alignment = TextAlignmentOptions.Center;
            subtitle_text.fontSize = 18f;

            //Boton de cerrar: encajado en el circulo del marco, cancela la seleccion
            Transform close = box.Find("BtnClose");
            if (close != null)
            {
                RectTransform crt = close.GetComponent<RectTransform>();
                crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(56f, 56f);
                crt.anchoredPosition = new Vector2(-24f * frame_scale, -32f * frame_scale);
                Button btn = close.GetComponent<Button>();
                int count = btn.onClick.GetPersistentEventCount();
                for (int i = 0; i < count; i++)
                    btn.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => onCancel?.Invoke());
            }

            //Zona de opciones: debajo de la linea de la cabecera
            GameObject root = new GameObject("Options", typeof(RectTransform));
            root.transform.SetParent(box, false);
            cards_root = root.GetComponent<RectTransform>();
            PlaceTop(cards_root, -145f, new Vector2(box_width - 60f, box_height - 170f));
            cards_root.pivot = new Vector2(0.5f, 1f);
        }

        //Corta el marco en 9 trozos: las esquinas, la cabecera y el circulo de la X
        //mantienen su proporcion y solo se estiran las lineas rectas y el fondo
        private void SliceFrame(Image frame)
        {
            if (frame == null || frame.sprite == null)
                return;

            Texture2D tex = frame.sprite.texture;
            Rect rect = frame.sprite.textureRect;
            float k = rect.width / 477f; //Por si Unity importa la textura a menor tamano
            Vector4 border = new Vector4(20f, 20f, 60f, 96f) * k; //izquierda, abajo, derecha, arriba

            sliced_frame = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f * k / frame_scale, 0, SpriteMeshType.FullRect, border);
            frame.sprite = sliced_frame;
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1f;
            frame.preserveAspect = false;
        }

        private void OnDestroy()
        {
            if (sliced_frame != null)
                Destroy(sliced_frame);
        }

        private static void PlaceTop(RectTransform rt, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = size;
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
            float column = n <= 2 ? 260f : 215f;
            float start = -(n - 1) * column * 0.5f;

            for (int i = 0; i < n; i++)
            {
                TeamData team = options[i].Value;
                string desc = i < descriptions.Count ? descriptions[i] : "";
                int choice_index = options[i].Key;
                cards.Add(BuildOption(team, desc, choice_index, start + i * column, column - 30f));
            }
        }

        private static string SpanishName(TeamData team)
        {
            if (team == null || team.id == null)
                return "";
            switch (team.id.ToLower())
            {
                case "fire": return "FUEGO";
                case "water": return "AGUA";
                case "plant":
                case "forest": return "PLANTA";
                default: return team.title.ToUpper();
            }
        }

        //Columna de una opcion: boton redondo con el icono, nombre y explicacion
        private GameObject BuildOption(TeamData team, string desc, int choice_index, float x, float width)
        {
            Color tint = team != null ? team.color : Color.white;

            GameObject column = new GameObject("Option_" + (team != null ? team.id : choice_index.ToString()), typeof(RectTransform));
            column.transform.SetParent(cards_root, false);
            RectTransform rt = column.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, cards_root.sizeDelta.y);

            Vector2 center = new Vector2(0f, -icon_size * 0.5f - 12f);

            //Detras del boton: brillo del color del elemento (solo al pasar el raton) y sombra
            Image glow = AddDisc(column.transform, "Glow", icon_size + 36f, new Color(tint.r, tint.g, tint.b, 0f), center, 1f);
            AddDisc(column.transform, "Shadow", icon_size + 14f, new Color(0f, 0f, 0f, 0.7f), center + new Vector2(0f, -7f), 1f);

            //Boton: aro dorado (recibe el clic) con el icono del elemento encima
            GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(column.transform, false);
            PlaceTop(go.GetComponent<RectTransform>(), center.y, new Vector2(icon_size + 14f, icon_size + 14f));

            Image ring = go.GetComponent<Image>();
            ring.sprite = GetDisc();
            ring.color = new Color(0.72f, 0.56f, 0.28f, 1f);

            Image face = AddDisc(go.transform, "Icon", icon_size, Color.white, Vector2.zero, 0.5f);
            face.sprite = team != null && team.icon != null ? team.icon : GetDisc();
            face.preserveAspect = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => onChoose?.Invoke(choice_index));

            ElementOptionHover hover = go.AddComponent<ElementOptionHover>();
            hover.glow = glow;

            //Nombre del elemento (misma tipografia que el titulo)
            TMP_Text name_txt = BuildText(column.transform, "Name", title_text, SpanishName(team), 28f, Color.Lerp(tint, Color.white, 0.35f));
            PlaceTop(name_txt.rectTransform, -icon_size - 56f, new Vector2(width, 40f));

            //Explicacion (misma tipografia que el subtitulo)
            TMP_Text desc_txt = BuildText(column.transform, "Desc", subtitle_text, desc, 16f, new Color(0.85f, 0.85f, 0.85f, 1f));
            PlaceTop(desc_txt.rectTransform, -icon_size - 112f, new Vector2(width, 60f));
            desc_txt.alignment = TextAlignmentOptions.Top;

            return column;
        }

        //anchor_y: 1 = pos relativa al borde superior del padre, 0.5 = a su centro
        private static Image AddDisc(Transform parent, string name, float size, Color color, Vector2 pos, float anchor_y)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, anchor_y);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.GetComponent<Image>();
            img.sprite = GetDisc();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Sprite GetDisc()
        {
            if (disc_sprite != null)
                return disc_sprite;

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((radius - dist) / 1.5f));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            disc_sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return disc_sprite;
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

    /// <summary>Zoom y brillo del color del elemento al pasar el raton por un boton.</summary>
    public class ElementOptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image glow;

        private bool over;

        private void OnEnable()
        {
            over = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float t = 12f * Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (over ? 1.08f : 1f), t);

            if (glow != null)
            {
                Color c = glow.color;
                c.a = Mathf.Lerp(c.a, over ? 0.55f : 0f, t);
                glow.color = c;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            over = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            over = false;
        }
    }
}
