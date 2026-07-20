using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    public class RivalInfoUI : MonoBehaviour
    {
        [Header("Referencias UI")]
        public Image avatar_image;
        public TextMeshProUGUI level_text;
        public TextMeshProUGUI subtitle_text;

        [Header("Game Over")]
        public Sprite avatar_dead;

        private bool killed = false;

        void Start()
        {
            SetupRivalAvatar();
            GameClient.Get().onGameStart += OnGameStart;
        }

        private void OnGameStart()
        {
            SetupDifficultyInfo();
        }

        void OnDestroy()
        {
            GameClient.Get().onGameStart -= OnGameStart;
        }

        void Update()
        {
            if (killed || !GameClient.Get().IsReady()) return;

            Game data = GameClient.Get().GetGameData();
            if (data.state != GameState.GameEnded) return;

            // El current_player al finalizar es el ganador
            Player winner = data.GetPlayer(data.current_player);
            Player local  = GameClient.Get().GetPlayer();

            // Si el ganador es el jugador local, el rival está derrotado
            bool rival_lost = winner != null && local != null && winner.player_id == local.player_id;
            if (!rival_lost) return;

            if (avatar_image != null && avatar_dead != null)
                avatar_image.sprite = avatar_dead;

            killed = true;
        }

        private void SetupRivalAvatar()
        {
            List<AvatarData> all = AvatarData.GetAll();
            if (all == null || all.Count == 0) return;

            string player_avatar_id = Authenticator.Get()?.UserData?.GetAvatar() ?? "";

            List<AvatarData> candidates = all.FindAll(a => a.id != player_avatar_id && a.avatar != null);
            if (candidates.Count == 0)
                candidates = all;

            AvatarData picked = candidates[Random.Range(0, candidates.Count)];
            if (avatar_image != null)
                avatar_image.sprite = picked.avatar;
        }

        private void SetupDifficultyInfo()
        {
            int ai_level = GameClient.ai_settings.ai_level;

            string subtitle;
            int badge_level;

            if (ai_level <= 0)      { subtitle = "Fácil";   badge_level = 1; }
            else if (ai_level < 10) { subtitle = "Casual";  badge_level = Random.Range(3, 6); }
            else                    { subtitle = "Experto"; badge_level = Random.Range(7, 16); }

            if (subtitle_text != null) subtitle_text.text = subtitle;
            if (level_text    != null) level_text.text    = badge_level.ToString();
        }
    }
}
