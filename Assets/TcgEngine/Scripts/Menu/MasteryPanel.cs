using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.UI;
using TcgEngine.Client;
using TcgEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// Panel popup de maestría de una criatura.
    ///
    /// ── Jerarquía esperada en Unity ──────────────────────────────────────
    ///  MasteryPanel         [MasteryPanel + CanvasGroup]
    ///  ├── Overlay
    ///  └── Window
    ///      ├── Header
    ///      │   ├── MasteryBadge, ProgressBar, CreatureName, Btn_Cancel
    ///      ├── TabBar          [HLG — 5 TierTabButton]
    ///      └── ContentPanel    [VLG — 5 MasteryNodeRow]
    /// </summary>
    public class MasteryPanel : UIPanel
    {
        [Header("Cabecera")]
        public TMP_Text      creature_name;
        public MasteryIconUI mastery_badge;
        public MasteryBarUI  progress_bar;

        [Header("Pestañas")]
        public List<TierTabButton> tier_tabs = new();

        [Header("Filas de contenido (siempre 5)")]
        public List<MasteryNodeRow> content_rows = new();

        [Header("ProgressBar flotante")]
        [Tooltip("Desplazamiento horizontal a la izquierda de la fila activa (canvas units).")]
        public float progress_bar_left_offset = 150f;
        [Tooltip("Ajuste vertical fino (positivo = sube, negativo = baja).")]
        public float progress_bar_y_offset = 0f;

        // ── Estado ────────────────────────────────────────────────────────
        private CardData                    _card;
        private MasterySystem.MasteryTier   _active_tier = MasterySystem.MasteryTier.I;

        private static MasteryPanel _instance;
        public  static MasteryPanel Get() => _instance;

        // ── Lifecycle ─────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            _instance = this;
        }

        // ── API pública ───────────────────────────────────────────────────

        public void ShowForCard(CardData card)
        {
            if (card == null || !card.IsCharacter()) return;
            _card = card;
            Show();
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            RefreshAll();
        }

        // ── Pestañas ─────────────────────────────────────────────────────

        public void OnTabClicked(TierTabButton clicked)
        {
            _active_tier = clicked.tier;
            foreach (var t in tier_tabs)
                t.SetSelected(t == clicked);
            RefreshContentRows();
        }

        // ── Refresh ───────────────────────────────────────────────────────

        private void RefreshAll()
        {
            if (_card == null) return;

            if (creature_name != null)
                creature_name.text = _card.title.ToUpper();

            UserData udata = Authenticator.Get()?.UserData;
            int   level = udata?.GetMasteryLevel(_card.id) ?? 0;
            float prog  = udata?.GetMasteryProgress(_card.id) ?? 0f;

            if (mastery_badge != null) mastery_badge.SetMastery(level);
            if (progress_bar  != null) progress_bar.SetProgress(prog);

            AutoSelectCurrentTier(level);
        }

        private void AutoSelectCurrentTier(int level)
        {
            //Si hay algo por reclamar se abre ese tier; si no, el que lleva la criatura
            int pending = GetFirstPendingLevel(MasterySystem.MasteryTier.None);
            _active_tier = MasterySystem.GetTier(pending > 0 ? pending : level);
            if (_active_tier == MasterySystem.MasteryTier.None)
                _active_tier = MasterySystem.MasteryTier.I;

            foreach (var t in tier_tabs)
                t.SetSelected(t.tier == _active_tier);

            RefreshPendingTabs();
            RefreshContentRows();
        }

        public void RefreshPendingTabs()
        {
            if (_card == null) return;

            foreach (var t in tier_tabs)
                t.SetPending(GetFirstPendingLevel(t.tier) > 0);
        }

        //Primer nivel sin reclamar de un tier (None = de cualquiera). 0 si no queda ninguno.
        private int GetFirstPendingLevel(MasterySystem.MasteryTier tier)
        {
            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null || _card == null) return 0;

            int level = udata.GetMasteryLevel(_card.id);
            for (int i = 1; i <= level; i++)
            {
                bool in_tier = tier == MasterySystem.MasteryTier.None || MasterySystem.GetTier(i) == tier;
                if (in_tier && MasterySystem.HasRewardAt(i) && !udata.HasReward($"mastery_{_card.id}_{i}"))
                    return i;
            }
            return 0;
        }

        private void RefreshContentRows()
        {
            if (_card == null) return;

            int tier_start = GetTierStart(_active_tier);

            for (int i = 0; i < content_rows.Count; i++)
            {
                int level = tier_start + i + 1;
                content_rows[i].gameObject.SetActive(true);
                content_rows[i].Setup(level, _card.id, _active_tier);
            }

            StartCoroutine(PositionProgressBarNextFrame());
        }

        private System.Collections.IEnumerator PositionProgressBarNextFrame()
        {
            yield return null;
            PositionProgressBar();
        }

        private void PositionProgressBar()
        {
            if (progress_bar == null) return;

            UserData udata     = Authenticator.Get()?.UserData;
            int      cur_level = udata?.GetMasteryLevel(_card?.id) ?? 0;

            MasterySystem.MasteryTier creature_tier = MasterySystem.GetTier(cur_level);
            if (creature_tier == MasterySystem.MasteryTier.None)
                creature_tier = MasterySystem.MasteryTier.I;

            if (_active_tier != creature_tier)
            {
                progress_bar.Hide();
                return;
            }

            MasteryNodeRow targetRow = null;
            foreach (var row in content_rows)
            {
                if (cur_level < row.Level) { targetRow = row; break; }
            }

            if (targetRow == null)
            {
                progress_bar.Hide();
                return;
            }

            progress_bar.Show();

            RectTransform barRT = (RectTransform)progress_bar.transform;
            RectTransform rowRT = (RectTransform)targetRow.transform;

            // ProgressBar debe ser hijo de ContentPanel (igual que las filas).
            // Así comparten el mismo espacio de coordenadas y anchoredPosition funciona directamente.
            barRT.anchoredPosition = new Vector2(
                rowRT.anchoredPosition.x - progress_bar_left_offset,
                rowRT.anchoredPosition.y + progress_bar_y_offset
            );
        }

        // ── Helpers ───────────────────────────────────────────────────────

        private static int GetTierStart(MasterySystem.MasteryTier tier)
        {
            int idx = MasterySystem.GetTierIndex(tier);
            if (idx < 0) return MasterySystem.MAX_LEVEL; // Master: levels 25+
            return idx * MasterySystem.LEVELS_PER_TIER + 1;
        }

        // ── Botones ───────────────────────────────────────────────────────

        public void OnClickClose()   => Hide();
        public void OnClickOverlay() => Hide();
    }
}
