using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine;

namespace TcgEngine.UI
{
    public class TierTabButton : MonoBehaviour
    {
        [Header("Tier")]
        public MasterySystem.MasteryTier tier;

        [Header("Refs")]
        public Image    tab_bg;
        public TMP_Text tab_label;

        [Header("Colores")]
        public Color color_selected = new Color(1f, 1f, 1f, 0.25f);
        public Color color_normal   = new Color(1f, 1f, 1f, 0.05f);

        private void Awake()
        {
            Button btn = GetComponentInChildren<Button>();
            if (btn != null)
                btn.onClick.AddListener(OnClick);

            if (tab_label != null)
                tab_label.text = tier == MasterySystem.MasteryTier.Master
                    ? "MASTER"
                    : $"TIER {MasterySystem.GetRomanNumeral(tier)}";
        }

        public void OnClick()
        {
            MasteryPanel.Get()?.OnTabClicked(this);
        }

        private Image pending_dot;

        /// <summary>Punto rojo si en este tier queda alguna recompensa por reclamar</summary>
        public void SetPending(bool pending)
        {
            if (pending_dot == null)
                pending_dot = ShopStyle.CreateDot(transform, new Vector2(-12f, -10f), 18f);
            pending_dot.gameObject.SetActive(pending);
        }

        public void SetSelected(bool selected)
        {
            if (tab_bg != null)
                tab_bg.color = selected ? color_selected : color_normal;
        }
    }
}
