using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.FX;

namespace TcgEngine.UI
{
    /// <summary>
    /// Pop-up de la tirada de dado (Golpe del destino).
    /// Se construye en tiempo de ejecucion clonando el marco y las tipografias del panel "TIPOS" (TypesPanel).
    /// El dado rueda, se para en el resultado, muestra el "+N" y el pop-up se cierra solo.
    /// Las 6 caras salen de una lamina de 3 columnas x 2 filas (asignada en el efecto ev_16_tirar_dado).
    /// </summary>

    public class DiceRollUI : MonoBehaviour
    {
        private const float fade_in_time = 0.15f;
        private const float roll_time = 1.3f;
        private const float hold_time = 1.8f;
        private const float fade_out_time = 0.3f;

        private const float box_width = 650f;
        private const float box_height = 640f;
        private const float die_y = 12f;

        public static bool IsRolling { get; private set; }

        private static DiceRollUI current;
        private static Sprite[] faces;

        private CanvasGroup group;
        private RectTransform die;
        private Image die_image;
        private Image glow_image;
        private TMP_Text subtitle_text;
        private TMP_Text result_text;
        private TMP_Text caption_text;

        public static void Show(int value, bool mine)
        {
            if (current != null)
                Destroy(current.gameObject);

            EffectDestinyRoll art = Resources.Load<EffectDestinyRoll>("Effects/ev_16_tirar_dado");
            Transform types_box = FindTypesBox(out Transform canvas);
            if (art == null || art.dice_sheet == null || types_box == null)
            {
                Debug.LogWarning("[DiceRollUI] Falta la lamina de dados o el panel TypesPanel en la escena");
                return;
            }

            if (faces == null || faces[0] == null)
                faces = SliceSheet(art.dice_sheet);

            GameObject obj = new GameObject("DiceRollPopup", typeof(RectTransform), typeof(CanvasGroup));
            obj.transform.SetParent(canvas, false);
            obj.transform.SetAsLastSibling();
            Stretch(obj.GetComponent<RectTransform>());

            current = obj.AddComponent<DiceRollUI>();
            current.Build(types_box, art.popup_frame, art.glow);
            current.StartCoroutine(current.Run(Mathf.Clamp(value, 1, 6), mine));
        }

        //Busca el panel TIPOS de la escena (aunque este oculto) para copiar su estilo
        internal static Transform FindTypesBox(out Transform canvas)
        {
            foreach (UIPanel panel in Resources.FindObjectsOfTypeAll<UIPanel>())
            {
                if (panel.name == "TypesPanel" && panel.gameObject.scene.IsValid())
                {
                    canvas = panel.transform.parent;
                    return panel.transform.Find("Box");
                }
            }
            canvas = null;
            return null;
        }

        private void Build(Transform source, Sprite frame, Sprite glow)
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;

            //Fondo oscuro a pantalla completa (tambien bloquea los clics mientras se ve la tirada)
            GameObject overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(transform, false);
            Stretch(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

            //Clon del marco del panel TIPOS, sin lo especifico de ese panel
            GameObject clone = Instantiate(source.gameObject, transform, false);
            clone.name = "Box";
            RectTransform box = clone.GetComponent<RectTransform>();
            box.sizeDelta = new Vector2(box_width, box_height);
            if (frame != null)
                clone.GetComponent<Image>().sprite = frame; //Marco sin boton de cerrar
            foreach (string child in new string[] { "MatchupList", "BtnClose", "Icon" })
            {
                Transform t = box.Find(child);
                if (t != null)
                    Destroy(t.gameObject);
            }

            TMP_Text title_text = box.Find("Title").GetComponent<TMP_Text>();
            title_text.text = "GOLPE DEL DESTINO";
            title_text.alignment = TextAlignmentOptions.Center;
            title_text.rectTransform.anchoredPosition = new Vector2(0f, -55f);
            title_text.rectTransform.sizeDelta = new Vector2(560f, 50f);

            subtitle_text = box.Find("Subtitle").GetComponent<TMP_Text>();
            subtitle_text.alignment = TextAlignmentOptions.Center;
            subtitle_text.fontSize = 20f;
            subtitle_text.rectTransform.anchoredPosition = new Vector2(0f, -102f);
            subtitle_text.rectTransform.sizeDelta = new Vector2(560f, 40f);

            glow_image = BuildImage(box, "Glow", glow, new Vector2(540f, 540f), die_y);
            glow_image.enabled = glow != null;
            glow_image.color = new Color(1f, 1f, 1f, 0f);

            die_image = BuildImage(box, "Die", faces[0], new Vector2(280f, 336f), die_y);
            die = die_image.rectTransform;

            result_text = BuildText(box, "Result", title_text, 84f, new Color(1f, 0.84f, 0.45f), -208f, 100f);
            caption_text = BuildText(box, "Caption", subtitle_text, 26f, Color.white, -274f, 40f);
        }

