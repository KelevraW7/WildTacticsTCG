using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// One card in the CardSelector
    /// </summary>

    public class CardSelectorCard : MonoBehaviour
    {
        public CardUI card_ui;

        private int index;
        private Vector2 target_pos;
        private Vector3 target_scale;

        private Card card;

        private RectTransform rect;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
        }

        private void Start()
        {
            transform.localScale = target_scale;
        }

        private void Update()
        {
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, target_pos, 5f * Time.deltaTime);
            transform.localScale = Vector2.Lerp(transform.localScale, target_scale, 2f * Time.deltaTime);
        }

        public void SetCard(Card card)
        {
            this.card = card;
            CardData icard = CardData.Get(card.card_id);
            card_ui.SetCard(icard, card.VariantData);
            card_ui.ApplyGameSkin(card);

            //En eventos/escenarios el texto de abajo era el nombre repetido: mostramos la descripcion
            if ((icard.IsEvent() || icard.IsScenario()) && card_ui.card_text != null && !string.IsNullOrWhiteSpace(icard.GetDesc()))
                card_ui.card_text.text = icard.GetDesc();
        }

        public void SetHidden(Sprite back_sprite)
        {
            this.card = null;

            // Ocultar todo el CardUI de golpe para no dejar overlays residuales
            if (card_ui != null)
                card_ui.gameObject.SetActive(false);

            // Imagen limpia del reverso, estirada al tamaño del slot
            GameObject back_go = new GameObject("CardBack", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            back_go.transform.SetParent(transform, false);
            RectTransform rt = back_go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image img = back_go.GetComponent<UnityEngine.UI.Image>();
            img.sprite         = back_sprite;
            img.preserveAspect = true;
            img.color          = Color.white;
        }

        public void SetIndex(int index)
        {
            this.index = index;
        }

        public void SetTargetPos(Vector3 pos)
        {
            target_pos = pos;
        }

        public void SetTargetScale(Vector3 scale)
        {
            target_scale = scale;
        }

        public Card GetCard()
        {
            return card;
        }

        public int GetIndex()
        {
            return index;
        }

        public Vector3 GetTargetPos()
        {
            return target_pos;
        }

        public Vector3 GetTargetScale()
        {
            return target_scale;
        }
    }
}
