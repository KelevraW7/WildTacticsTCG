using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// Sección colapsable de tier en MasteryPanel.
    /// El header es clickable; al abrirse cierra las demás secciones vía MasteryPanel.
    /// </summary>
    public class TierSectionUI : MonoBehaviour
    {
        [Header("Tier")]
        public MasterySystem.MasteryTier tier;

        [Header("Header")]
        public Image    header_bg;
        public TMP_Text tier_label;
        public Image    arrow;

        [Header("Body")]
        public GameObject          tier_body;
        public List<MasteryNodeRow> node_rows = new();

        private bool _open = false;

        // ── Setup ─────────────────────────────────────────────────────────

        public void SetupRows(string card_id)
        {
            int tier_start = GetTierStart();

            for (int i = 0; i < node_rows.Count; i++)
            {
                int level = tier_start + i + 1;
                node_rows[i].Setup(level, card_id, tier);
            }

            if (header_bg != null)
            {
                Color c = MasterySystem.GetTierColor(tier);
                c.a = 0.25f;
                header_bg.color = c;
            }

            if (tier_label != null)
                tier_label.text = tier == MasterySystem.MasteryTier.Master
                    ? "MASTER"
                    : $"TIER {MasterySystem.GetRomanNumeral(tier)}";
        }

        public void RefreshRows()
        {
            foreach (var row in node_rows)
                row.Refresh();
        }

        // ── Acordeón ─────────────────────────────────────────────────────

        public void SetOpen(bool open)
        {
            _open = open;
            if (tier_body != null)
                tier_body.SetActive(open);
            if (arrow != null)
                arrow.transform.localRotation = Quaternion.Euler(0f, 0f, open ? 180f : 0f);
        }

        public bool IsOpen() => _open;

        public void OnClickHeader() { }

        // ── Helpers ───────────────────────────────────────────────────────

        private int GetTierStart()
        {
            int idx = MasterySystem.GetTierIndex(tier);
            if (idx < 0) return MasterySystem.MAX_LEVEL; // Master
            return idx * MasterySystem.LEVELS_PER_TIER + 1;
        }
    }
}
