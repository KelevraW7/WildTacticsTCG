using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Barra de progreso de XP debajo del TopBar.
    /// Muestra nivel y XP en una etiqueta permanente a la derecha.
    ///
    /// ─── Jerarquía ──────────────────────────────────────────────────────────
    ///  XpBar          [XpBarUI | RectTransform H=10]
    ///  ├── Rail       [Image color oscuro, stretch full]
    ///  ├── Fill       [Image Source=None, color dorado, Filled/Horizontal/Left]
    ///  ├── Ticks      [RectTransform stretch full]
    ///  └── XpLabel    [TMP_Text anclado a la derecha, debajo de la barra]
    /// </summary>
    public class XpBarUI : MonoBehaviour
    {
        [Header("Refs")]
        [Tooltip("Image con type=Filled y fillMethod=Horizontal.")]
        public Image fill_image;

        [Tooltip("Contenedor donde se generan las rayas divisorias (stretch full).")]
        public RectTransform tick_container;

        [Header("Etiqueta permanente")]
        [Tooltip("TMP_Text visible siempre — muestra 'Nv.3  240 / 2.000 XP'.")]
        public TMP_Text xp_label;

        [Header("Ticks")]
        [Tooltip("Número de divisiones (20 = cada 5%).")]
        public int tick_count = 20;

        [Tooltip("Color de las rayas divisorias.")]
        public Color tick_color = new Color(0f, 0f, 0f, 0.35f);

        [Header("Animación")]
        [Tooltip("Velocidad de llenado suave (unidades/seg). 0 = instantáneo.")]
        public float fill_speed = 0.8f;

        [Tooltip("Segundos entre cada refresco automático.")]
        public float refresh_interval = 4f;

        // ── Estado interno ────────────────────────────────────────────────────
        private float _target_fill = 0f;
        private float _current_fill = 0f;
        private float _timer = 0f;
        private float _age = 0f;
        private int _last_xp = -1;
        private bool _has_data = false;

        // Ultimo valor mostrado: sobrevive al cambio de escena (p. ej. al volver al menu tras una partida)
        // para que la barra y el nivel salgan ya en su sitio mientras llegan los datos del usuario
        private static bool s_has_cache = false;
        private static float s_progress = 0f;
        private static string s_label = "";

        // Durante estos segundos tras abrir el menu, un cambio de XP se aplica de golpe en vez de animarse
        private const float snap_window = 3f;

        // ── Unity lifecycle ───────────────────────────────────────────────────

        private void Start()
        {
            BuildTicks();

            if (s_has_cache)
            {
                _target_fill = _current_fill = s_progress;
                if (fill_image != null)
                    fill_image.fillAmount = s_progress;
                if (xp_label != null)
                    xp_label.text = s_label;
            }

            Refresh();
        }

        // Guarda el nivel y el XP actuales para el siguiente menu. Se llama tambien al terminar una partida.
        public static void Remember(UserData udata)
        {
            if (udata == null) return;
            int lvl = udata.GetLevel();
            int pct = Mathf.RoundToInt(udata.GetXpProgress() * 100f);
            s_progress = udata.GetXpProgress();
            s_label = $"Nv.{lvl}   {udata.GetXpInCurrentLevel()} / {udata.GetXpNeededForNextLevel()} XP ({pct}%)";
            s_has_cache = true;
            LevelBadgeUI.Remember(udata);
        }

        private void Update()
        {
            _age += Time.deltaTime;

            // Los datos pueden llegar unos frames despues de abrir el menu: se aplican en cuanto aparecen
            UserData current = Authenticator.Get()?.UserData;
            if (current != null && (!_has_data || current.xp != _last_xp))
                Refresh();

            _timer += Time.deltaTime;
            if (_timer >= refresh_interval)
            {
                _timer = 0f;
                Refresh();
            }

            // Animación suave del fill
            if (fill_image != null && !Mathf.Approximately(_current_fill, _target_fill))
            {
                _current_fill = fill_speed <= 0f
                    ? _target_fill
                    : Mathf.MoveTowards(_current_fill, _target_fill, fill_speed * Time.deltaTime);

                fill_image.fillAmount = _current_fill;
            }
        }

        // ── API pública ───────────────────────────────────────────────────────

        public void Refresh()
        {
            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null) return;

            bool snap = !_has_data || _age < snap_window;
            _has_data = true;
            _last_xp = udata.xp;

            _target_fill = udata.GetXpProgress();
            Remember(udata);

            if (xp_label != null)
                xp_label.text = s_label;

            if (snap)
            {
                _current_fill = _target_fill;
                if (fill_image != null)
                    fill_image.fillAmount = _target_fill;
            }
        }

        // ── Ticks ─────────────────────────────────────────────────────────────

        private void BuildTicks()
        {
            if (tick_container == null) return;

            for (int i = tick_container.childCount - 1; i >= 0; i--)
                Destroy(tick_container.GetChild(i).gameObject);

            for (int i = 1; i < tick_count; i++)
            {
                float t = i / (float)tick_count;

                GameObject go = new GameObject("Tick", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(tick_container, false);

                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin        = new Vector2(t, 0f);
                rt.anchorMax        = new Vector2(t, 1f);
                rt.sizeDelta        = new Vector2(1f, 0f);
                rt.anchoredPosition = Vector2.zero;

                go.GetComponent<Image>().color = tick_color;
            }
        }
    }
}
