using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    public class SettingsPanel : UIPanel
    {
        public string tab_group;
        public SliderDrag master_vol;
        public SliderDrag music_vol;
        public SliderDrag sfx_vol;
        public SliderDrag quality;
        public SliderDrag resolution;
        public Toggle windowed;

        public Text master_vol_txt;
        public Text music_vol_txt;
        public Text sfx_vol_txt;
        public Text quality_txt;
        public Text resolution_txt;

        private const float ROW_WIDTH = 640f;

        public static HashSet<string> reso_hash = new HashSet<string>();
        public static List<Resolution> resolutions = new List<Resolution>();
        private bool refreshing = false;
        private Button spanish_button;
        private Button english_button;
        private Sprite language_normal;

        private static SettingsPanel instance;

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            ApplyStyle();
        }

        //Aspecto del kit WildTactics, montado por código
        private void ApplyStyle()
        {
            ShopStyle style = ShopStyle.Get();

            RectTransform frame = ShopStyle.CreateImage("Frame", transform, new Vector2(0f, -90f), new Vector2(760f, 780f), style.panel_frame).rectTransform;
            Transform background = transform.Find("Background");
            frame.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);

            Text title = ShopStyle.CreateText("Title", frame, new Vector2(0f, 328f), new Vector2(560f, 70f), style.title_font, 42, ShopStyle.Gold, FontStyle.Bold);
            title.text = "AJUSTES";

            style.CreateSection(frame, "AUDIO", 230f, ROW_WIDTH);
            StyleRow(style, frame, master_vol, master_vol_txt, "General", 178f);
            StyleRow(style, frame, music_vol, music_vol_txt, "Música", 128f);
            StyleRow(style, frame, sfx_vol, sfx_vol_txt, "Efectos", 78f);

            style.CreateSection(frame, "GRÁFICOS", 0f, ROW_WIDTH);
            StyleRow(style, frame, quality, quality_txt, "Calidad", -52f);
            StyleRow(style, frame, resolution, resolution_txt, "Resolución", -102f);

            StyleLabel(style, frame, windowed.transform.parent, "Modo ventana", -152f);
            ShopStyle.Place(windowed.transform, new Vector2(-115f, 0f), new Vector2(50f, 50f));
            style.SkinToggle(windowed);

            BuildLanguageRow(style, frame, -210f);

            //Un solo botón para salir
            Transform ok = transform.Find("Ok");
            if (ok != null)
            {
                ok.SetParent(frame, false);
                style.SkinButton(ok, new Vector2(240f, 84f), "VOLVER", 30);
                ok.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -302f);
            }

            HideChild("Close");
            HideChild("Audio");     //Títulos antiguos, ya sin filas dentro
            HideChild("Graphics");
        }

        private void BuildLanguageRow(ShopStyle style, Transform frame, float y)
        {
            Text label = ShopStyle.CreateText("Language", frame, new Vector2(0f, y), new Vector2(ROW_WIDTH, 44f), style.text_font, 28, ShopStyle.Cream, FontStyle.Normal);
            label.alignment = TextAnchor.MiddleLeft;
            label.text = "Idioma";

            spanish_button = CreateLanguageButton(style, label.transform, -50f, "ESPAÑOL", "flag_es");
            english_button = CreateLanguageButton(style, label.transform, 144f, "ENGLISH", "flag_en");
            language_normal = spanish_button.image.sprite;

            spanish_button.onClick.AddListener(() => OnClickLanguage(GameLanguage.SPANISH));
            english_button.onClick.AddListener(() => OnClickLanguage(GameLanguage.ENGLISH));
            RefreshLanguage();
        }

        //Botón con bandera a la izquierda y una barra dorada debajo para el idioma activo
        private Button CreateLanguageButton(ShopStyle style, Transform parent, float x, string name, string flag_file)
        {
            Button button = style.CreateButton(name, parent, new Vector2(x, 0f), new Vector2(180f, 54f), name, 20, true);

            Text text = button.GetComponentInChildren<Text>();
            text.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            Texture2D texture = Resources.Load<Texture2D>("Localization/" + flag_file);
            if (texture != null)
            {
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                Image flag = ShopStyle.CreateImage("Flag", button.transform, new Vector2(-56f, 0f), new Vector2(36f, 24f), sprite);
                flag.raycastTarget = false;
            }

            Image bar = ShopStyle.CreateImage("Selected", button.transform, new Vector2(0f, -33f), new Vector2(140f, 4f), null);
            bar.color = ShopStyle.Gold;
            bar.raycastTarget = false;
            return button;
        }

        private void OnClickLanguage(string language)
        {
            GameLanguage.Set(language);
            RefreshLanguage();
        }

        //El idioma activo se queda iluminado y el otro apagado
        private void RefreshLanguage()
        {
            MarkLanguage(spanish_button, !GameLanguage.IsEnglish);
            MarkLanguage(english_button, GameLanguage.IsEnglish);
        }

        private void MarkLanguage(Button button, bool selected)
        {
            if (button == null)
                return;

            button.image.sprite = selected ? button.spriteState.highlightedSprite : language_normal;
            button.image.color = selected ? Color.white : new Color(0.55f, 0.55f, 0.55f);
            button.GetComponentInChildren<Text>().color = selected ? ShopStyle.Gold : new Color(0.62f, 0.59f, 0.53f);
            button.transform.Find("Selected").gameObject.SetActive(selected);

            Transform flag = button.transform.Find("Flag");
            if (flag != null)
                flag.GetComponent<Image>().color = selected ? Color.white : new Color(0.45f, 0.45f, 0.45f);
        }

        private void StyleRow(ShopStyle style, Transform frame, SliderDrag drag, Text value, string label, float y)
        {
            Transform row = StyleLabel(style, frame, drag.transform.parent, label, y);

            ShopStyle.Place(drag.transform, new Vector2(-20f, 0f), new Vector2(240f, 30f));
            style.SkinSlider(drag.GetComponent<Slider>());

            ShopStyle.Place(value.transform, new Vector2(ROW_WIDTH * 0.5f - 110f, 0f), new Vector2(220f, 44f));
            ShopStyle.SkinText(value, style.title_font, 20, Color.white, FontStyle.Bold);
            value.alignment = TextAnchor.MiddleRight;
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private Transform StyleLabel(ShopStyle style, Transform frame, Transform row, string label, float y)
        {
            row.SetParent(frame, false);
            ShopStyle.Place(row, new Vector2(0f, y), new Vector2(ROW_WIDTH, 44f));

            Text text = row.GetComponent<Text>();
            ShopStyle.SkinText(text, style.text_font, 28, ShopStyle.Cream);
            text.alignment = TextAnchor.MiddleLeft;
            text.text = label;
            return row;
        }

        private void HideChild(string child_name)
        {
            Transform child = transform.Find(child_name);
            if (child != null)
                child.gameObject.SetActive(false);
        }

        protected override void Start()
        {
            base.Start();

            //Default min max
            master_vol.minValue = 0;
            master_vol.maxValue = 100;
            music_vol.minValue = 0;
            music_vol.maxValue = 100;
            sfx_vol.minValue = 0;
            sfx_vol.maxValue = 100;
            quality.minValue = 0;
            resolution.minValue = 0;

            master_vol.onValueChanged += RefreshText;
            music_vol.onValueChanged += RefreshText;
            sfx_vol.onValueChanged += RefreshText;
            quality.onValueChanged += RefreshText;
            resolution.onValueChanged += RefreshText;

            master_vol.onEndDrag += OnChangeAudio;
            music_vol.onEndDrag += OnChangeAudio;
            sfx_vol.onEndDrag += OnChangeAudio;
            quality.onEndDrag += OnChangeQuality;
            resolution.onEndDrag += OnChangeResolution;
            windowed.onValueChanged.AddListener(OnChangeWindowed);

            foreach (Resolution reso in Screen.resolutions)
            {
                string reso_tag = reso.width + "x" + reso.height;
                if (!reso_hash.Contains(reso_tag))
                {
                    resolutions.Add(reso);
                    reso_hash.Add(reso_tag);
                }
            }

            quality.maxValue = QualitySettings.names.Length - 1;
            resolution.maxValue = resolutions.Count - 1;

            foreach (TabButton btn in TabButton.GetAll(tab_group))
                btn.onClick += OnClickTab;
        }

        private void RefreshPanel()
        {
            refreshing = true;
            master_vol.value = AudioTool.Get().master_vol * 100f;
            music_vol.value = AudioTool.Get().music_vol * 100f;
            sfx_vol.value = AudioTool.Get().sfx_vol * 100f;

            int quality_value = QualitySettings.GetQualityLevel();
            int reso_value = GetResolutionIndex();
            bool windowed_value = !Screen.fullScreen;

            quality.value = quality_value;
            resolution.value = reso_value;
            windowed.isOn = windowed_value;
            refreshing = false;

            RefreshText();
            RefreshLanguage();
        }

        private void RefreshText()
        {
            master_vol_txt.text = master_vol.value.ToString();
            music_vol_txt.text = music_vol.value.ToString();
            sfx_vol_txt.text = sfx_vol.value.ToString();

            int quality_value = Mathf.RoundToInt(quality.value);
            quality_txt.text = QualitySettings.names[quality_value];
            resolution_txt.text = "";

            int reso_value = Mathf.RoundToInt(resolution.value);
            if (resolutions.Count > 0)
            {
                Resolution resolu = resolutions[reso_value];
                string reso_tag = resolu.width + "x" + resolu.height + " " + Screen.currentResolution.refreshRateRatio + "Hz";
                resolution_txt.text = reso_tag;
            }
        }

        private void OnChangeAudio()
        {
            if (!refreshing)
            {
                AudioTool.Get().master_vol = master_vol.value / 100f;
                AudioTool.Get().sfx_vol = sfx_vol.value / 100f;
                AudioTool.Get().music_vol = music_vol.value / 100f;
                AudioTool.Get().RefreshVolume();
                AudioTool.Get().SavePrefs();
                RefreshText();
            }
        }

        private void OnChangeQuality()
        {
            if (!refreshing)
            {
                int quality_value = Mathf.RoundToInt(quality.value);
                QualitySettings.SetQualityLevel(quality_value);
                RefreshText();
            }
        }

        private void OnChangeResolution()
        {
            if (!refreshing && resolutions.Count > 0)
            {
                int reso_value = Mathf.RoundToInt(resolution.value);
                Resolution resolu = resolutions[reso_value];
                Screen.SetResolution(resolu.width, resolu.height, !windowed.isOn);
                RefreshText();
            }
        }

        private void OnChangeWindowed(bool val)
        {
            OnChangeResolution();
        }

        private void OnClickTab()
        {
            Hide();
        }

        public void OnClickOK()
        {
            Hide();
        }
        
        private int GetResolutionIndex()
        {
            int dist_min = 99999;
            int closest = 0;
            for (int i=0; i<resolutions.Count; i++)
            {
                Resolution res = resolutions[i];
                int dist = Mathf.Abs(res.height - Screen.height) + Mathf.Abs(res.width - Screen.width);
                if (dist < dist_min)
                {
                    dist_min = dist;
                    closest = i;
                }
            }
            return closest;
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            RefreshPanel();
        }

        public override void Hide(bool instant = false)
        {
            base.Hide(instant);
        }

        public static SettingsPanel Get()
        {
            return instance;
        }
    }
}