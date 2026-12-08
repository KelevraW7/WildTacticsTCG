using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine;

namespace TcgEngine.UI
{
    public class MasteryNodeRow : MonoBehaviour
    {
        [Header("Refs")]
        public Image    node_gem_bg;    // siempre visible — Empty del tier
        public Image    node_gem_glow;  // overlay encima — Glow, solo si reached
        public TMP_Text reward_label;
        public Button   claim_button;
        public Image    check_icon;

        [Header("Sprites por tier (índice 0=I, 1=II, 2=III, 3=IV)")]
        public Sprite[] gem_sprites_empty  = new Sprite[4];
        public Sprite[] gem_sprites_filled = new Sprite[4];

        private int                        _level;
        private string                     _card_id;
        private MasterySystem.MasteryTier  _tier;

        public int Level => _level;

        // ── API ───────────────────────────────────────────────────────────

        public void Setup(int level, string card_id, MasterySystem.MasteryTier tier)
        {
            _level   = level;
            _card_id = card_id;
            _tier    = tier;
            Refresh();
        }

        public void Refresh()
        {
            UserData udata     = Authenticator.Get()?.UserData;
            int      cur_level = udata?.GetMasteryLevel(_card_id) ?? 0;
            bool     reached   = cur_level >= _level;
            bool     available = MasterySystem.IsRewardAvailable(CardData.Get(_card_id), _level);
            bool     claimed   = available && IsClaimed(udata);

            int tIdx = MasterySystem.GetTierIndex(_tier);

            if (node_gem_bg != null)
            {
                Sprite spr = (tIdx >= 0 && tIdx < gem_sprites_empty.Length) ? gem_sprites_empty[tIdx] : null;
                if (spr != null) node_gem_bg.sprite = spr;
            }

            if (node_gem_glow != null)
            {
                Sprite spr = (tIdx >= 0 && tIdx < gem_sprites_filled.Length) ? gem_sprites_filled[tIdx] : null;
                if (spr != null) node_gem_glow.sprite = spr;
                node_gem_glow.gameObject.SetActive(reached);
            }

            if (reward_label != null)
                reward_label.text = GetRewardText(_card_id, _level);

            if (claim_button != null)
            {
                //Nivel alcanzado pero sin premio todavía: el botón se ve apagado
                claim_button.gameObject.SetActive(reached && !claimed);
                claim_button.interactable = available;

                CanvasGroup group = claim_button.GetComponent<CanvasGroup>();
                if (group == null)
                    group = claim_button.gameObject.AddComponent<CanvasGroup>();
                group.alpha = available ? 1f : 0.4f;
            }

            //El tick ocupa el sitio del botón de reclamar
            if (claimed && check_icon == null && claim_button != null)
                check_icon = CreateCheck(claim_button.transform.parent);
            if (check_icon != null)
                check_icon.gameObject.SetActive(claimed);
        }

        public void OnClickClaim()
        {
            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null) return;

            if (udata.GetMasteryLevel(_card_id) < _level) return;
            if (IsClaimed(udata)) return;
            if (!MasterySystem.IsRewardAvailable(CardData.Get(_card_id), _level)) return;

            MarkClaimed(udata);
            udata.coins += MasterySystem.GetCoinReward(_level);
            _ = Authenticator.Get().SaveUserData();
            Refresh();

            //Avisos de la colección que hay detrás
            PokedexPanel.Get()?.OnRewardsChanged();

            CardSkinData skin = GetSkinReward(_card_id, _level);
            if (skin != null)
                SkinWindow.ShowUnlocked(GetComponentInParent<Canvas>().rootCanvas.transform, skin);

            Debug.Log($"[Mastery] Reclamado nivel {_level} de {_card_id}");
        }

        // ── Helpers ───────────────────────────────────────────────────────

        private bool   IsClaimed(UserData u)  => u != null && u.HasReward(ClaimKey());
        private void   MarkClaimed(UserData u) => u?.AddReward(ClaimKey());
        private string ClaimKey()              => MasterySystem.GetClaimKey(_card_id, _level);

        private static Image CreateCheck(Transform parent)
        {
            Image check = ShopStyle.CreateImage("Check", parent, Vector2.zero, new Vector2(38f, 38f), ShopStyle.CheckCircle());
            check.preserveAspect = true;
            check.raycastTarget = false;
            LayoutElement size = check.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.preferredHeight = 38f;
            return check;
        }

        private static CardSkinData GetSkinReward(string card_id, int level)
        {
            return MasterySystem.IsSkinLevel(level) ? CardData.Get(card_id)?.GetMasterySkin(level) : null;
        }

        private static string GetRewardText(string card_id, int level)
        {
            CardSkinData skin = GetSkinReward(card_id, level);
            if (skin != null)
                return skin.title;

            int coins = MasterySystem.GetCoinReward(level);
            return coins > 0 ? coins + " WildCoins" : "Próximamente";
        }
    }
}
