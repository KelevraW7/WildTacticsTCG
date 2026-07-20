using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    public class PlayerInfoUI : MonoBehaviour
    {
        [Header("Referencias UI")]
        public Image avatar_image;
        public TextMeshProUGUI level_text;

        [Header("Game Over")]
        public Sprite avatar_dead;

        private bool killed = false;

        void Start()
        {
            SetupPlayerAvatar();
        }

        void Update()
        {
            if (killed || !GameClient.Get().IsReady()) return;

            Game data = GameClient.Get().GetGameData();
            if (data.state != GameState.GameEnded) return;

            Player winner = data.GetPlayer(data.current_player);
            Player local  = GameClient.Get().GetPlayer();

            // El jugador local pierde si el ganador NO es él
            bool player_lost = winner != null && local != null && winner.player_id != local.player_id;
            if (!player_lost) return;

            if (avatar_image != null && avatar_dead != null)
                avatar_image.sprite = avatar_dead;

            killed = true;
        }

        private void SetupPlayerAvatar()
        {
            string avatar_id = Authenticator.Get()?.UserData?.GetAvatar() ?? "";
            AvatarData avatar_data = AvatarData.Get(avatar_id);

            if (avatar_data == null)
            {
                List<AvatarData> all = AvatarData.GetAll();
                if (all != null && all.Count > 0)
                    avatar_data = all[0];
            }

            if (avatar_image != null && avatar_data != null)
                avatar_image.sprite = avatar_data.avatar;

            if (level_text != null)
            {
                UserData udata = Authenticator.Get()?.UserData;
                level_text.text = udata != null ? udata.GetLevel().ToString() : "1";
            }
        }
    }
}
