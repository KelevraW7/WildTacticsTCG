using System.Collections.Generic;
using UnityEngine;
using TcgEngine;

namespace TcgEngine.Client
{
    /// <summary>
    /// Registra XP de maestría por criatura durante cada partida y la guarda en UserData al terminar.
    ///
    /// ── Tabla de XP (% sobre XP_PER_LEVEL) ──────────────────────────────
    ///   Aparecer en partida          1 %   (una vez por partida)
    ///   Atacar                       0.5 % (máx 4 ataques = 2 %)
    ///   Sobrevivir un ataque         0.5 % (máx 3 veces = 1.5 %)
    ///   Sobrevivir al final (tablero)1 %   (una vez; solo si está sobre el tablero)
    ///   Matar criatura rival         5 %   (por kill, sin límite)
    ///   Kills en cadena (2+ kills)   7 %   bonus, una vez por partida
    ///   MVP (más kills de la partida)10 %  (una vez, requiere ≥1 kill)
    ///   MÁXIMO por partida           20 %
    ///
    /// Colocar en la escena Game sobre cualquier GameObject persistente (p.ej. Managers).
    /// </summary>
    public class MasteryXpSystem : MonoBehaviour
    {
        // ── Constantes ────────────────────────────────────────────────────
        public const float XP_PER_LEVEL       = 100f;
        public const float XP_APPEAR          = 1f;
        public const float XP_ATTACK          = 0.5f;
        public const float XP_ATTACK_MAX      = 2f;
        public const float XP_SURVIVE_ATTACK  = 0.5f;
        public const float XP_SURVIVE_MAX     = 1.5f;
        public const float XP_SURVIVE_END     = 1f;
        public const float XP_KILL            = 5f;
        public const float XP_CHAIN_KILL      = 7f;
        public const float XP_MVP             = 10f;
        public const float XP_GAME_CAP        = 20f;

        // ── Estado por partida ────────────────────────────────────────────
        private readonly Dictionary<string, float> xp_gained    = new();
        private readonly Dictionary<string, float> attack_xp    = new();
        private readonly Dictionary<string, float> survive_xp   = new();
        private readonly Dictionary<string, int>   kill_count   = new();

        private static MasteryXpSystem _instance;
        public  static MasteryXpSystem Get() => _instance;

        // ── Unity lifecycle ───────────────────────────────────────────────

        void Awake() { _instance = this; }

        void Start()
        {
            GameClient gc = GameClient.Get();
            if (gc == null) return;
            gc.onGameStart += OnGameStart;
            gc.onAttackEnd += OnAttackEnd;
            gc.onGameEnd   += OnGameEnd;
        }

        void OnDestroy()
        {
            GameClient gc = GameClient.Get();
            if (gc == null) return;
            gc.onGameStart -= OnGameStart;
            gc.onAttackEnd -= OnAttackEnd;
            gc.onGameEnd   -= OnGameEnd;
        }

        // ── Handlers ─────────────────────────────────────────────────────

        private void OnGameStart()
        {
            xp_gained.Clear();
            attack_xp.Clear();
            survive_xp.Clear();
            kill_count.Clear();

            Player player = GameClient.Get()?.GetPlayer();
            if (player == null || player.is_ai) return;

            GrantAppear(player.cards_deck);
            GrantAppear(player.cards_board);
            GrantAppear(player.cards_hand);
        }

        private void OnAttackEnd(Card attacker, Card defender)
        {
            if (attacker == null || defender == null) return;

            int local_id = GameClient.Get()?.GetPlayerID() ?? -1;
            Game gdata   = GameClient.Get()?.GetGameData();
            if (gdata == null) return;

            // ── Atacante (criatura local) ─────────────────────────────────
            if (attacker.player_id == local_id && IsCharacter(attacker))
            {
                // XP de ataque
                attack_xp.TryGetValue(attacker.card_id, out float used_atk);
                if (used_atk < XP_ATTACK_MAX)
                {
                    float grant = Mathf.Min(XP_ATTACK, XP_ATTACK_MAX - used_atk);
                    attack_xp[attacker.card_id] = used_atk + grant;
                    GrantXp(attacker.card_id, grant);
                }

                // XP de kill si el defensor ya no está en tablero
                if (!gdata.IsOnBoard(defender))
                {
                    GrantXp(attacker.card_id, XP_KILL);
                    kill_count.TryGetValue(attacker.card_id, out int kc);
                    kill_count[attacker.card_id] = kc + 1;
                }
            }

            // ── Defensor (criatura local que sobrevive al ataque) ─────────
            if (defender.player_id == local_id && IsCharacter(defender) && gdata.IsOnBoard(defender))
            {
                survive_xp.TryGetValue(defender.card_id, out float used_srv);
                if (used_srv < XP_SURVIVE_MAX)
                {
                    float grant = Mathf.Min(XP_SURVIVE_ATTACK, XP_SURVIVE_MAX - used_srv);
                    survive_xp[defender.card_id] = used_srv + grant;
                    GrantXp(defender.card_id, grant);
                }
            }
        }

        private async void OnGameEnd(int winner)
        {
            Player player = GameClient.Get()?.GetPlayer();
            if (player == null || player.is_ai) return;

            Game gdata = GameClient.Get()?.GetGameData();

            // ── Sobrevivir al final (solo criaturas en tablero con HP > 0) ─
            if (gdata != null)
            {
                foreach (Card card in player.cards_board)
                {
                    if (IsCharacter(card) && card.GetHP() > 0)
                        GrantXp(card.card_id, XP_SURVIVE_END);
                }
            }

            // ── Kills en cadena (2+ kills en la partida) ──────────────────
            foreach (var kvp in kill_count)
            {
                if (kvp.Value >= 2)
                    GrantXp(kvp.Key, XP_CHAIN_KILL);
            }

            // ── MVP: criatura con más kills (mínimo 1) ─────────────────────
            string mvp_id  = null;
            int    max_kc  = 1;
            foreach (var kvp in kill_count)
            {
                if (kvp.Value > max_kc) { max_kc = kvp.Value; mvp_id = kvp.Key; }
            }
            if (mvp_id != null)
                GrantXp(mvp_id, XP_MVP);

            // ── Aplicar a UserData y guardar ──────────────────────────────
            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null) return;

            bool changed = false;
            foreach (var kvp in xp_gained)
            {
                if (kvp.Value <= 0f) continue;
                udata.AddMasteryXp(kvp.Key, kvp.Value);
                changed = true;
                Debug.Log($"[Mastery] {kvp.Key}: +{kvp.Value:F1} XP → Nv.{udata.GetMasteryLevel(kvp.Key)}");
            }

            if (changed)
                await Authenticator.Get().SaveUserData();
        }

        // ── Helpers ───────────────────────────────────────────────────────

        private void GrantAppear(List<Card> cards)
        {
            foreach (Card card in cards)
            {
                if (IsCharacter(card)) GrantXp(card.card_id, XP_APPEAR);
            }
        }

        private void GrantXp(string card_id, float xp)
        {
            xp_gained.TryGetValue(card_id, out float current);
            float grant = Mathf.Min(xp, XP_GAME_CAP - current);
            if (grant > 0f) xp_gained[card_id] = current + grant;
        }

        private static bool IsCharacter(Card card)
            => card?.CardData != null && card.CardData.IsCharacter();
    }
}
