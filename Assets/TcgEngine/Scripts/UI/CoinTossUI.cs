using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using TcgEngine.FX;

namespace TcgEngine.UI
{
    /// <summary>
    /// Pop-up del sorteo inicial (solo contra la IA). Mismo marco que el de la tirada de dado, sin boton de cerrar.
    /// El jugador elige una cara (blanca o negra), se lanza la moneda y, si acierta, empieza el.
    /// Las caras se leen de Resources/Coin/coin_white.png y coin_black.png; si faltan se dibujan por codigo.
    /// </summary>

    public class CoinTossUI : MonoBehaviour
    {
        private const float fade_in_time = 0.2f;
        private const float flip_time = 1.9f;
        private const float hold_time = 2.4f;
        private const float fade_out_time = 0.3f;

        private const float box_width = 650f;
        private const float box_height = 640f;
        private const float coin_y = 12f;
        private const float flip_height = 150f;

        private const int WHITE = 0;
        private const int BLACK = 1;

        private static CoinTossUI current;
        private static Sprite[] coins;

        private CanvasGroup group;
        private RectTransform coin;
        private Image coin_image;
        private Image glow_image;
        private GameObject choice_root;
        private TMP_Text subtitle_text;
        private TMP_Text result_text;
        private TMP_Text caption_text;
        private Action<bool> on_finish;

        //Muestra el sorteo. Al terminar llama a on_finish(true) si empieza el jugador.
        //Devuelve false si no se pudo montar el pop-up (entonces on_finish no se llamara).
        public static bool Show(Action<bool> on_finish)
        {
            if (current != null)
                Destroy(current.gameObject);

            EffectDestinyRoll art = Resources.Load<EffectDestinyRoll>("Effects/ev_16_tirar_dado"); //Solo para reutilizar el marco y el destello
            Transform types_box = DiceRollUI.FindTypesBox(out Transform canvas);
            if (types_box == null)
            {
                Debug.LogWarning("[CoinTossUI] Falta el panel TypesPanel en la escena");
                return false;
            }

            if (coins == null || coins[0] == null || coins[1] == null)
                coins = LoadCoins();

            GameObject obj = new GameObject("CoinTossPopup", typeof(RectTransform), typeof(CanvasGroup));
            obj.transform.SetParent(canvas, false);
            obj.transform.SetAsLastSibling();
            DiceRollUI.Stretch(obj.GetComponent<RectTransform>());

            current = obj.AddComponent<CoinTossUI>();
            current.on_finish = on_finish;
            current.Build(types_box, art != null ? art.popup_frame : null, art != null ? art.glow : null);
            current.StartCoroutine(current.FadeIn());
            return true;
        }

        private void Build(Transform source, Sprite frame, Sprite glow)
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;

            //Fondo oscuro a pantalla completa: bloquea los clics sobre el tablero mientras dura el sorteo
            GameObject overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(transform, false);
            DiceRollUI.Stretch(overlay.GetComponent<RectTransform>());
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
            title_text.text = "SORTEO INICIAL";
            title_text.alignment = TextAlignmentOptions.Center;
            title_text.rectTransform.anchoredPosition = new Vector2(0f, -55f);
            title_text.rectTransform.sizeDelta = new Vector2(560f, 50f);

            subtitle_text = box.Find("Subtitle").GetComponent<TMP_Text>();
            subtitle_text.text = "Elige una cara de la moneda";
            subtitle_text.alignment = TextAlignmentOptions.Center;
            subtitle_text.fontSize = 20f;
            subtitle_text.rectTransform.anchoredPosition = new Vector2(0f, -102f);
            subtitle_text.rectTransform.sizeDelta = new Vector2(560f, 40f);

            glow_image = DiceRollUI.BuildImage(box, "Glow", glow, new Vector2(540f, 540f), coin_y);
            glow_image.enabled = glow != null;
            glow_image.color = new Color(1f, 1f, 1f, 0f);

            coin_image = DiceRollUI.BuildImage(box, "Coin", coins[WHITE], new Vector2(260f, 260f), coin_y);
            coin = coin_image.rectTransform;
            coin_image.gameObject.SetActive(false);

            result_text = DiceRollUI.BuildText(box, "Result", title_text, 64f, new Color(1f, 0.84f, 0.45f), -208f, 90f);
            caption_text = DiceRollUI.BuildText(box, "Caption", subtitle_text, 26f, Color.white, -274f, 40f);

            //Las dos caras para elegir
            choice_root = new GameObject("Choice", typeof(RectTransform));
            choice_root.transform.SetParent(box, false);
            DiceRollUI.Stretch(choice_root.GetComponent<RectTransform>());
            BuildChoice(title_text, WHITE, -140f, "BLANCA");
            BuildChoice(title_text, BLACK, 140f, "NEGRA");
        }

        private void BuildChoice(TMP_Text style, int side, float x, string label)
        {
            Image image = DiceRollUI.BuildImage(choice_root.transform, "Side" + label, coins[side], new Vector2(200f, 200f), coin_y + 20f);
            image.rectTransform.anchoredPosition = new Vector2(x, coin_y + 20f);
            image.raycastTarget = true;

            Button button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            button.onClick.AddListener(() => OnChoose(side));
            image.gameObject.AddComponent<HoverScale>();

            TMP_Text text = DiceRollUI.BuildText(choice_root.transform, "Label" + label, style, 34f, new Color(1f, 0.84f, 0.45f), -120f, 50f);
            text.rectTransform.anchoredPosition = new Vector2(x, -120f);
            text.rectTransform.sizeDelta = new Vector2(240f, 50f);
            text.text = label;
        }

