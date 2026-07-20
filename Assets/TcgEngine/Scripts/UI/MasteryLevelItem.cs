using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TcgEngine.UI
{
    /// <summary>
    /// Fila de nivel dentro de una sección de tier en MasteryPanel.
    ///
    /// Estados visuales:
    ///   Locked    — nivel no alcanzado aún (atenuado)
    ///   Reached   — nivel alcanzado, recompensa pendiente de reclamar
    ///   Claimed   — recompensa ya reclamada (checkmark visible)
    ///   Current   — nivel actual del jugador (resaltado)
    /// </summary>
    public class MasteryLevelItem : MonoBehaviour
    {
        [Header("UI")]
        public TMP_Text   level_label;      // "Nv. 7"
        public TMP_Text   reward_label;     // placeholder — "???" o nombre de recompensa
        public Button     btn_claim;        // "Reclamar"
        public TMP_Text   btn_claim_label;
        public Image      check_icon;       // visible cuando claimed
        public Image      bg_image;         // para colorear según estado

        [Header("Colores de estado")]
        public Color color_locked   = new Color(0.25f, 0.25f, 0.25f, 1f);
        public Color color_reached  = new Color(0.85f, 0.75f, 0.30f, 1f);
        public Color color_current  = new Color(0.40f, 0.80f, 0.40f, 1f);
        public Color color_claimed  = new Color(0.35f, 0.35f, 0.35f, 1f);

        private int    _level;
        private string _card_id;

        public enum ItemState { Locked, Current, Reached, Claimed }

        // ── API ───────────────────────────────────────────────────────────

        public void Setup(int level, string card_id)
        {
            _level   = level;
            _card_id = card_id;

            if (level_label != null)
                level_label.text = $"Nv. {level}";

            if (reward_label != null)
                reward_label.text = GetRewardText(level);

            Refresh();
        }

        public void Refresh()
        {
            UserData udata       = Authenticator.Get()?.UserData;
            int      cur_level   = udata?.GetMasteryLevel(_card_id) ?? 0;
            bool     claimed     = IsClaimed(udata);

            ItemState state;
            if (claimed)                  state = ItemState.Claimed;
            else if (_level == cur_level) state = ItemState.Current;
            else if (_level < cur_level)  state = ItemState.Reached;
            else                          state = ItemState.Locked;

            ApplyState(state);
        }

        private void ApplyState(ItemState state)
        {
            bool can_claim = (state == ItemState.Reached);

            if (bg_image != null)
            {
                bg_image.color = state switch
                {
                    ItemState.Locked  => color_locked,
                    ItemState.Current => color_current,
                    ItemState.Reached => color_reached,
                    _                 => color_claimed,
                };
            }

            if (btn_claim != null)
            {
                btn_claim.gameObject.SetActive(state != ItemState.Locked && state != ItemState.Claimed);
                btn_claim.interactable = can_claim;
            }

            if (btn_claim_label != null)
                btn_claim_label.text = can_claim ? "Reclamar" : "Reclamado";

            if (check_icon != null)
                check_icon.gameObject.SetActive(state == ItemState.Claimed);
        }

        public void OnClickClaim()
        {
            // Placeholder — lógica de recompensa por definir
            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null) return;

            int cur_level = udata.GetMasteryLevel(_card_id);
            if (_level >= cur_level) return; // no alcanzado

            MarkClaimed(udata);
            _ = Authenticator.Get().SaveUserData();
            Refresh();

            Debug.Log($"[Mastery] Reclamado nivel {_level} de {_card_id} (recompensa: placeholder)");
        }

        // ── Claimed tracking (almacenado en rewards como "mastery_{card}_{level}") ──

        private bool IsClaimed(UserData udata)
        {
            return udata != null && udata.HasReward(ClaimKey());
        }

        private void MarkClaimed(UserData udata)
        {
            udata?.AddReward(ClaimKey());
        }

        private string ClaimKey() => $"mastery_{_card_id}_{_level}";

        // ── Reward placeholder ────────────────────────────────────────────

        private static string GetRewardText(int level)
        {
            // Hitos de skin (niveles múltiplos de 6)
            if (level % 6 == 0) return $"[Skin {level / 6}]";
            // Patrón WC / Frame alternando
            return (level % 2 == 0) ? "WildCoins" : "Marco (elemento)";
        }
    }
}
