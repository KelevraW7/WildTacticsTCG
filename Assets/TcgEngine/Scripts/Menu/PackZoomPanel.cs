using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// When you click on a pack in the PackPanel, a box will appear to show more information about it
    /// You can also buy pack in this panel
    /// La ventana se monta por código con el kit WildTactics (ver ShopStyle).
    /// </summary>

    public class PackZoomPanel : UIPanel
    {
        public PackUI pack_ui;

        private const int MaxQuantity = 99;
        private const float FrameHeight = 860f;

        private Text title;
        private Text desc;
        private GameObject buy_area;
        private Text quantity_text;
        private PriceTag total_price;
        private Button buy_button;
        private CanvasGroup buy_group;
        private Text feedback;

        private PackData pack;
        private int quantity = 1;
        private string api_error = "";

        private static PackZoomPanel instance;

        protected override void Awake()
        {
            base.Awake();
            instance = this;

            BuildWindow();
            TabButton.onClickAny += OnClickTab;
        }

        private void OnDestroy()
        {
            TabButton.onClickAny -= OnClickTab;
        }

        private void BuildWindow()
        {
            ShopStyle style = ShopStyle.Get();
            Transform old_box = pack_ui.transform.parent;

            //Click fuera de la ventana: cerrar
            RectTransform outside = ShopStyle.CreateRect("CloseArea_WT", transform, Vector2.zero, Vector2.zero);
            outside.anchorMin = Vector2.zero;
            outside.anchorMax = Vector2.one;
            outside.gameObject.AddComponent<Image>().color = Color.clear;
            Button outside_button = outside.gameObject.AddComponent<Button>();
            outside_button.transition = Selectable.Transition.None;
            outside_button.onClick.AddListener(() => Hide());

            //Marco, a su proporción original para no deformarlo
            Rect frame_rect = style.popup_frame.rect;
            Vector2 size = new Vector2(FrameHeight * frame_rect.width / frame_rect.height, FrameHeight);
            Transform box = ShopStyle.CreateImage("Box_WT", transform, Vector2.zero, size, style.popup_frame).transform;

            title = ShopStyle.CreateText("Title", box, new Vector2(0f, 361f), new Vector2(520f, 80f), style.title_font, 40, ShopStyle.Gold, FontStyle.Bold);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 24;
            title.resizeTextMaxSize = 40;
            title.verticalOverflow = VerticalWrapMode.Truncate;

            //La X va dentro del círculo del marco
            Image close = ShopStyle.CreateImage("Close", box, new Vector2(320f, 383f), new Vector2(60f, 60f), style.close_button);
            Button close_btn = close.gameObject.AddComponent<Button>();
            style.SetCloseHover(close_btn, close);
            close_btn.onClick.AddListener(() => Hide());

            //Imagen del pack
            pack_ui.transform.SetParent(box, false);
            RectTransform pack_rect = pack_ui.GetComponent<RectTransform>();
            pack_rect.anchorMin = pack_rect.anchorMax = new Vector2(0.5f, 0.5f);
            pack_rect.anchoredPosition = new Vector2(0f, 118f);
            pack_rect.localScale = new Vector3(0.74f, 0.74f, 1f);
            if (pack_ui.pack_title != null)
            {
                pack_ui.pack_title.gameObject.SetActive(false); //El nombre ya está en la cabecera
                pack_ui.pack_title = null;
            }
            if (pack_ui.pack_quantity != null)
                pack_ui.pack_quantity.font = style.title_font;

            desc = ShopStyle.CreateText("Desc", box, new Vector2(0f, -80f), new Vector2(580f, 60f), style.text_font, 30, ShopStyle.Cream);

            //Zona de compra
            Transform area = ShopStyle.CreateRect("BuyArea", box, Vector2.zero, size).transform;
            buy_area = area.gameObject;

            Text label = ShopStyle.CreateText("QtyLabel", area, new Vector2(0f, -138f), new Vector2(300f, 30f), style.title_font, 22, ShopStyle.Gold);
            label.text = "CANTIDAD";

            style.CreateButton("Less", area, new Vector2(-105f, -190f), new Vector2(72f, 60f), "-", 34, true)
                .onClick.AddListener(() => ChangeQuantity(-1));
            style.CreateButton("More", area, new Vector2(105f, -190f), new Vector2(72f, 60f), "+", 34, true)
                .onClick.AddListener(() => ChangeQuantity(1));
            quantity_text = ShopStyle.CreateText("Qty", area, new Vector2(0f, -190f), new Vector2(120f, 60f), style.title_font, 36, ShopStyle.Cream, FontStyle.Bold);

            total_price = new PriceTag(style, area, new Vector2(0f, -260f), 38);

            buy_button = style.CreateButton("Buy", area, new Vector2(0f, -335f), new Vector2(285f, 90f), "COMPRAR", 32);
            buy_button.onClick.AddListener(OnClickBuy);
            buy_group = buy_button.gameObject.AddComponent<CanvasGroup>();

            //Sonido de click: el mismo que tenía el botón anterior
            ButtonAudio old_audio = old_box.GetComponentInChildren<ButtonAudio>(true);
            if (old_audio != null)
                buy_button.gameObject.AddComponent<ButtonAudio>().click_audio = old_audio.click_audio;

            feedback = ShopStyle.CreateText("Feedback", area, new Vector2(0f, -396f), new Vector2(600f, 34f), style.text_font, 24, ShopStyle.Warning);

            old_box.gameObject.SetActive(false);
        }

        protected override void Update()
        {
            base.Update();

            if (pack != null && visible)
                RefreshBuyArea();
        }

        private void RefreshBuyArea()
        {
            UserData udata = Authenticator.Get().UserData;
            int cost = pack.cost * quantity;
            bool can_buy = udata != null && udata.coins >= cost;

            quantity_text.text = quantity.ToString();
            total_price.SetAmount(cost);
            buy_button.interactable = can_buy;
            buy_group.alpha = can_buy ? 1f : 0.4f;

            if (!can_buy && udata != null)
                feedback.text = "No tienes suficientes WC (tienes " + udata.coins + " WC)";
            else
                feedback.text = api_error;
        }

        public void ShowPack(PackData pack)
        {
            this.pack = pack;
            quantity = 1;
            api_error = "";

            UserData udata = Authenticator.Get().UserData;
            pack_ui.SetPack(pack, udata.GetPackQuantity(pack.id));
            title.text = pack.title.ToUpper();
            desc.text = pack.GetDesc();
            buy_area.SetActive(pack.available);
            RefreshBuyArea();

            transform.SetAsLastSibling(); //Por encima de la barra superior y la de XP
            Show();
        }

        private void ChangeQuantity(int delta)
        {
            quantity = Mathf.Clamp(quantity + delta, 1, MaxQuantity);
            api_error = "";
        }

        private async void BuyPackTest()
        {
            int amount = quantity;
            int cost = amount * pack.cost;

            UserData udata = Authenticator.Get().UserData;
            if (udata.coins < cost)
                return;

            udata.AddPack(pack.id, amount);
            udata.coins -= cost;
            await Authenticator.Get().SaveUserData();
            PackPanel.Get().ReloadUserPack();
            Hide();
        }

        private async void BuyPackApi()
        {
            BuyPackRequest req = new BuyPackRequest();
            req.pack = pack.id;
            req.quantity = quantity;

            string url = ApiClient.ServerURL + "/users/packs/buy/";
            string jdata = ApiTool.ToJson(req);
            api_error = "";

            WebResponse res = await ApiClient.Get().SendPostRequest(url, jdata);
            if (res.success)
            {
                PackPanel.Get().ReloadUserPack();
                Hide();
            }
            else
            {
                api_error = res.error;
            }
        }

        public void OnClickBuy()
        {
            if (Authenticator.Get().IsTest())
            {
                BuyPackTest();
            }
            if (Authenticator.Get().IsApi())
            {
                BuyPackApi();
            }
        }

        private void OnClickTab(TabButton btn)
        {
            if (btn.group == "menu")
                Hide();
        }

        public int GetBuyQuantity()
        {
            return quantity;
        }

        public PackData GetPack()
        {
            return pack;
        }

        public static PackZoomPanel Get()
        {
            return instance;
        }
    }
}
