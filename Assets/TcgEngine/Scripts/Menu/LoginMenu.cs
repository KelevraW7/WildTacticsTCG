using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// Main script for the login menu scene
    /// </summary>

    public class LoginMenu : MonoBehaviour
    {
        [Header("Login")]
        public UIPanel login_panel;
        public InputField login_user;
        public InputField login_password;
        public Button login_button;
        public GameObject login_bottom;
        public Text error_msg;

        [Header("Register")]
        public UIPanel register_panel;
        public InputField register_username;
        public InputField register_email;
        public InputField register_password;
        public InputField register_password_confirm;
        public Button register_button;

        [Header("Other")]
        public GameObject test_area;

        [Header("Music")]
        public AudioClip music;

        private bool clicked = false;

        private static LoginMenu instance;

        void Awake()
        {
            instance = this;
        }

        private void Start()
        {
            AudioTool.Get().PlayMusic("music", music);
            BlackPanel.Get().Show(true);
            error_msg.text = "";
            test_area.SetActive(Authenticator.Get().IsTest());

            string user = PlayerPrefs.GetString("tcg_last_user", "");
            login_user.text = user;

            if (Authenticator.Get().IsTest())
            {
                login_password.gameObject.SetActive(false);
                login_bottom.SetActive(false);
            }
            else if (!string.IsNullOrEmpty(user))
            {
                SelectField(login_password);
            }

            ApplyStyle();
            RefreshLogin();
        }

        // ── Aspecto del kit WildTactics, montado por código ───────────────────

        private void ApplyStyle()
        {
            ShopStyle style = ShopStyle.Get();
            Transform canvas = login_panel.transform.parent;

            Transform background = canvas.Find("Background");
            if (background != null)
            {
                Image image = background.GetComponent<Image>();
                image.sprite = style.background;
                image.color = Color.white;
            }

            style.SkinCloseButton(canvas.Find("QuitButton"), 60f);
            StyleLoginPanel(style, login_panel.transform);

            StyleDialog(style, register_panel.transform, "RegisterBtn", "REGISTRAR");
            StyleDialog(style, canvas.Find("RecoverPanel"), "ConfirmBtn", "ACEPTAR");
            StyleDialog(style, canvas.Find("RecoConfirmPanel"), "ConfirmBtn", "ACEPTAR");

            ShopStyle.SkinText(error_msg, style.text_font, 26, ShopStyle.Warning);
            ShopStyle.Place(error_msg.transform, new Vector2(0f, -340f), new Vector2(800f, 50f));

            Text test_text = test_area.GetComponent<Text>();
            if (test_text != null)
            {
                ShopStyle.SkinText(test_text, style.text_font, 24, new Color(ShopStyle.Cream.r, ShopStyle.Cream.g, ShopStyle.Cream.b, 0.6f));
                ShopStyle.Place(test_area.transform, new Vector2(0f, -400f), new Vector2(700f, 90f));
            }
        }

        private void StyleLoginPanel(ShopStyle style, Transform panel)
        {
            ShopStyle.Place(panel, new Vector2(0f, -90f), new Vector2(620f, 440f));
            style.SkinFrame(panel);

            Transform title = panel.Find("Title");
            if (title != null)
            {
                Text text = title.GetComponent<Text>();
                ShopStyle.SkinText(text, style.title_font, 34, ShopStyle.Gold, FontStyle.Bold);
                text.text = "INICIAR SESIÓN";
                ShopStyle.Place(title, new Vector2(0f, 183f), new Vector2(540f, 60f));
            }

            //En modo test no hay contraseña: el usuario se centra en el hueco
            bool has_password = login_password.gameObject.activeSelf;
            ShopStyle.Place(login_user.transform, new Vector2(0f, has_password ? 55f : 30f), new Vector2(440f, 60f));
            ShopStyle.Place(login_password.transform, new Vector2(0f, -18f), new Vector2(440f, 60f));
            style.SkinInput(login_user);
            style.SkinInput(login_password);

            Transform button = login_button.transform;
            style.SkinButton(button, new Vector2(280f, 84f), "ENTRAR", 28);
            button.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -105f);

            StyleLink(style, login_bottom.transform.Find("Forgotten"), -160f, 240f);
            StyleLink(style, login_bottom.transform.Find("Register"), 180f, 180f);
        }

        private void StyleLink(ShopStyle style, Transform link, float x, float width)
        {
            if (link == null)
                return;

            ShopStyle.Place(link, new Vector2(x, 0f), new Vector2(width, 40f));
            Text text = link.GetComponent<Text>();
            ShopStyle.SkinText(text, style.text_font, 22, ShopStyle.Cream);
            if (text != null)
                text.alignment = TextAnchor.MiddleCenter;
        }

        //Ventanas de registro y recuperación (solo se usan con servidor)
        private void StyleDialog(ShopStyle style, Transform window, string button_name, string button_label)
        {
            if (window == null)
                return;

            Image dim = window.GetComponent<Image>();
            if (dim != null)
            {
                dim.sprite = null;
                dim.color = ShopStyle.Dim;
            }

            foreach (Text text in window.GetComponentsInChildren<Text>(true))
            {
                if (text.transform.parent == window)
                    ShopStyle.SkinText(text, style.text_font, 28, ShopStyle.Cream);
            }

            foreach (InputField field in window.GetComponentsInChildren<InputField>(true))
                style.SkinInput(field);

            style.SkinButton(window.Find(button_name), new Vector2(280f, 84f), button_label, 26);

            Transform box = window.Find("Box");
            if (box == null)
                return;
            style.SkinFrame(box);

            //Título y botón de cerrar dentro de la cabecera del marco
            RectTransform box_rect = box.GetComponent<RectTransform>();
            float header_y = box_rect.anchoredPosition.y + box_rect.sizeDelta.y * 0.42f;
            float right_x = box_rect.anchoredPosition.x + box_rect.sizeDelta.x * 0.5f - 55f;

            Transform title = window.Find("Title");
            if (title != null)
            {
                ShopStyle.SkinText(title.GetComponent<Text>(), style.title_font, 32, ShopStyle.Gold, FontStyle.Bold);
                title.GetComponent<RectTransform>().anchoredPosition = new Vector2(box_rect.anchoredPosition.x, header_y);
            }

            Transform back = window.Find("Back");
            style.SkinCloseButton(back, 56f);
            if (back != null)
                back.GetComponent<RectTransform>().anchoredPosition = new Vector2(right_x, header_y);
        }

        void Update()
        {
            login_button.interactable = !clicked && !string.IsNullOrWhiteSpace(login_user.text);
            register_button.interactable = !clicked && !string.IsNullOrWhiteSpace(register_username.text) && !string.IsNullOrWhiteSpace(register_email.text)
                && !string.IsNullOrWhiteSpace(register_password.text) && register_password.text == register_password_confirm.text;

            if (login_panel.IsVisible())
            {
                if (Input.GetKeyDown(KeyCode.Tab))
                {
                    if (login_user.isFocused)
                        SelectField(login_password);
                    else
                        SelectField(login_user);
                }

                if (Input.GetKeyDown(KeyCode.Return))
                {
                    if (login_button.interactable)
                        OnClickLogin();
                }
            }

            if (register_panel.IsVisible())
            {
                if (Input.GetKeyDown(KeyCode.Tab))
                {
                    if (register_username.isFocused)
                        SelectField(register_email);
                    else if (register_email.isFocused)
                        SelectField(register_password);
                    else if (register_password.isFocused)
                        SelectField(register_password_confirm);
                    else
                        SelectField(register_username);
                }

                if (Input.GetKeyDown(KeyCode.Return))
                {
                    if (register_button.interactable)
                        OnClickRegister();
                }
            }
        }

        private async void RefreshLogin()
        {
            bool success = await Authenticator.Get().RefreshLogin();
            if (success)
            {
                SceneNav.GoTo("Menu");
            }
            else
            {
                login_panel.Show();
                BlackPanel.Get().Hide();
            }
        }

        private async void Login(string user, string password)
        {
            clicked = true;
            error_msg.text = "";

            bool success = await Authenticator.Get().Login(user, password);
            if (success)
            {
                PlayerPrefs.SetString("tcg_last_user", login_user.text);
                FadeToScene("Menu");
            }
            else
            {
                clicked = false;
                error_msg.text = Authenticator.Get().GetError();
            }
        }

        private async void Register(string email, string user, string password)
        {
            clicked = true;
            error_msg.text = "";

            bool success = await Authenticator.Get().Register(register_email.text, register_username.text, register_password.text);
            if (success)
            {
                login_user.text = register_username.text;
                login_password.text = register_password.text;
                login_panel.Show();
                register_panel.Hide();
            }
            else
            {
                error_msg.text = Authenticator.Get().GetError();
            }
            clicked = false;
        }

        public void OnClickLogin()
        {
            if (string.IsNullOrWhiteSpace(login_user.text))
                return;
            if (clicked)
                return;

            Login(login_user.text, login_password.text);
        }

        public void OnClickRegister()
        {
            if (string.IsNullOrWhiteSpace(register_username.text))
                return;
            if (string.IsNullOrWhiteSpace(register_email.text))
                return;

            if (register_password.text != register_password_confirm.text)
                return;

            if (clicked)
                return;

            Register(register_email.text, register_username.text, register_password.text);
        }

        public void OnClickSwitchLogin()
        {
            login_panel.Show();
            register_panel.Hide();
            login_user.text = "";
            login_password.text = "";
            error_msg.text = "";
            SelectField(login_user);
        }

        public void OnClickSwitchRegister()
        {
            login_panel.Hide();
            register_panel.Show();
            error_msg.text = "";
            SelectField(register_username);
        }

        public void OnClickSwitchReset()
        {
            RecoveryPanel.Get().Show();
        }

        public void OnClickGo()
        {
            FadeToScene("Menu");
        }

        public void OnClickQuit()
        {
            Application.Quit();
        }

        private void SelectField(InputField field)
        {
            if (!GameTool.IsMobile())
                field.Select();
        }

        public void FadeToScene(string scene)
        {
            StartCoroutine(FadeToRun(scene));
        }

        private IEnumerator FadeToRun(string scene)
        {
            BlackPanel.Get().Show();
            AudioTool.Get().FadeOutMusic("music");
            yield return new WaitForSeconds(1f);
            SceneNav.GoTo(scene);
        }

        public static LoginMenu Get()
        {
            return instance;
        }
    }
}