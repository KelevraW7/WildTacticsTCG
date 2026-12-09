using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using TcgEngine;

namespace TcgEngine.Client
{
    /// <summary>
    /// Grants rewards after a game ends.
    ///
    /// Adventure mode: one-time card/pack/coin rewards per level (existing logic).
    ///
    /// Solo mode — wildcoins per result and difficulty:
    ///   Fácil       (ai_level 0)   : +10 win  /  0 loss
    ///   Medio       (ai_level 1-5) : +25 win  /  0 loss
    ///   Competitivo (ai_level 6+)  : +100 win / -50 loss  (floor at 0)
    /// </summary>
    public class RewardManager : MonoBehaviour
    {
        private bool reward_gained = false;

        // Desglose de XP de la última partida Solo — leído por EndGamePanel
        public int  xp_breakdown_base       { get; private set; }
        public int  xp_breakdown_creatures  { get; private set; }
        public int  xp_breakdown_creatures_count { get; private set; }
        public bool xp_breakdown_first_win  { get; private set; }
        public int  xp_breakdown_multiplier { get; private set; }
        public int  xp_breakdown_total      { get; private set; }
        public int  xp_before               { get; private set; }  // XP antes de aplicar recompensa

        private static RewardManager instance;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogWarning("[RewardManager] Instancia duplicada detectada, destruyendo la nueva.");
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void Start()
        {
            GameClient.Get().onGameEnd += OnGameEnd;
            LogAuthIdentity("Start");
        }

        private static void LogAuthIdentity(string tag)
        {
            TcgNetwork net = TcgNetwork.Get();
            Authenticator auth = Authenticator.Get();
            UserData u = auth?.UserData;
            Debug.Log($"[RewardManager] Identity@{tag} — TcgNetwork instanceId={net?.GetInstanceID()} Auth={auth?.GetType().Name}#{auth?.GetHashCode()} UserData={(u != null ? "OK xp=" + u.xp : "NULL")}");
        }

        void OnGameEnd(int winner)
        {
            LogAuthIdentity("OnGameEnd-entry");
            int player_id = GameClient.Get().GetPlayerID();

            // ── Adventure reward (existing) ──────────────────────────────────────
            if (GameClient.game_settings.game_type == GameType.Adventure && winner == player_id)
            {
                UserData udata = Authenticator.Get().UserData;
                LevelData level = LevelData.Get(GameClient.game_settings.level);
                if (level != null && !udata.HasReward(level.id) && !reward_gained)
                {
                    if (Authenticator.Get().IsTest())
                        GainRewardTest(level);
                    if (Authenticator.Get().IsApi())
                        GainRewardAPI(level);
                }
            }

            // ── Solo wildcoins reward ─────────────────────────────────────────────
            if (GameClient.game_settings.game_type == GameType.Solo && !reward_gained)
            {
                bool is_draw      = (winner == -1);
                bool player_won   = !is_draw && (winner == player_id);
                int  ai_level     = GameClient.ai_settings.ai_level;
                int  coins_delta  = is_draw ? 0 : GetSoloWildcoins(ai_level, player_won);

                // La partida terminó normalmente — limpiar flag de cierre forzado y guardar
                PlayerPrefs.DeleteKey("wt_competitive_pending");
                PlayerPrefs.Save();

                // Actualizar estadísticas de partida
                UpdateMatchStats(player_won, is_draw, ai_level);

                // XP: en empate, punto intermedio entre victoria y derrota
                int xp_base;
                if (is_draw)
                    xp_base = (GetSoloXP(ai_level, true) + GetSoloXP(ai_level, false)) / 2;
                else
                    xp_base = GetSoloXP(ai_level, player_won);

                // Bonus criaturas supervivientes (solo en victoria)
                int creatures_alive = 0;
                int xp_creatures    = 0;
                int xp_per_creature = ProgressionData.Get()?.xp_creature_alive ?? 3;
                if (player_won)
                {
                    creatures_alive = CountAliveCreatures(player_id);
                    xp_creatures    = creatures_alive * xp_per_creature;
                }

                int xp_delta = xp_base + xp_creatures;

                // Guardar desglose para EndGamePanel (se completa con multiplicador en GainSoloRewardsTest)
                xp_breakdown_base            = xp_base;
                xp_breakdown_creatures       = xp_creatures;
                xp_breakdown_creatures_count = creatures_alive;
                xp_breakdown_first_win       = false;
                xp_breakdown_multiplier      = 1;
                xp_breakdown_total           = xp_delta;

                string result = is_draw ? "Empate" : (player_won ? "Victoria" : "Derrota");
                Debug.Log($"[RewardManager] Solo {result} (ai_level {ai_level}): {(coins_delta >= 0 ? "+" : "")}{coins_delta} WC  |  +{xp_delta} XP  (criaturas vivas: {creatures_alive})");

                if (coins_delta != 0 || xp_delta != 0)
                {
                    try
                    {
                        GainSoloRewardsTest(coins_delta, xp_delta);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[RewardManager] Excepcion al aplicar recompensa Solo (coins={coins_delta}, xp={xp_delta}): {e}");
                    }
                }
            }
        }

