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
        public Sprite popup_frame;
        public Sprite button;
        public Sprite button_hover;
        public Sprite close_button;
        public Sprite coin;
        public Sprite background;
        public Font title_font;
        public Font text_font;

        public static readonly Color Gold = new Color(0.93f, 0.76f, 0.42f);
        public static readonly Color Cream = new Color(0.90f, 0.86f, 0.77f);
        public static readonly Color Warning = new Color(0.92f, 0.45f, 0.38f);

        private static ShopStyle instance;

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
