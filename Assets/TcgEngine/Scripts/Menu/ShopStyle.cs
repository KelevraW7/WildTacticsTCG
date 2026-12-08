using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// Recursos del kit WildTactics para las pantallas de la tienda que se montan por código.
    /// El asset está en TcgEngine/Resources/ShopStyle.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopStyle", menuName = "TcgEngine/ShopStyle")]
    public class ShopStyle : ScriptableObject
    {
        public Sprite popup_frame;      //Con hueco para el botón de cerrar
        public Sprite panel_frame;      //Sin él
        public Sprite button;
        public Sprite button_hover;
        public Sprite close_button;
        public Sprite close_hover;
        public Sprite coin;
        public Sprite background;
        public Font title_font;
        public Font text_font;

        public static readonly Color Gold = new Color(0.93f, 0.76f, 0.42f);
        public static readonly Color Cream = new Color(0.90f, 0.86f, 0.77f);
        public static readonly Color Warning = new Color(0.92f, 0.45f, 0.38f);
        public static readonly Color Bronze = new Color(0.62f, 0.44f, 0.22f);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.85f);

        private static ShopStyle instance;
        private static Sprite alert_circle;

        public static ShopStyle Get()
        {
            if (instance == null)
                instance = Resources.Load<ShopStyle>("ShopStyle");
            return instance;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.layer = parent.gameObject.layer;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image CreateImage(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite)
        {
            Image image = CreateRect(name, parent, pos, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        public static Text CreateText(string name, Transform parent, Vector2 pos, Vector2 size, Font font, int font_size, Color color, FontStyle font_style = FontStyle.Normal)
        {
            Text text = CreateRect(name, parent, pos, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = font_size;
            text.fontStyle = font_style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Botón del kit. Con sliced = true se puede usar en tamaños pequeños sin deformar el borde.
        /// </summary>
        public Button CreateButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, int font_size, bool sliced = false)
        {
            Image image = CreateImage(name, parent, pos, size, sliced ? Slice(button) : button);
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;

            Button btn = image.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = new SpriteState();
            state.highlightedSprite = sliced ? Slice(button_hover) : button_hover;
            state.pressedSprite = state.highlightedSprite;
            btn.spriteState = state;

            Text text = CreateText("Text", image.transform, Vector2.zero, size, title_font, font_size, Cream, FontStyle.Bold);
            text.text = label;
            return btn;
        }

        // ── Vestir elementos que ya están en la escena, sin cambiar lo que hacen ──

        public void SkinButton(Transform obj, Vector2 size, string label, int font_size)
        {
            if (obj == null)
                return;

            foreach (Transform child in obj)
                child.gameObject.SetActive(false); //Texto antiguo

            obj.GetComponent<RectTransform>().sizeDelta = size;
            obj.localScale = Vector3.one;

            Image image = obj.GetComponent<Image>();
            image.sprite = button;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = false;

            Button btn = obj.GetComponent<Button>();
            if (btn != null)
            {
                btn.targetGraphic = image;
                btn.transition = Selectable.Transition.SpriteSwap;
                SpriteState state = new SpriteState();
                state.highlightedSprite = button_hover;
                state.pressedSprite = button_hover;
                btn.spriteState = state;
            }

            Text text = CreateText("Label", obj, Vector2.zero, size, title_font, font_size, Cream, FontStyle.Bold);
            text.text = label;
        }

        public void SkinCloseButton(Transform obj, float size)
        {
            if (obj == null)
                return;

            foreach (Transform child in obj)
                child.gameObject.SetActive(false);

            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            obj.localScale = Vector3.one;

            Image image = obj.GetComponent<Image>();
            image.sprite = close_button;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;

            Button btn = obj.GetComponent<Button>();
            if (btn != null)
                SetCloseHover(btn, image);
        }

        //La X cambia de imagen al pasar el ratón, como la de Maestrías
        public void SetCloseHover(Button btn, Image image)
        {
            btn.targetGraphic = image;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState { highlightedSprite = close_hover, pressedSprite = close_hover };
        }

        public void SkinFrame(Transform obj)
        {
            if (obj == null)
                return;

            Image image = obj.GetComponent<Image>();
            image.sprite = panel_frame;
            image.type = Image.Type.Simple;
            image.color = Color.white;
        }

        /// <summary>
        /// Círculo rojo de aviso en la esquina superior derecha de un elemento
        /// </summary>
        public static Image CreateDot(Transform parent, Vector2 corner_offset, float size)
        {
            Image dot = CreateImage("Dot", parent, Vector2.zero, new Vector2(size, size), AlertCircle());
            dot.raycastTarget = false;
            dot.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            RectTransform rect = dot.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = corner_offset;
            return dot;
        }

        //Punto rojo liso, dibujado por código para no depender de un sprite
        private static Sprite AlertCircle()
        {
            if (alert_circle == null)
                alert_circle = DrawCircle(new Color(0.83f, 0.12f, 0.10f), false);
            return alert_circle;
        }

        private static Sprite check_circle;

        //Círculo verde con un tick blanco: premio ya reclamado
        public static Sprite CheckCircle()
        {
            if (check_circle == null)
                check_circle = DrawCircle(new Color(0.20f, 0.60f, 0.22f), true);
            return check_circle;
        }

        private static Sprite DrawCircle(Color fill, bool tick)
        {
            const int SIZE = 64;
            Texture2D texture = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;

            for (int x = 0; x < SIZE; x++)
            {
                for (int y = 0; y < SIZE; y++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(SIZE * 0.5f, SIZE * 0.5f));
                    Color color = fill;
                    if (tick)
                    {
                        Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
                        Vector2 elbow = new Vector2(28f, 21f);
                        float line = Mathf.Min(DistanceToLine(point, new Vector2(17f, 32f), elbow), DistanceToLine(point, elbow, new Vector2(47f, 42f)));
                        color = Color.Lerp(fill, Color.white, Mathf.Clamp01(5f - line));
                    }
                    color.a = Mathf.Clamp01(SIZE * 0.5f - dist);
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, SIZE, SIZE), new Vector2(0.5f, 0.5f));
        }

        private static float DistanceToLine(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 line = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(point - from, line) / line.sqrMagnitude);
            return Vector2.Distance(point, from + line * t);
        }

        /// <summary>
        /// Título de apartado en dorado, alineado a la izquierda y subrayado
        /// </summary>
        public void CreateSection(Transform parent, string label, float y, float width)
        {
            Text text = CreateText("Section", parent, new Vector2(0f, y), new Vector2(width, 40f), title_font, 24, Gold, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleLeft;
            text.text = label;

            Image line = CreateImage("Line", parent, new Vector2(0f, y - 22f), new Vector2(width, 2f), null);
            line.color = new Color(Bronze.r, Bronze.g, Bronze.b, 0.6f);
        }

        /// <summary>
        /// Barra bronce con un rombo dorado como tirador
        /// </summary>
        public void SkinSlider(Slider slider)
        {
            if (slider == null)
                return;

            Transform track = slider.transform.Find("Background");
            if (track != null)
            {
                SkinSolid(track.GetComponent<Image>(), new Color(0.17f, 0.13f, 0.09f));
                SetThin(track.GetComponent<RectTransform>());
            }

            if (slider.fillRect != null)
            {
                SkinSolid(slider.fillRect.GetComponent<Image>(), Bronze);
                SetThin(slider.fillRect.parent.GetComponent<RectTransform>());
            }

            if (slider.handleRect != null)
            {
                SkinSolid(slider.handleRect.GetComponent<Image>(), Gold);
                slider.handleRect.sizeDelta = new Vector2(20f, 20f - slider.GetComponent<RectTransform>().sizeDelta.y);
                slider.handleRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }

        /// <summary>
        /// Casilla oscura con borde bronce y un rombo dorado al marcarla
        /// </summary>
        public void SkinToggle(Toggle toggle)
        {
            if (toggle == null)
                return;

            Image box = toggle.targetGraphic as Image;
            if (box != null)
            {
                SkinSolid(box, new Color(0.06f, 0.05f, 0.04f));
                Outline outline = box.gameObject.AddComponent<Outline>();
                outline.effectColor = Bronze;
                outline.effectDistance = new Vector2(2f, -2f);
                box.rectTransform.sizeDelta = new Vector2(34f, 34f);
            }

            Image mark = toggle.graphic as Image;
            if (mark != null)
            {
                SkinSolid(mark, Gold);
                mark.rectTransform.sizeDelta = new Vector2(16f, 16f);
                mark.rectTransform.anchoredPosition = Vector2.zero;
                mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }

        private static void SkinSolid(Image image, Color color)
        {
            if (image == null)
                return;

            image.sprite = null;
            image.color = color;
        }

        private static void SetThin(RectTransform rect)
        {
            rect.anchorMin = new Vector2(rect.anchorMin.x, 0.5f);
            rect.anchorMax = new Vector2(rect.anchorMax.x, 0.5f);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, 8f);
        }

        /// <summary>
        /// Campo de texto oscuro con borde bronce
        /// </summary>
        public void SkinInput(InputField field)
        {
            if (field == null)
                return;

            //Borde con Outline y no con un hijo: Unity crea el cursor como primer hijo y quedaría tapado
            Image back = field.GetComponent<Image>();
            back.sprite = null;
            back.color = new Color(0.06f, 0.05f, 0.04f);

            Outline outline = field.gameObject.AddComponent<Outline>();
            outline.effectColor = Bronze;
            outline.effectDistance = new Vector2(2f, -2f);

            SkinInputText(field.textComponent, Cream);
            SkinInputText(field.placeholder as Text, new Color(Cream.r, Cream.g, Cream.b, 0.4f));

            field.customCaretColor = true;
            field.caretColor = Cream;
            field.selectionColor = new Color(Bronze.r, Bronze.g, Bronze.b, 0.6f);
        }

        private void SkinInputText(Text text, Color color)
        {
            if (text == null)
                return;

            SkinText(text, text_font, 26, color);
            text.alignment = TextAnchor.MiddleLeft;
            Stretch(text.rectTransform, 18f, 4f);
        }

        public static void SkinText(Text text, Font font, int font_size, Color color, FontStyle font_style = FontStyle.Normal)
        {
            if (text == null)
                return;

            text.font = font;
            text.fontSize = font_size;
            text.fontStyle = font_style;
            text.color = color;
            text.resizeTextForBestFit = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        public static void Place(Transform obj, Vector2 pos, Vector2 size)
        {
            if (obj == null)
                return;

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float margin_x, float margin_y)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin_x, margin_y);
            rect.offsetMax = new Vector2(-margin_x, -margin_y);
        }

        private static Sprite Slice(Sprite source)
        {
            Vector4 border = new Vector4(20f, 20f, 20f, 20f);
            return Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }

    /// <summary>
    /// Moneda + cantidad en WC, centrados como un solo bloque
    /// </summary>
    public class PriceTag
    {
        private RectTransform root;
        private Image coin;
        private Text label;

        public PriceTag(ShopStyle style, Transform parent, Vector2 pos, int font_size)
        {
            float coin_size = font_size * 1.15f;
            root = ShopStyle.CreateRect("Price", parent, pos, new Vector2(300f, coin_size));
            coin = ShopStyle.CreateImage("Coin", root, Vector2.zero, new Vector2(coin_size, coin_size), style.coin);
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            label = ShopStyle.CreateText("Amount", root, Vector2.zero, new Vector2(240f, coin_size), style.title_font, font_size, ShopStyle.Gold, FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }

        public void SetAmount(int amount)
        {
            label.text = amount + " WC";

            float gap = 8f;
            float coin_width = coin.rectTransform.sizeDelta.x;
            float text_width = label.preferredWidth;
            float left = -(coin_width + gap + text_width) * 0.5f;

            coin.rectTransform.anchoredPosition = new Vector2(left + coin_width * 0.5f, 0f);
            label.rectTransform.sizeDelta = new Vector2(text_width, label.rectTransform.sizeDelta.y);
            label.rectTransform.anchoredPosition = new Vector2(left + coin_width + gap + text_width * 0.5f, 0f);
        }
    }
}