        private IEnumerator FadeIn()
        {
            float t = 0f;
            while (t < fade_in_time)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / fade_in_time);
                yield return null;
            }
            group.alpha = 1f;
        }

        private void OnChoose(int choice)
        {
            if (choice_root == null)
                return; //Ya se esta lanzando

            Destroy(choice_root);
            choice_root = null;
            StartCoroutine(Toss(choice));
        }

        private IEnumerator Toss(int choice)
        {
            int result = UnityEngine.Random.value < 0.5f ? WHITE : BLACK;
            bool wins = result == choice;

            subtitle_text.text = choice == WHITE ? "Has elegido cara blanca" : "Has elegido cara negra";
            coin_image.gameObject.SetActive(true);
            PlaySound(false);

            //Media vueltas pares: cae blanca. Impares: cae negra
            int half_turns = result == WHITE ? 8 : 9;
            float t = 0f;
            while (t < flip_time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / flip_time);
                float spin = 1f - Mathf.Pow(1f - k, 2.2f); //Va frenando
                float cos = Mathf.Cos(spin * half_turns * Mathf.PI);
                float arc = 4f * k * (1f - k);

                coin_image.sprite = cos >= 0f ? coins[WHITE] : coins[BLACK];
                float grow = 1f + 0.3f * arc;
                coin.localScale = new Vector3(grow, Mathf.Max(0.04f, Mathf.Abs(cos)) * grow, 1f); //De canto cuando cos = 0
                coin.anchoredPosition = new Vector2(0f, coin_y + flip_height * arc);
                yield return null;
            }

            coin_image.sprite = coins[result];
            coin.localScale = Vector3.one;
            coin.anchoredPosition = new Vector2(0f, coin_y);
            subtitle_text.text = "La moneda ha hablado";
            result_text.text = result == WHITE ? "CARA BLANCA" : "CARA NEGRA";
            caption_text.text = wins ? "¡Has acertado! Empiezas tú" : "Has fallado. Empieza el rival";
            PlaySound(true);

            t = 0f;
            while (t < hold_time)
            {
                t += Time.unscaledDeltaTime;
                float punch = t < 0.3f ? Mathf.Sin(t / 0.3f * Mathf.PI) : 0f;
                coin.localScale = Vector3.one * (1f + 0.15f * punch);
                result_text.rectTransform.localScale = Vector3.one * (1f + 0.3f * punch);

                //Destello al caer y despues un brillo que late suave
                float flash = Mathf.Clamp01(t / 0.12f);
                float rest = 0.5f + 0.08f * Mathf.Sin(t * 5f);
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

            on_finish?.Invoke(wins);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        //Reutiliza los sonidos del dado del motor
        private void PlaySound(bool end)
        {
            GameObject prefab = AssetData.Get() != null ? AssetData.Get().dice_roll_fx : null;
            DiceRollFX fx = prefab != null ? prefab.GetComponent<DiceRollFX>() : null;
            if (fx != null && AudioTool.Get() != null)
                AudioTool.Get().PlaySFX("dice", end ? fx.end_audio : fx.start_audio);
        }

        //Caras de la moneda: las del PNG si existen, y si no unas dibujadas por codigo
        private static Sprite[] LoadCoins()
        {
            string[] files = { "coin_white", "coin_black" };
            Sprite[] result = new Sprite[2];
            for (int i = 0; i < 2; i++)
            {
                Texture2D texture = Resources.Load<Texture2D>("Coin/" + files[i]);
                if (texture == null)
                    texture = DrawCoin(i == WHITE);
                result[i] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            return result;
        }

        //Moneda provisional: borde dorado, anillo interior y cara blanca o negra
        private static Texture2D DrawCoin(bool white)
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color rim = new Color(0.90f, 0.70f, 0.30f);
            Color rim_dark = new Color(0.42f, 0.28f, 0.10f);
            Color face = white ? new Color(0.94f, 0.92f, 0.86f) : new Color(0.10f, 0.09f, 0.09f);
            Color ink = white ? new Color(0.62f, 0.46f, 0.20f) : new Color(0.86f, 0.66f, 0.28f);

            float center = (size - 1) * 0.5f;
            float radius = size * 0.5f - 2f;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c;
                    if (d > radius - 16f)
                        c = rim * (0.75f + 0.25f * Mathf.Cos(Mathf.Atan2(dy, dx) - 0.8f));  //Borde con luz arriba a la derecha
                    else if (d > radius - 21f)
                        c = rim_dark;
                    else if (Mathf.Abs(d - radius * 0.62f) < 2.5f || d < 12f)
                        c = ink;
                    else
                        c = face * (1f - 0.12f * (d / radius) * (d / radius));

                    c.a = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = c;
                }
            }
            texture.SetPixels(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(true);
            return texture;
        }

        //Las caras para elegir crecen un poco al pasar el raton por encima
        private class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            private float target = 1f;

            public void OnPointerEnter(PointerEventData data) { target = 1.1f; }
            public void OnPointerExit(PointerEventData data) { target = 1f; }

            private void Update()
            {
                float k = Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 14f);
                transform.localScale = Vector3.one * k;
            }
        }
    }
}