        // ── Match stats + Avatar unlocks ──────────────────────────────────────────

        /// <summary>
        /// Actualiza victorias/partidas en UserData y comprueba si se deben
        /// desbloquear avatares automáticamente por estadísticas.
        /// </summary>
        private async void UpdateMatchStats(bool player_won, bool is_draw, int ai_level)
        {
            UserData udata = Authenticator.Get()?.UserData;
            int retries = 0;
            while (udata == null && retries < 30)
            {
                await Task.Yield();
                udata = Authenticator.Get()?.UserData;
                retries++;
            }
            if (udata == null)
            {
                Debug.LogError($"[RewardManager] UpdateMatchStats: UserData sigue siendo null tras {retries} reintentos, no se actualizan estadísticas.");
                return;
            }

            udata.matches++;
            bool is_competitive = ai_level >= 10;
            if (is_draw)
            {
                udata.draws++;
                if (is_competitive)
                    udata.competitive_draws++;
            }
            else if (player_won)
            {
                udata.victories++;
                if (is_competitive)
                    udata.competitive_victories++;
            }
            else
            {
                udata.defeats++;
                if (is_competitive)
                    udata.competitive_defeats++;
            }

            // Comprobar desbloqueos de avatares por estadísticas
            bool any_unlocked = false;
            foreach (AvatarData adata in AvatarData.GetAll())
            {
                if (adata.unlock_type == AvatarUnlockType.Default) continue;
                if (adata.unlock_type == AvatarUnlockType.Shop)    continue;
                if (udata.HasAvatar(adata.id))                     continue;
                if (adata.ShouldAutoUnlock(udata))
                {
                    udata.AddAvatar(adata.id);
                    Debug.Log($"[RewardManager] Avatar desbloqueado: {adata.id}");
                    any_unlocked = true;
                }
            }

            if (any_unlocked || player_won || is_draw)
                await Authenticator.Get().SaveUserData();
        }

        // ── Wildcoins table ───────────────────────────────────────────────────────

        /// <summary>
        /// Returns the wildcoins delta for a Solo game result.
        /// Positive = earn coins. Negative = lose coins (Competitivo only).
        /// </summary>
        /// <summary>Monedas ganadas/perdidas en Solo según dificultad y resultado.</summary>
        public static int GetSoloWildcoins(int ai_level, bool player_won)
        {
            if (ai_level <= 0)
                return player_won ? 10 : 0;
            if (ai_level <= 5)
                return player_won ? 25 : 0;
            return player_won ? 100 : -50;
        }

        /// <summary>XP ganada en Solo según dificultad y resultado, leída de ProgressionData.</summary>
        public static int GetSoloXP(int ai_level, bool player_won)
        {
            ProgressionData pd = ProgressionData.Get();
            if (pd != null) return pd.GetSoloXP(player_won, ai_level);
            // Fallback
            if (!player_won) return 5;
            if (ai_level <= 0) return 10;
            if (ai_level <= 5) return 25;
            return 100;
        }

