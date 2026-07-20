using System.Collections;
using System.Collections.Generic;
using TcgEngine.Client;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    public class EndGamePanel : UIPanel
    {
        public Text winner_text;
        public Image winner_glow;

        public Text player_name;
        public Text other_name;
        public Image player_avatar;
        public Image other_avatar;

        public Text coins_text;
        public Text xp_text;

        [Header("XP Breakdown (Solo)")]
        public Text xp_base_text;
        public Text xp_creatures_text;
        public Text xp_bonus_text;

        [Header("XP Bar")]
        public GameObject      xp_bar_container;  // el XpBar raíz — se oculta hasta el TOTAL
        public Image           xp_bar_fill;
        public RectTransform   xp_bar_rail;
        public RectTransform   xp_bar_glow;
        public TextMeshProUGUI xp_bar_level_text;

        [Header("Level Up")]
        public GameObject      level_up_panel;
        public TextMeshProUGUI level_up_text;

        [Header("Continue Button")]
        public CanvasGroup quit_cg;

        [Header("Icons")]
        public Image      wc_icon;
        public GameObject coins_row;

        // ── State ──────────────────────────────────────────────────────────────
        private bool  reward_loaded = false;
        private float timer         = 0f;

        private int   target_coins  = 0;
        private int   target_xp     = 0;
        private float coins         = 0;
        private float xp            = 0;
        private int   last_winner_id = -1;
        private int   pending_coins  = 0;   // se aplica al final de la coroutine
        private bool  coins_by_coroutine = false;

        private float coins_pop_timer = -1f;
        private const float COINS_POP_DUR = 0.45f;

        private bool blink_quit      = false;
        private bool level_up_closed = false;

        private static EndGamePanel _instance;

        // ── Unity lifecycle ────────────────────────────────────────────────────
        protected override void Awake()
        {
            base.Awake();
            _instance = this;
        }

        protected override void Start()
        {
            base.Start();
            coins_text.text = "";
            xp_text.text    = "";
        }

        protected override void Update()
        {
            base.Update();

            if (!reward_loaded && IsVisible())
            {
                timer += Time.deltaTime;
                if (timer > 1f) { timer = 0f; RefreshRewards(); }
            }

            if (reward_loaded)
            {
                // ── Coins counter ──────────────────────────────────────────────
                coins = Mathf.MoveTowards(coins, target_coins, 2000f * Time.deltaTime);
                int    coins_int = Mathf.RoundToInt(coins);
                bool   is_solo   = GameClient.game_settings.game_type == GameType.Solo;
                string unit      = is_solo ? "WildCoins" : "coins";

                bool had_text = !string.IsNullOrEmpty(coins_text.text);

                if (coins_int > 0)
                    coins_text.text = "+" + coins_int + " " + unit;
                else if (coins_int < 0)
                    coins_text.text = "−" + Mathf.Abs(coins_int) + " " + unit;
                else
                    coins_text.text = "";

                // Pop-in la primera vez
                if (!had_text && !string.IsNullOrEmpty(coins_text.text) && coins_pop_timer < 0f)
                {
                    coins_pop_timer = 0f;
                    coins_text.transform.localScale = Vector3.zero;
                }
                if (coins_pop_timer >= 0f)
                {
                    coins_pop_timer += Time.deltaTime;
                    float t = Mathf.Clamp01(coins_pop_timer / COINS_POP_DUR);
                    coins_text.transform.localScale = Vector3.one * EaseOutBack(t, 0f, 1f);
                    if (t >= 1f) coins_pop_timer = -1f;
                }
                else if (Mathf.Abs(coins - target_coins) > 0.5f && target_coins != 0)
                    coins_text.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.time * 14f));
                else
                    coins_text.transform.localScale = Vector3.one;

                // coins_row: la coroutine lo controla en modo Solo; Update en otros modos
                if (!coins_by_coroutine && coins_row != null)
                    coins_row.SetActive(coins_int != 0);

                // ── XP counter ─────────────────────────────────────────────────
                xp = Mathf.MoveTowards(xp, target_xp, 500f * Time.deltaTime);
                int xp_int = Mathf.RoundToInt(xp);
                xp_text.text = xp_int > 0 ? ("TOTAL: +" + xp_int + " xp") : "";

                // ── XP bar — sincronizada con el contador ──────────────────────
                if (xp_bar_fill != null)
                {
                    RewardManager  rm = RewardManager.Get();
                    ProgressionData pd = ProgressionData.Get();
                    if (rm != null && pd != null)
                    {
                        int actual_xp = rm.xp_before + xp_int;
                        int lvl       = LevelForXP(actual_xp, pd);
                        float fill    = FillForXP(actual_xp, lvl, pd);
                        xp_bar_fill.fillAmount = fill;

                        if (xp_bar_level_text != null)
                        {
                            int xp_start_lvl = XpAtLevelStart(lvl, pd);
                            int xp_needed    = pd.GetXpForLevel(lvl);
                            int xp_in_lvl    = actual_xp - xp_start_lvl;
                            int pct          = Mathf.RoundToInt(fill * 100f);
                            xp_bar_level_text.text =
                                $"Nv.{lvl}   {xp_in_lvl:N0} / {xp_needed:N0} XP ({pct}%)";
                        }

                        // Glow en el extremo del fill — posicionado en world space
                        if (xp_bar_glow != null)
                        {
                            bool moving = Mathf.Abs(xp - target_xp) > 1f && xp_int > 0;
                            xp_bar_glow.gameObject.SetActive(moving);
                            if (moving)
                            {
                                Vector3[] corners = new Vector3[4];
                                xp_bar_fill.rectTransform.GetWorldCorners(corners);
                                // corners: 0=bot-left 1=top-left 2=top-right 3=bot-right
                                Vector3 leftCenter  = (corners[0] + corners[1]) * 0.5f;
                                Vector3 rightCenter = (corners[2] + corners[3]) * 0.5f;
                                xp_bar_glow.position = Vector3.Lerp(leftCenter, rightCenter, fill);
                            }
                        }
                    }
                }
            }

            // Parpadeo del botón CONTINUAR
            if (blink_quit && quit_cg != null)
                quit_cg.alpha = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        }

        // ── Panel setup ────────────────────────────────────────────────────────
        private void RefreshPanel(int winner)
        {
            Game data    = GameClient.Get().GetGameData();
            Player pwinner  = data.GetPlayer(winner);
            Player player   = GameClient.Get().GetPlayer();
            Player oplayer  = GameClient.Get().GetOpponentPlayer();

            player_name.text = Authenticator.Get()?.UserData?.username ?? player.username;
            other_name.text  = oplayer.username;

            AvatarData avat1 = AvatarData.Get(player.avatar);
            if (avat1 == null) { UserData u = Authenticator.Get()?.UserData; if (u != null) avat1 = AvatarData.Get(u.avatar); }
            if (avat1 == null && AvatarData.GetAll().Count > 0) avat1 = AvatarData.GetAll()[0];
            if (avat1 != null) player_avatar.sprite = avat1.avatar;

            bool is_solo = GameClient.game_settings.game_type == GameType.Solo;
            if (is_solo)
            {
                string exclude_id = avat1 != null ? avat1.id : "";
                List<AvatarData> candidates = new List<AvatarData>();
                foreach (AvatarData a in AvatarData.GetAll())
                    if (a.id != exclude_id && a.avatar != null) candidates.Add(a);
                AvatarData avat2 = candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
                if (avat2 != null) other_avatar.sprite = avat2.avatar;
            }
            else
            {
                AvatarData avat2 = AvatarData.Get(oplayer.avatar);
                if (avat2 != null) other_avatar.sprite = avat2.avatar;
            }

            if (pwinner != null && pwinner == player)  winner_text.text = "VICTORIA";
            else if (pwinner != null)                  winner_text.text = "DERROTA";
            else                                        winner_text.text = "EMPATE";

            if (pwinner == player)  winner_glow.rectTransform.anchoredPosition = player_avatar.rectTransform.anchoredPosition;
            if (pwinner == oplayer) winner_glow.rectTransform.anchoredPosition = other_avatar.rectTransform.anchoredPosition;
            winner_glow.gameObject.SetActive(pwinner != null);
        }

        private async void RefreshRewards()
        {
            if (GameClient.game_settings.IsOnline())
            {
                string url = ApiClient.ServerURL + "/matches/" + GameClient.game_settings.game_uid;
                WebResponse res = await ApiClient.Get().SendGetRequest(url);
                if (res.success)
                {
                    reward_loaded = true;
                    MatchResponse match = ApiTool.JsonToObject<MatchResponse>(res.data);
                    string username = ApiClient.Get().Username.ToLower();
                    foreach (MatchDataResponse d in match.udata)
                        if (d.username.ToLower() == username) { target_coins = d.reward.coins; target_xp = d.reward.xp; }
                }
            }

            if (GameClient.game_settings.game_type == GameType.Adventure)
            {
                LevelData lvl = LevelData.Get(GameClient.game_settings.level);
                if (lvl != null && RewardManager.Get().IsRewardGained())
                {
                    target_coins = lvl.reward_coins;
                    target_xp    = lvl.reward_xp;
                    reward_loaded = true;
                }
            }

            if (GameClient.game_settings.game_type == GameType.Solo)
            {
                Player player   = GameClient.Get().GetPlayer();
                bool is_draw    = (last_winner_id == -1);
                bool player_won = !is_draw && (player != null && last_winner_id == player.player_id);
                int  ai_level   = GameClient.ai_settings.ai_level;
                pending_coins   = is_draw ? 0 : RewardManager.GetSoloWildcoins(ai_level, player_won);
                // target_coins se asigna al final de ShowXPBreakdown
                reward_loaded   = true;
            }
        }

        public void ShowEnd(int winner)
        {
            last_winner_id     = winner;
            reward_loaded      = false;
            coins              = 0;
            xp                 = 0;
            target_coins       = 0;
            target_xp          = 0;
            pending_coins      = 0;
            coins_by_coroutine = false;
            coins_pop_timer    = -1f;
            blink_quit         = false;
            coins_text.transform.localScale = Vector3.one;

            if (xp_base_text)      { xp_base_text.text      = ""; xp_base_text.gameObject.SetActive(false); }
            if (xp_creatures_text) { xp_creatures_text.text  = ""; xp_creatures_text.gameObject.SetActive(false); }
            if (xp_bonus_text)     { xp_bonus_text.text      = ""; xp_bonus_text.gameObject.SetActive(false); }
            if (xp_text)             xp_text.text             = "";
            if (coins_row != null)   coins_row.SetActive(false);
            if (xp_bar_fill != null)      xp_bar_fill.fillAmount = 0f;
            if (xp_bar_container != null) xp_bar_container.SetActive(false);
            if (level_up_panel != null) level_up_panel.SetActive(false);
            level_up_closed = false;
            if (quit_cg != null)   { quit_cg.alpha = 0f; quit_cg.interactable = false; quit_cg.blocksRaycasts = false; }

            RefreshPanel(winner);
            RefreshRewards();
            Show();

            if (GameClient.game_settings.game_type == GameType.Solo)
            {
                coins_by_coroutine = true;
                StartCoroutine(ShowXPBreakdown());
            }
        }

        // ── XP breakdown coroutine ─────────────────────────────────────────────
        private IEnumerator ShowXPBreakdown()
        {
            RewardManager rm = RewardManager.Get();
            if (rm == null) { ShowContinueButton(); yield break; }

            float waited = 0f;
            while (!rm.IsRewardGained() && waited < 3f) { waited += Time.deltaTime; yield return null; }

            if (!rm.IsRewardGained())
                Debug.LogWarning("[EndGamePanel] Timeout esperando RewardManager.IsRewardGained() — xp_before quedará en su valor por defecto (probablemente 0).");

            const float delay = 1.0f;

            // 1. Base XP
            yield return new WaitForSeconds(delay);
            if (xp_base_text)
            {
                xp_base_text.text = $"Base:  +{rm.xp_breakdown_base} XP";
                xp_base_text.gameObject.SetActive(true);
                StartCoroutine(PopIn(xp_base_text.transform));
            }

            // 2. Criaturas vivas (siempre)
            yield return new WaitForSeconds(delay);
            if (xp_creatures_text)
            {
                xp_creatures_text.text = $"Criaturas vivas ({rm.xp_breakdown_creatures_count}):  +{rm.xp_breakdown_creatures} XP";
                xp_creatures_text.gameObject.SetActive(true);
                StartCoroutine(PopIn(xp_creatures_text.transform));
            }

            // 3. Arrancar TOTAL counter + barra simultáneamente
            yield return new WaitForSeconds(delay);
            int subtotal = rm.xp_breakdown_base + rm.xp_breakdown_creatures;
            target_xp = subtotal;
            if (xp_bar_container != null) xp_bar_container.SetActive(true);

            if (rm.xp_breakdown_first_win)
            {
                // Esperar a que el counter llegue al subtotal
                while (Mathf.Abs(xp - subtotal) > 1f) yield return null;

                // 4. Bonus primera victoria
                yield return new WaitForSeconds(delay);
                if (xp_bonus_text)
                {
                    xp_bonus_text.text = $"Primera del día  ×{rm.xp_breakdown_multiplier}";
                    xp_bonus_text.gameObject.SetActive(true);
                    StartCoroutine(PopIn(xp_bonus_text.transform));
                }

                // 5. Multiplicar total
                yield return new WaitForSeconds(delay);
                target_xp = rm.xp_breakdown_total;
                while (Mathf.Abs(xp - rm.xp_breakdown_total) > 1f) yield return null;
            }
            else
            {
                while (Mathf.Abs(xp - subtotal) > 1f) yield return null;
            }

            // Comprobar level-up
            ProgressionData pd = ProgressionData.Get();
            if (pd != null)
            {
                int level_before = LevelForXP(rm.xp_before, pd);
                int level_after  = LevelForXP(rm.xp_before + rm.xp_breakdown_total, pd);
                if (level_after > level_before && level_up_panel != null)
                {
                    yield return new WaitForSeconds(0.4f);
                    if (level_up_text != null)
                        level_up_text.text = $"NIVEL {level_after}";
                    level_up_closed = false;
                    level_up_panel.SetActive(true);
                    while (!level_up_closed) yield return null;
                }
            }

            // 6. WildCoins
            yield return new WaitForSeconds(0.3f);
            target_coins = pending_coins;
            if (coins_row != null) coins_row.SetActive(true);

            // Esperar a que el counter de coins termine (~1.5s es suficiente para la mayoría)
            yield return new WaitForSeconds(1.5f);

            // 7. CONTINUAR
            ShowContinueButton();
        }

        private void ShowContinueButton()
        {
            if (quit_cg == null) return;
            quit_cg.interactable   = true;
            quit_cg.blocksRaycasts = true;
            blink_quit             = true;
        }

        // ── Helpers de nivel ───────────────────────────────────────────────────
        private static int LevelForXP(int xp, ProgressionData pd)
        {
            int level = 1, cumulative = 0;
            while (true)
            {
                int needed = pd.GetXpForLevel(level);
                if (cumulative + needed > xp) return level;
                cumulative += needed;
                level++;
                if (level > 9999) return level;
            }
        }

        private static int XpAtLevelStart(int level, ProgressionData pd)
        {
            int cumulative = 0;
            for (int i = 1; i < level; i++) cumulative += pd.GetXpForLevel(i);
            return cumulative;
        }

        private static float FillForXP(int xp, int level, ProgressionData pd)
        {
            int cumulative = XpAtLevelStart(level, pd);
            int needed     = pd.GetXpForLevel(level);
            if (needed <= 0) return 1f;
            return Mathf.Clamp01((xp - cumulative) / (float)needed);
        }

        private IEnumerator PopIn(Transform t)
        {
            t.localScale = Vector3.zero;
            float dur = 0.35f, elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                t.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01(elapsed / dur), 0f, 1f);
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        private static float EaseOutBack(float t, float from, float to)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float ease = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            return Mathf.LerpUnclamped(from, to, ease);
        }

        public void OnClickCloseLevelUp()
        {
            if (level_up_panel != null) level_up_panel.SetActive(false);
            level_up_closed = true;
        }

        public void OnClickQuit()
        {
            GameUI.Get().OnClickQuit();
        }

        public static EndGamePanel Get()
        {
            return _instance;
        }
    }
}
