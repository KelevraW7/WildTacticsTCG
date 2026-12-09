using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Muestra el nivel del jugador sobre el escudo (WT_LevelBadge.png)
    /// en la esquina inferior-derecha del avatar del TopBar.
    ///
    /// ─── Jerarquía sugerida ──────────────────────────────────────
    ///  AvatarContainer          [RectTransform, tamaño del avatar]
    ///  ├── AvatarImage          [Image — el avatar]
    ///  └── LevelBadge           [Image(WT_LevelBadge) | LevelBadgeUI]
    ///      └── LevelText        [TMP_Text — número de nivel]
    ///
    /// Ajusta Pivot/Anchor del LevelBadge a (1, 0) para anclar
    /// a la esquina inferior-derecha, luego offset (12, -12).
    /// </summary>
    public class LevelBadgeUI : MonoBehaviour
    {
        [Tooltip("TMP_Text donde se escribe el número de nivel.")]
        public TMP_Text level_text;

        [Tooltip("Segundos entre cada refresco automático.")]
        public float refresh_interval = 5f;

        private float _timer = 0f;
        private int _last_xp = -1;
        private bool _has_data = false;

        // Ultimo nivel mostrado: se conserva entre escenas para no enseñar un guion al volver al menu
        private static string s_level = "";

        public static void Remember(UserData udata)
        {
            if (udata != null)
                s_level = udata.GetLevel().ToString();
        }

        private void Start()
        {
            if (level_text != null)
                level_text.text = s_level;
            Refresh();
        }

        private void Update()
        {
            UserData current = Authenticator.Get()?.UserData;
            if (current != null && (!_has_data || current.xp != _last_xp))
                Refresh();

            _timer += Time.deltaTime;
            if (_timer >= refresh_interval)
            {
                _timer = 0f;
                Refresh();
            }
        }

        /// <summary>Actualiza el texto con el nivel actual del jugador.</summary>
        public void Refresh()
        {
            if (level_text == null) return;

            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null)
                return; //Se queda con el ultimo nivel conocido hasta que lleguen los datos

            _has_data = true;
            _last_xp = udata.xp;
            Remember(udata);
            level_text.text = s_level;
        }
    }
}