        private IEnumerator Run(int value, bool mine)
        {
            IsRolling = true;
            subtitle_text.text = mine ? "Tirando el dado..." : "El rival tira el dado...";
            PlaySound(false);

            float t = 0f;
            float next_face = 0f;
            int shown = 0;
            while (t < roll_time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / roll_time);
                float left = 1f - k;
                group.alpha = Mathf.Clamp01(t / fade_in_time);

                if (t >= next_face)
                {
                    shown = (shown + Random.Range(1, 6)) % 6; //siempre una cara distinta a la anterior
                    die_image.sprite = faces[shown];
                    next_face = t + Mathf.Lerp(0.07f, 0.22f, k); //va frenando
                }

                die.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 22f) * 28f * left);
                die.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4f)) * left);
                die.anchoredPosition = new Vector2(0f, die_y + 55f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * left); //botes
                yield return null;
            }

            die_image.sprite = faces[value - 1];
            die.localRotation = Quaternion.identity;
            die.anchoredPosition = new Vector2(0f, die_y);
            group.alpha = 1f;
            subtitle_text.text = mine ? "El destino ha hablado" : "El destino favorece al rival";
            result_text.text = "+" + value;
            caption_text.text = mine ? "a tu próximo ataque" : "al próximo ataque del rival";
            IsRolling = false;
            PlaySound(true);

            t = 0f;
            while (t < hold_time)
            {
                t += Time.unscaledDeltaTime;
                float punch = t < 0.3f ? Mathf.Sin(t / 0.3f * Mathf.PI) : 0f;
                die.localScale = Vector3.one * (1f + 0.18f * punch);
                result_text.rectTransform.localScale = Vector3.one * (1f + 0.35f * punch);

                //Destello al pararse y despues un brillo que late suave
                float flash = Mathf.Clamp01(t / 0.12f);
                float rest = 0.55f + 0.08f * Mathf.Sin(t * 5f);
                glow_image.color = new Color(1f, 1f, 1f, flash * Mathf.Lerp(1f, rest, Mathf.Clamp01((t - 0.12f) / 0.5f)));
                glow_image.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.1f, Mathf.Clamp01(t / 0.4f));
                yield return null;
            }

            t = 0f;
            while (t < fade_out_time)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / fade_out_time);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (current == this)
            {
                current = null;
                IsRolling = false;
            }
        }

        //Recorta las 6 caras (1-3 arriba, 4-6 abajo). Localiza cada dado por su transparencia,
        //asi se puede cambiar el dibujo de la lamina sin tocar el codigo.
        private static Sprite[] SliceSheet(Texture2D sheet)
        {
            int w = sheet.width;
            int h = sheet.height;
            Color32[] pixels = ReadPixels(sheet);

            //Cortes entre dados: la linea mas vacia cerca de cada tercio (columnas) y de la mitad (filas)
            int[] cols = { 0, EmptiestLine(pixels, w, h, w / 3, true), EmptiestLine(pixels, w, h, w * 2 / 3, true), w };
            int mid = EmptiestLine(pixels, w, h, h / 2, false);

            RectInt[] bounds = new RectInt[6];
            int face_w = 1;
            int face_h = 1;
            for (int i = 0; i < 6; i++)
            {
                //Unity cuenta la Y desde abajo: la fila de arriba (1-3) es la mitad alta
                int y_from = i < 3 ? mid : 0;
                int y_to = i < 3 ? h : mid;
                int min_x = w, min_y = h, max_x = -1, max_y = -1;
                for (int y = y_from; y < y_to; y++)
                {
                    for (int x = cols[i % 3]; x < cols[i % 3 + 1]; x++)
                    {
                        if (pixels[y * w + x].a <= 128)
                            continue;
                        min_x = Mathf.Min(min_x, x);
                        max_x = Mathf.Max(max_x, x);
                        min_y = Mathf.Min(min_y, y);
                        max_y = Mathf.Max(max_y, y);
                    }
                }
                if (max_x < 0)
                {
                    min_x = cols[i % 3]; max_x = cols[i % 3 + 1] - 1;
                    min_y = y_from; max_y = y_to - 1;
                }
                bounds[i] = new RectInt(min_x, min_y, max_x - min_x + 1, max_y - min_y + 1);
                face_w = Mathf.Max(face_w, bounds[i].width);
                face_h = Mathf.Max(face_h, bounds[i].height);
            }

            //Todas las caras con el mismo tamano para que el dado no cambie de escala al rodar
            Sprite[] result = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Clamp(bounds[i].center.x - face_w * 0.5f, 0f, w - face_w);
                float y = Mathf.Clamp(bounds[i].center.y - face_h * 0.5f, 0f, h - face_h);
                Rect rect = new Rect(x, y, face_w, face_h);
                result[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            return result;
        }

        //Copia los pixeles de la textura aunque no tenga activado Read/Write
        private static Color32[] ReadPixels(Texture2D source)
        {
            RenderTexture temp = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, temp);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = temp;
            Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temp);
            Color32[] pixels = copy.GetPixels32();
            Destroy(copy);
            return pixels;
        }

        //Columna (o fila) con menos pixeles visibles alrededor de la posicion esperada
        private static int EmptiestLine(Color32[] pixels, int w, int h, int expected, bool vertical)
        {
            int length = vertical ? h : w;
            int size = vertical ? w : h;
            int margin = size / 16;
            int best = expected;
            int best_count = int.MaxValue;
            for (int line = expected - margin; line <= expected + margin; line++)
            {
                int count = 0;
                for (int k = 0; k < length; k++)
                {
                    if (pixels[vertical ? k * w + line : line * w + k].a > 128)
                        count++;
                }
                bool closer = count == best_count && Mathf.Abs(line - expected) < Mathf.Abs(best - expected);
                if (count < best_count || closer)
                {
                    best = line;
                    best_count = count;
                }
            }
            return best;
        }

        //Reutiliza los sonidos del dado del motor
        private void PlaySound(bool end)
        {
            GameObject prefab = AssetData.Get() != null ? AssetData.Get().dice_roll_fx : null;
            DiceRollFX fx = prefab != null ? prefab.GetComponent<DiceRollFX>() : null;
            if (fx != null && AudioTool.Get() != null)
                AudioTool.Get().PlaySFX("dice", end ? fx.end_audio : fx.start_audio);
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static Image BuildImage(Transform parent, string name, Sprite sprite, Vector2 size, float y)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image img = obj.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            RectTransform rect = img.rectTransform;
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0f, y);
            return img;
        }

        //Texto nuevo con la tipografia de otro texto del panel
        internal static TMP_Text BuildText(Transform parent, string name, TMP_Text style, float size, Color color, float y, float height)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI text = obj.GetComponent<TextMeshProUGUI>();
            text.font = style.font;
            text.fontSharedMaterial = style.fontSharedMaterial;
            text.fontStyle = style.fontStyle;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.text = "";
            text.rectTransform.sizeDelta = new Vector2(560f, height);
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            return text;
        }
    }
}
