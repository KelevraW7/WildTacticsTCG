using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// Friend panel is the panel that contain all your list of friend, and where you can invite new ones
    /// </summary>

    public class FriendPanel : UIPanel
    {
        public ScrollRect friend_scroll;
        public RectTransform friend_content;
        public FriendLine line_prefab;
        public InputField friend_input;
        public TabButton friends_tab;
        public TabButton requests_tab;
        public int online_duration = 10; //In minutes
        public Text test_msg;
        public Text error;

        private List<FriendLine> friend_lines = new List<FriendLine>();

        private static FriendPanel instance;

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            InitLines();
            ApplyStyle();
        }

        //Aspecto del kit WildTactics, montado por código
        private void ApplyStyle()
        {
            ShopStyle style = ShopStyle.Get();

            Image dim = GetComponent<Image>();
            if (dim != null)
                dim.color = ShopStyle.Dim;

            Transform box = transform.Find("Box");
            ShopStyle.Place(box, new Vector2(0f, -40f), new Vector2(1040f, 780f));
            style.SkinFrame(box);

            Text title = ShopStyle.CreateText("Title", box, new Vector2(0f, 326f), new Vector2(600f, 70f), style.title_font, 42, ShopStyle.Gold, FontStyle.Bold);
            title.text = "AMIGOS";

            Transform bar = box.Find("Bar");
            if (bar != null)
                bar.gameObject.SetActive(false);

            Transform close = box.Find("Close");
            style.SkinCloseButton(close, 56f);
            if (close != null)
                close.GetComponent<RectTransform>().anchoredPosition = new Vector2(-55f, -64f);

            SkinTab(style, friends_tab, "MIS AMIGOS", -150f);
            SkinTab(style, requests_tab, "PETICIONES", 150f);

            Image list = friend_scroll.GetComponent<Image>();
            if (list != null)
                list.color = Color.clear;
            RectTransform list_rect = friend_scroll.GetComponent<RectTransform>();
            list_rect.offsetMin = new Vector2(30f, 120f);
            list_rect.offsetMax = new Vector2(-30f, -230f);

            if (test_msg != null)
            {
                ShopStyle.Place(test_msg.transform, new Vector2(0f, -20f), new Vector2(760f, 200f));
                ShopStyle.SkinText(test_msg, style.text_font, 30, ShopStyle.Cream);
                test_msg.alignment = TextAnchor.MiddleCenter;
            }

            Transform line = box.Find("Line");
            if (line != null)
            {
                Image image = line.GetComponent<Image>();
                image.sprite = null;
                image.color = new Color(ShopStyle.Bronze.r, ShopStyle.Bronze.g, ShopStyle.Bronze.b, 0.6f);
                ShopStyle.Place(line, new Vector2(0f, -280f), new Vector2(940f, 2f));
            }

            ShopStyle.Place(friend_input.transform, new Vector2(-215f, -330f), new Vector2(420f, 60f));
            style.SkinInput(friend_input);

            Transform add = box.Find("Add");
            style.SkinButton(add, new Vector2(200f, 70f), "AÑADIR", 22);
            Transform remove = box.Find("Remove");
            style.SkinButton(remove, new Vector2(200f, 70f), "ELIMINAR", 22);
            if (add != null)
                add.GetComponent<RectTransform>().anchoredPosition = new Vector2(115f, -330f);
            if (remove != null)
                remove.GetComponent<RectTransform>().anchoredPosition = new Vector2(330f, -330f);

            ShopStyle.SkinText(error, style.text_font, 26, ShopStyle.Warning);
        }

        //La pestaña activa se marca con el botón iluminado
        private void SkinTab(ShopStyle style, TabButton tab, string label, float x)
        {
            ShopStyle.Place(tab.transform, new Vector2(x, 170f), new Vector2(280f, 76f));

            Image image = tab.GetComponent<Image>();
            image.sprite = style.button;
            image.color = Color.white;

            if (tab.highlight != null)
            {
                Image glow = tab.highlight.GetComponent<Image>();
                glow.sprite = style.button_hover;
                glow.color = Color.white;
            }

            Text text = tab.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                ShopStyle.SkinText(text, style.title_font, 22, ShopStyle.Cream, FontStyle.Bold);
                text.text = label;
            }
        }

        protected override void Start()
        {
            base.Start();

            friends_tab.onClick += RefreshPanel;
            requests_tab.onClick += RefreshPanel;
        }

        private void InitLines()
        {
            int nlines = 100;
            for (int i = 0; i < nlines; i++)
            {
                FriendLine line = AddLine(line_prefab, i);
                line.Hide();
                friend_lines.Add(line);
            }

            friend_scroll.verticalNormalizedPosition = 1f;
        }

        private FriendLine AddLine(FriendLine template, int index)
        {
            GameObject line = Instantiate(template.gameObject, friend_content);
            RectTransform rtrans = line.GetComponent<RectTransform>();
            FriendLine rline = line.GetComponent<FriendLine>();
            rline.onClick += OnClickFriendLine;
            rline.onClickAccept += OnClickFriendAccept;
            rline.onClickReject += OnClickFriendReject;
            rline.onClickWatch += OnClickFriendWatch;
            rline.onClickChallenge += OnClickFriendChallenge;
            return rline;
        }

        private async void RefreshPanel()
        {
            foreach (FriendLine line in friend_lines)
                line.Hide();

            if(test_msg != null)
                test_msg.enabled = Authenticator.Get().IsTest();

            if (!Authenticator.Get().IsApi())
                return;

            string url = ApiClient.ServerURL + "/users/friends/list";
            WebResponse res = await ApiClient.Get().SendGetRequest(url);
            if (res.success)
            {
                FriendResponse contract_list = ApiTool.JsonToObject<FriendResponse>(res.data);
                if (friends_tab.active)
                    SetFriends(contract_list);
                else if (requests_tab.active)
                    SetRequests(contract_list);
            }
        }

        private void SetFriends(FriendResponse contract_list)
        {
            DateTime server_time = DateTime.Parse(contract_list.server_time);
            DateTime login_time = server_time.AddMinutes(-online_duration);

            int index = 0;
            foreach (FriendData user in contract_list.friends)
            {
                if (index < friend_lines.Count)
                {
                    FriendLine line = friend_lines[index];
                    bool valid = DateTime.TryParse(user.last_online_time, out DateTime last_login);
                    bool online = valid && last_login > login_time;
                    line.SetLine(user, online);
                }
                index++;
            }
        }

        private void SetRequests(FriendResponse contract_list)
        {
            DateTime server_time = DateTime.Parse(contract_list.server_time);
            DateTime login_time = server_time.AddMinutes(-10);

            int index = 0;
            foreach (FriendData user in contract_list.friends_requests)
            {
                if (index < friend_lines.Count)
                {
                    FriendLine line = friend_lines[index];
                    bool valid = DateTime.TryParse(user.last_online_time, out DateTime last_login);
                    bool online = valid && last_login > login_time;
                    line.SetLine(user, online, true);
                }
                index++;
            }
        }

        private async void AddFriend(string fuser)
        {
            FriendAddRequest req = new FriendAddRequest();
            req.username = fuser;

            string url = ApiClient.ServerURL + "/users/friends/add";
            string json = ApiTool.ToJson(req);

            WebResponse res = await ApiClient.Get().SendPostRequest(url, json);
            if (res.success)
            {
                RefreshPanel();
            }
            else
            {
                error.text = res.error;
            }
        }

        private async void RemoveFriend(string fuser)
        {
            FriendAddRequest req = new FriendAddRequest();
            req.username = fuser;

            string url = ApiClient.ServerURL + "/users/friends/remove";
            string json = ApiTool.ToJson(req);

            WebResponse res = await ApiClient.Get().SendPostRequest(url, json);
            if (res.success)
            {
                RefreshPanel();
            }
            else
            {
                error.text = res.error;
            }
        }

        public void OnClickBack()
        {
            Hide();
        }

        private void OnClickFriendLine(FriendLine user)
        {

        }

        private void OnClickFriendAccept(FriendLine user)
        {
            FriendData friend = user.GetFriend();
            AddFriend(friend.username);
        }

        private void OnClickFriendReject(FriendLine user)
        {
            FriendData friend = user.GetFriend();
            RemoveFriend(friend.username);
        }

        private void OnClickFriendWatch(FriendLine user)
        {
            FriendData friend = user.GetFriend();
            MainMenu.Get().StartObserve(friend.username);
        }

        private void OnClickFriendChallenge(FriendLine user)
        {
            FriendData friend = user.GetFriend();
            MainMenu.Get().StartChallenge(friend.username);
        }

        public void OnClickAddFriend()
        {
            string fuser = friend_input.text;
            if (string.IsNullOrWhiteSpace(fuser))
                return;

            error.text = "";
            AddFriend(fuser);
        }

        public void OnClickRemoveFriend()
        {
            string fuser = friend_input.text;
            if (string.IsNullOrWhiteSpace(fuser))
                return;

            error.text = "";
            RemoveFriend(fuser);
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            error.text = "";
            friend_input.text = "";
            friends_tab.Activate();
            RefreshPanel();
        }

        public static FriendPanel Get()
        {
            return instance;
        }
    }
}
