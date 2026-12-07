using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.FX;

namespace TcgEngine.UI
{
    /// <summary>
    /// Dado de 6 caras dibujado por codigo en el centro de la pantalla (no necesita prefab ni sprites).
    /// Rueda, se para en el resultado, muestra un texto y desaparece solo. No bloquea los clics.
    /// </summary>

    public class DiceRollUI : MonoBehaviour
    {
        private const float roll_time = 1.2f;
        private const float hold_time = 1.4f;
        private const float fade_time = 0.4f;

        public static bool IsRolling { get; private set; }

        private static DiceRollUI current;
        private static Sprite square_sprite;
        private static Sprite circle_sprite;

        private CanvasGroup group;
        private RectTransform die;
        private TextMeshProUGUI caption;
        private readonly GameObject[] pips = new GameObject[7];

        //Posiciones: 0 arriba-izq, 1 arriba-der, 2 medio-izq, 3 centro, 4 medio-der, 5 abajo-izq, 6 abajo-der
        private static readonly Vector2[] pip_pos =
        {
            new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, 0), new Vector2(0, 0),
            new Vector2(1, 0), new Vector2(-1, -1), new Vector2(1, -1)
        };

        private static readonly int[][] faces =
        {
            new int[] { 3 },
            new int[] { 0, 6 },
            new int[] { 0, 3, 6 },
            new int[] { 0, 1, 5, 6 },
            new int[] { 0, 1, 3, 5, 6 },
            new int[] { 0, 1, 2, 4, 5, 6 }
        };

        public static void Show(int value, bool mine)
        {
            if (current != null)
                Destroy(current.gameObject);

            GameObject obj = new GameObject("DiceRollUI", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            current = obj.AddComponent<DiceRollUI>();
            current.Build();
            current.StartCoroutine(current.Run(Mathf.Clamp(value, 1, 6), mine));
        }

        private void Build()
        {
            Canvas canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            if (square_sprite == null)
                square_sprite = MakeRoundedSprite(128, 26f);
            if (circle_sprite == null)
                circle_sprite = MakeRoundedSprite(64, 32f);

            die = MakeImage("Die", transform, square_sprite, new Color(0.85f, 0.66f, 0.22f), new Vector2(240f, 240f)); //borde dorado
            RectTransform face = MakeImage("Face", die, square_sprite, new Color(0.97f, 0.94f, 0.86f), new Vector2(216f, 216f));

            for (int i = 0; i < pips.Length; i++)
            {
                RectTransform pip = MakeImage("Pip" + i, face, circle_sprite, new Color(0.13f, 0.09f, 0.07f), new Vector2(44f, 44f));
                pip.anchoredPosition = pip_pos[i] * 60f;
                pips[i] = pip.gameObject;
            }

            GameObject text_obj = new GameObject("Caption", typeof(RectTransform));
            text_obj.transform.SetParent(transform, false);
            caption = text_obj.AddComponent<TextMeshProUGUI>();
            caption.alignment = TextAlignmentOptions.Center;
            caption.fontSize = 54f;
            caption.fontStyle = FontStyles.Bold;
            caption.color = new Color(1f, 0.87f, 0.4f);
            caption.outlineWidth = 0.25f;
            caption.outlineColor = new Color32(0, 0, 0, 255);
            caption.raycastTarget = false;
            caption.rectTransform.sizeDelta = new Vector2(1200f, 90f);
            caption.rectTransform.anchoredPosition = new Vector2(0f, -200f);
            caption.text = "";
        }

        private IEnumerator Run(int value, bool mine)
        {
            IsRolling = true;
            PlaySound(false);

            float t = 0f;
            float next_face = 0f;
            int shown = 0;
            while (t < roll_time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / roll_time);
                float ease = 1f - (1f - k) * (1f - k);

                if (t >= next_face)
                {
                    shown = (shown + Random.Range(1, 6)) % 6; //siempre una cara distinta a la anterior
                    SetFace(shown + 1);
                    next_face = t + Mathf.Lerp(0.06f, 0.18f, k); //va frenando
                }

                die.localRotation = Quaternion.Euler(0f, 0f, 720f * (1f - ease));
                die.localScale = Vector3.one * (1f + 0.25f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4f)) * (1f - k));
                die.anchoredPosition = new Vector2(0f, 90f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * (1f - k)); //botes
                yield return null;
            }

            SetFace(value);
            die.localRotation = Quaternion.identity;
            die.anchoredPosition = Vector2.zero;
            caption.text = mine ? "+" + value + " a tu próximo ataque" : "El rival suma +" + value + " a su próximo ataque";
            IsRolling = false;
            PlaySound(true);

            t = 0f;
            while (t < hold_time)
            {
                t += Time.unscaledDeltaTime;
                float pop = t < 0.3f ? 1f + 0.3f * Mathf.Sin(t / 0.3f * Mathf.PI) : 1f;
                die.localScale = Vector3.one * pop;
                yield return null;
            }

            t = 0f;
            while (t < fade_time)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / fade_time);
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

        private void SetFace(int value)
        {
            for (int i = 0; i < pips.Length; i++)
                pips[i].SetActive(System.Array.IndexOf(faces[value - 1], i) >= 0);
        }

        //Reutiliza los sonidos del dado del motor
        private void PlaySound(bool end)
        {
            GameObject prefab = AssetData.Get() != null ? AssetData.Get().dice_roll_fx : null;
            DiceRollFX fx = prefab != null ? prefab.GetComponent<DiceRollFX>() : null;
            if (fx != null && AudioTool.Get() != null)
                AudioTool.Get().PlaySFX("dice", end ? fx.end_audio : fx.start_audio);
        }

        private static RectTransform MakeImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image img = obj.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            return rect;
        }

        //Cuadrado blanco de esquinas redondeadas (con radius = size/2 es un circulo)
        private static Sprite MakeRoundedSprite(int size, float radius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = px - Mathf.Clamp(px, radius, size - radius);
                    float dy = py - Mathf.Clamp(py, radius, size - radius);
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