        /// <summary>
        /// Comprueba si esta es la primera victoria del día del jugador.
        /// Si lo es, actualiza la fecha guardada y devuelve true.
        /// </summary>
        private static bool IsFirstWinToday()
        {
            string key   = "wt_first_win_date_" + Authenticator.Get().Username;
            string today = System.DateTime.Now.ToString("yyyy-MM-dd");
            string saved = PlayerPrefs.GetString(key, "");
            if (saved == today) return false;
            PlayerPrefs.SetString(key, today);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>
        /// Cuenta las criaturas vivas del jugador al terminar la partida:
        /// - Tablero: solo las que tienen hp > 0
        /// - Mano y mazo: todas las criaturas (no han recibido daño)
        /// </summary>
        private static int CountAliveCreatures(int player_id)
        {
            Player player = GameClient.Get().GetPlayer();
            if (player == null) return 0;

            int count = 0;

            foreach (Card card in player.cards_board)
            {
                if (card.hp <= 0) continue;
                CardData cdata = CardData.Get(card.card_id);
                if (cdata != null && cdata.IsCharacter())
                    count++;
            }

            foreach (Card card in player.cards_deck)
            {
                CardData cdata = CardData.Get(card.card_id);
                if (cdata != null && cdata.IsCharacter())
                    count++;
            }

            return count;
        }

        private async void GainSoloRewardsTest(int coins_delta, int xp_delta)
        {
            LogAuthIdentity("GainSoloRewardsTest-entry");
            UserData udata = Authenticator.Get().UserData;

            // Puede llegar null si esta llamada se dispara de forma síncrona y anidada
            // desde el propio tick del servidor local (p.ej. fin de turno automático que
            // provoca Empate/Derrota) antes de que Authenticator termine de refrescarse.
            // Reintentamos unos frames en vez de perder la recompensa silenciosamente.
            int retries = 0;
            while (udata == null && retries < 30)
            {
                await Task.Yield();
                udata = Authenticator.Get().UserData;
                retries++;
            }

            if (udata == null)
            {
                LogAuthIdentity("GainSoloRewardsTest-fail");
                Debug.LogError($"[RewardManager] GainSoloRewardsTest: UserData sigue siendo null tras {retries} reintentos, no se aplica la recompensa.");
                return;
            }
            if (retries > 0)
                Debug.LogWarning($"[RewardManager] GainSoloRewardsTest: UserData tardó {retries} frame(s) en estar disponible.");

            xp_before = udata.xp; // guardar antes de aplicar recompensa
            Debug.Log($"[RewardManager] GainSoloRewardsTest inicio — usuario={Authenticator.Get().Username} xp_before={xp_before} coins_delta={coins_delta} xp_delta={xp_delta}");

            if (coins_delta != 0)
                udata.coins = Mathf.Max(0, udata.coins + coins_delta);

            if (xp_delta > 0)
            {
                bool first_win_bonus = (coins_delta > 0) && IsFirstWinToday();
                if (first_win_bonus)
                {
                    int multiplier = ProgressionData.Get()?.first_win_multiplier ?? 2;
                    Debug.Log($"[RewardManager] Primera victoria del día — XP x{multiplier}: {xp_delta} → {xp_delta * multiplier}");
                    xp_breakdown_first_win  = true;
                    xp_breakdown_multiplier = multiplier;
                    xp_delta               *= multiplier;
                    xp_breakdown_total      = xp_delta;
                }
                udata.xp += xp_delta;
            }

            reward_gained = true;
            TcgEngine.UI.XpBarUI.Remember(udata); //El menu arranca ya con el nivel y la barra nuevos
            bool saved = await Authenticator.Get().SaveUserData();
            Debug.Log($"[RewardManager] GainSoloRewardsTest fin — xp_after={udata.xp} guardado={saved}");
        }

        private async void GainRewardTest(LevelData level)
        {
            VariantData variant = VariantData.GetDefault();
            UserData udata = Authenticator.Get().UserData;
            udata.coins += level.reward_coins;
            udata.xp += level.reward_xp;
            udata.AddReward(level.id);

            foreach (CardData card in level.reward_cards)
            {
                udata.AddCard(card.id, variant.id, 1);
            }

            foreach (PackData pack in level.reward_packs)
            {
                udata.AddPack(pack.id, 1);
            }

            reward_gained = true;
            await Authenticator.Get().SaveUserData();
        }

        private async void GainRewardAPI(LevelData level)
        {
            bool success = await GainRewardAPI(level.id);
            reward_gained = success;
        }

        public async Task<bool> GainRewardAPI(string reward_id)
        {
            RewardGainRequest req = new RewardGainRequest();
            req.reward = reward_id;

            string url = ApiClient.ServerURL + "/users/rewards/gain/" + ApiClient.Get().UserID;
            string json = ApiTool.ToJson(req);
            WebResponse res = await ApiClient.Get().SendPostRequest(url, json);
            Debug.Log("Gain Reward: " + reward_id + " " + res.success);
            return res.success;
        }

        /// <summary>
        /// Aplica la penalización de abandono en modo Competitivo Solo.
        /// Llamado cuando el jugador confirma salir manualmente antes de que la partida termine.
        /// </summary>
        public void ApplyAbandonPenalty()
        {
            if (reward_gained) return;   // ya se procesó recompensa/penalización esta partida
            if (GameClient.game_settings.game_type != GameType.Solo) return;

            int ai_level    = GameClient.ai_settings.ai_level;
            int coins_delta = GetSoloWildcoins(ai_level, false);   // false = derrota

            Debug.Log($"[RewardManager] ApplyAbandonPenalty — ai_level={ai_level} delta={coins_delta} IsTest={Authenticator.Get().IsTest()}");

            if (coins_delta != 0)
            {
                UserData udata = Authenticator.Get().UserData;
                if (udata != null)
                {
                    udata.coins = Mathf.Max(0, udata.coins + coins_delta);
                    reward_gained = true;
                    Debug.Log($"[RewardManager] Coins tras abandono: {udata.coins}");
                    _ = Authenticator.Get().SaveUserData();
                }
            }

            // Abandono manual registrado — limpiar flag de cierre forzado y forzar guardado en disco
            PlayerPrefs.DeleteKey("wt_competitive_pending");
            PlayerPrefs.Save();
        }

        public bool IsRewardGained()
        {
            return reward_gained;
        }

        public static RewardManager Get()
        {
            return instance;
        }
    }
}
