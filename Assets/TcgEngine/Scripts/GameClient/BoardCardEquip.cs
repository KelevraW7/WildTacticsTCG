using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TcgEngine.UI;

namespace TcgEngine.Client
{

    public class BoardCardEquip : MonoBehaviour
    {
        public Image equip_sprite;
        public Image equip_glow;
        public Text equip_hp;

        public Color glow_ally;
        public Color glow_enemy;

        private const float ring_width = 2f;
        private static readonly Color ring_color = new Color(0.87f, 0.71f, 0.38f, 1f); //Dorado

        private Canvas canvas;
        private RectTransform rect;

        private Card equip;
        private bool focus;
        private float target_alpha = 0f;

        private Text multiplier_label;  //"x2" sobre el circulo (Impacto devastador)

        void Awake()
        {
            canvas = GetComponentInParent<Canvas>();
            rect = GetComponent<RectTransform>();

            //Recorte circular por malla (no usa stencil, asi que no choca con el SpriteMask de la ilustracion)
            if (equip_sprite != null && equip_sprite.GetComponent<UICircleMesh>() == null)
                equip_sprite.gameObject.AddComponent<UICircleMesh>();

            ShowRing();
        }

        //Aro dorado fino: usa el circulo que ya trae el prefab detras del arte (venia desactivado)
        private void ShowRing()
        {
            if (equip_sprite == null)
                return;
            Image ring = equip_sprite.transform.parent.GetComponent<Image>();
            if (ring == null || ring.sprite == null)
                return;

            ring.color = ring_color;
            ring.enabled = true;

            //El arte se encoge para dejar ver el aro (valores absolutos: no se acumulan al clonar)
            RectTransform art = equip_sprite.rectTransform;
            art.offsetMin = new Vector2(ring_width, ring_width);
            art.offsetMax = new Vector2(-ring_width, -ring_width);
        }

        private void Update()
        {
            if (equip != null)
            {
                target_alpha = focus ? 1f : 0f;
                focus = GameUI.IsOverRectTransform(canvas, rect);
            }
            else
            {
                target_alpha = 0f;
                focus = false;
            }

            if (equip_glow != null)
            {
                int player_id = GameClient.Get().GetPlayerID();
                Color ccolor = player_id == equip.player_id ? glow_ally : glow_enemy;
                float calpha = Mathf.MoveTowards(equip_glow.color.a, target_alpha * ccolor.a, 4f * Time.deltaTime);
                equip_glow.color = new Color(ccolor.r, ccolor.g, ccolor.b, calpha);
            }
        }

        public void SetEquip(Card equip)
        {
            if (equip != null)
            {
                this.equip = equip;
                equip_sprite.sprite = equip.CardData.GetBoardArt(equip.VariantData);
                equip_hp.text = equip.GetHP().ToString();
                ShowMultiplier(equip.card_id == "equip_impacto_devastador");

                if (!gameObject.activeSelf)
                    gameObject.SetActive(true);
            }
            else
            {
                Hide();
            }
        }

        private void ShowMultiplier(bool visible)
        {
            if (visible && multiplier_label == null)
                multiplier_label = CreateMultiplierLabel(transform, 24f);
            if (multiplier_label != null && multiplier_label.gameObject.activeSelf != visible)
                multiplier_label.gameObject.SetActive(visible);
        }

        //Texto blanco con borde negro fino. Se dibuja a triple resolucion y se reduce para que no salga borroso
        private Text CreateMultiplierLabel(Transform parent, float size)
        {
            const float res = 3f;
            GameObject go = new GameObject("Multiplier", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size * 3f, size * 2f) * res;
            rt.localScale = Vector3.one / res;

            Text text = go.GetComponent<Text>();
            text.font = equip_hp.font;
            text.fontSize = Mathf.RoundToInt(size * res);
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = "x2";

            Outline outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(1f, -1f) * (size * 0.03f * res);
            return text;
        }

        //Al atacar con el equipo: "x2" grande sobre la carta atacante
        private void OnAttackStart(Card attacker, Card target)
        {
            if (equip == null || attacker == null || equip.card_id != "equip_impacto_devastador")
                return;
            if (!attacker.equipped_uids.Contains(equip.uid))
                return;

            //Cuelga de la carta (no del circulo) para que siga visible cuando el equipo se descarta
            Text popup = CreateMultiplierLabel(transform.parent, 72f);
            popup.name = "MultiplierPopup";
            popup.transform.SetAsLastSibling();
            popup.gameObject.AddComponent<EquipMultiplierPopup>();
        }

        void OnEnable()
        {
            GameClient client = GameClient.Get();
            if (client != null)
                client.onAttackStart += OnAttackStart;
        }

        public void Hide()
        {
            this.equip = null;
            focus = false;
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        public bool IsFocus()
        {
            return equip != null && focus;
        }

        public Card GetCard()
        {
            return equip;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            focus = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            focus = false;
        }

        void OnDisable()
        {
            focus = false;
            GameClient client = GameClient.Get();
            if (client != null)
                client.onAttackStart -= OnAttackStart;
        }
    }

    /// <summary>Animacion del "x2": aparece de golpe, se mantiene y se desvanece subiendo.</summary>
    public class EquipMultiplierPopup : MonoBehaviour
    {
        private const float duration = 1.4f;

        private Text text;
        private Outline outline;
        private Vector3 base_scale;
        private float timer = 0f;

        void Start()
        {
            text = GetComponent<Text>();
            outline = GetComponent<Outline>();
            base_scale = transform.localScale;
        }

        void Update()
        {
            timer += Time.deltaTime;

            float appear = Mathf.Clamp01(timer / 0.2f);
            transform.localScale = base_scale * Mathf.Lerp(2f, 1f, appear);

            float fade = Mathf.Clamp01((duration - timer) / 0.4f);
            text.color = new Color(1f, 1f, 1f, fade);
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f * fade);
            if (timer > duration - 0.4f)
                ((RectTransform)transform).anchoredPosition += new Vector2(0f, 60f * Time.deltaTime);

            if (timer >= duration)
                Destroy(gameObject);
        }
    }
}
