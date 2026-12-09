using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Cartel de inicio de partida: dice quien empieza ("EMPIEZAS TU" / "EMPIEZA TU RIVAL").
    /// Se coloca justo encima de la fila de cartas del rival y no bloquea los clics.
    /// Se construye en tiempo de ejecucion, con la tipografia del panel TIPOS.
    /// </summary>

    public class OpeningBannerUI : MonoBehaviour
    {
        private const float open_time = 0.3f;
        private const float close_time = 0.4f;
        private const float band_width = 980f;
        private const float band_height = 118f;
        private const float find_cards_timeout = 1.5f;  //Lo que se espera a que aparezcan las cartas para colocar el cartel

        private static readonly Color gold = new Color(0.93f, 0.76f, 0.42f);
        private static readonly Color rival = new Color(0.95f, 0.42f, 0.32f);
        private static readonly Color cream = new Color(0.90f, 0.86f, 0.77f);

        private static OpeningBannerUI current;
        private static Sprite fade_sprite;

        private RectTransform band;
        private CanvasGroup group;
        private TMP_Text title_text;
        private TMP_Text subtitle_text;
        private Canvas canvas;

        //duration = tiempo total en pantalla, contando desde que se llama
        public static bool Show(bool player_starts, float duration)
        {
            if (current != null)
                Destroy(current.gameObject);

            Transform types_box = DiceRollUI.FindTypesBox(out Transform ignore);
            Canvas canvas = GameUI.Get() != null ? GameUI.Get().top_canvas : null;
            if (types_box == null || canvas == null)
            {
                Debug.LogWarning("[OpeningBannerUI] Falta el panel TypesPanel o el canvas superior");
                return false;
            }

            if (fade_sprite == null)
                fade_sprite = DrawFade();

            GameObject obj = new GameObject("OpeningBanner", typeof(RectTransform), typeof(CanvasGroup));
            obj.transform.SetParent(canvas.transform, false);
            obj.transform.SetAsLastSibling();
            DiceRollUI.Stretch(obj.GetComponent<RectTransform>());

            current = obj.AddComponent<OpeningBannerUI>();
            current.canvas = canvas;
            current.Build(types_box.Find("Title").GetComponent<TMP_Text>(), player_starts);
            current.StartCoroutine(current.Run(duration));
            return true;
        }

        private void Build(TMP_Text style, bool player_starts)
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            band = new GameObject("Band", typeof(RectTransform)).GetComponent<RectTransform>();
            band.SetParent(transform, false);
            band.sizeDelta = new Vector2(band_width, band_height);
            band.localScale = new Vector3(1f, 0f, 1f);

            Color accent = player_starts ? gold : rival;

            Image back = DiceRollUI.BuildImage(band, "Back", fade_sprite, new Vector2(band_width, band_height), 0f);
            back.preserveAspect = false;
            back.color = new Color(0f, 0f, 0f, 0.82f);

            float line_y = band_height * 0.5f;
            Image top = DiceRollUI.BuildImage(band, "LineTop", fade_sprite, new Vector2(band_width, 3f), line_y);
            top.preserveAspect = false;
            top.color = accent;
            Image bottom = DiceRollUI.BuildImage(band, "LineBottom", fade_sprite, new Vector2(band_width, 3f), -line_y);
            bottom.preserveAspect = false;
            bottom.color = accent;

            title_text = DiceRollUI.BuildText(band, "Title", style, 56f, accent, 14f, 70f);
            title_text.rectTransform.sizeDelta = new Vector2(band_width - 80f, 70f);
            title_text.text = player_starts ? "EMPIEZAS TÚ" : "EMPIEZA TU RIVAL";

            subtitle_text = DiceRollUI.BuildText(band, "Subtitle", style, 22f, cream, -34f, 34f);
            subtitle_text.rectTransform.sizeDelta = new Vector2(band_width - 80f, 34f);
            subtitle_text.text = player_starts ? "Desvela tus criaturas y lanza el primer ataque" : "Se desvelan tus criaturas antes de su ataque";
        }

        private IEnumerator Run(float duration)
        {
            //Esperar a que haya cartas en el tablero para saber donde colocar el cartel
            float waited = 0f;
            Vector2 position = Vector2.zero;
            bool found = false;
            while (!(found = TryGetPosition(out position)) && waited < find_cards_timeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (!found)
                position = new Vector2(0f, ((RectTransform)transform).rect.height * 0.28f); //Sin cartas a la vista: parte alta de la pantalla
            band.anchoredPosition = position;

            float hold = Mathf.Max(0.5f, duration - waited - open_time - close_time);

            //Abrir: la franja se despliega en vertical y el titulo entra con un pequeno golpe de escala
            float t = 0f;
            while (t < open_time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / open_time);
                float ease = 1f - (1f - k) * (1f - k);
                group.alpha = k;
                band.localScale = new Vector3(1f, ease, 1f);
                title_text.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, ease);
                yield return null;
            }
            group.alpha = 1f;
            band.localScale = Vector3.one;
            title_text.rectTransform.localScale = Vector3.one;

            //Mantener, con un latido suave en el titulo
            t = 0f;
            while (t < hold)
            {
                t += Time.unscaledDeltaTime;
                title_text.rectTransform.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 4f));
                yield return null;
            }

            //Cerrar
            t = 0f;
            while (t < close_time)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / close_time);
                group.alpha = 1f - k;
                band.localScale = new Vector3(1f, 1f - k * 0.4f, 1f);
                yield return null;
            }

            Destroy(gameObject);
        }

        //Centro horizontal de las cartas y un poco por encima de la fila del rival, en coordenadas del canvas
        private bool TryGetPosition(out Vector2 position)
        {
            position = Vector2.zero;
            Camera cam = Camera.main;
            GameClient client = GameClient.Get();
            if (cam == null || client == null)
                return false;

            int mine = client.GetPlayerID();
            float sum_x = 0f, sum_mine = 0f, sum_rival = 0f;
            int count = 0, count_mine = 0, count_rival = 0;

            foreach (BoardCard bcard in FindObjectsByType<BoardCard>(FindObjectsSortMode.None))
            {
                Card card = bcard.GetCard();
                if (card == null)
                    continue;

                Vector3 screen = cam.WorldToScreenPoint(bcard.transform.position);
                sum_x += screen.x;
                count++;
                if (card.player_id == mine) { sum_mine += screen.y; count_mine++; }
                else { sum_rival += screen.y; count_rival++; }
            }

            if (count_mine == 0 || count_rival == 0)
                return false;

            float y_mine = sum_mine / count_mine;
            float y_rival = sum_rival / count_rival;
            float y = y_rival + 0.62f * (y_rival - y_mine); //Encima de la fila del rival, a esa distancia entre filas
            Vector2 screen_point = new Vector2(sum_x / count, y);

            return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen_point, canvas.worldCamera, out position);
        }

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        //Franja con los extremos transparentes (opaca en el centro)
        private static Sprite DrawFade()
        {
            const int width = 128;
            Texture2D texture = new Texture2D(width, 2, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * 2];
            for (int x = 0; x < width; x++)
            {
                float d = Mathf.Abs(x / (width - 1f) * 2f - 1f);
                float a = Mathf.Clamp01((1f - d) * 3f); //Opaca en el 66% central, se apaga en los extremos
                for (int y = 0; y < 2; y++)
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
            }
            texture.SetPixels(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false);
            return Sprite.Create(texture, new Rect(0f, 0f, width, 2f), new Vector2(0.5f, 0.5f));
        }
    }
}
