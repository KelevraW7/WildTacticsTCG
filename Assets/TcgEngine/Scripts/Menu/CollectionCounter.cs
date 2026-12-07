using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// Progreso de la colección (cantidad, barra y porcentaje) arriba a la derecha al abrir packs.
    /// Se monta por código con el kit WildTactics (ver ShopStyle).
    /// </summary>
    public class CollectionCounter : MonoBehaviour
    {
        private const float PopTime = 0.7f;
        private const float BarSpeed = 0.04f; //Fracción de barra por segundo

        private Text amount;
        private Text percent;
        private RectTransform fill;

        private int owned = 0;
        private int total = 0;
        private float fill_value = 0f;
        private float pop_timer = PopTime;

        public static CollectionCounter Create(ShopStyle style, Transform canvas)
        {
            RectTransform root = ShopStyle.CreateRect("CollectionCounter", canvas, new Vector2(-200f, -120f), new Vector2(300f, 180f));
            root.anchorMin = root.anchorMax = Vector2.one;

            CollectionCounter counter = root.gameObject.AddComponent<CollectionCounter>();
            counter.Build(style);
            root.gameObject.SetActive(false);
            return counter;
        }

        private void Build(ShopStyle style)
        {
            Text title = ShopStyle.CreateText("Title", transform, new Vector2(0f, 60f), new Vector2(300f, 40f), style.title_font, 28, ShopStyle.Gold, FontStyle.Bold);
            title.text = "COLECCIÓN";

            amount = ShopStyle.CreateText("Amount", transform, new Vector2(0f, 12f), new Vector2(300f, 60f), style.text_font, 52, Color.white, FontStyle.Bold);

            Image rail = ShopStyle.CreateImage("Bar", transform, new Vector2(0f, -30f), new Vector2(240f, 10f), null);
            rail.color = new Color(1f, 1f, 1f, 0.15f);

            Image bar = ShopStyle.CreateImage("Fill", rail.transform, Vector2.zero, Vector2.zero, null);
            bar.color = ShopStyle.Gold;
            fill = bar.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            percent = ShopStyle.CreateText("Percent", transform, new Vector2(0f, -62f), new Vector2(300f, 40f), style.text_font, 30, ShopStyle.Cream, FontStyle.Bold);
        }

        public void Show(int owned, int total)
        {
            this.owned = owned;
            this.total = total;
            fill_value = GetRatio();
            pop_timer = PopTime;
            RefreshText();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        //Una carta más en la colección: el número da un salto y la barra avanza
        public void AddOne()
        {
            owned = Mathf.Min(owned + 1, total);
            pop_timer = 0f;
            RefreshText();
        }

        private float GetRatio()
        {
            return total > 0 ? (float)owned / total : 0f;
        }

        private void RefreshText()
        {
            amount.text = owned + " / " + total;
            percent.text = (total > 0 ? owned * 100 / total : 0) + "%";
        }

        void Update()
        {
            pop_timer += Time.deltaTime;
            float k = Mathf.Clamp01(pop_timer / PopTime);

            amount.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, k);
            amount.color = Color.Lerp(ShopStyle.Gold, Color.white, k);

            fill_value = Mathf.MoveTowards(fill_value, GetRatio(), BarSpeed * Time.deltaTime);
            fill.anchorMax = new Vector2(fill_value, 1f);
        }
    }
}
