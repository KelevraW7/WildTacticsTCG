using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TcgEngine.UI
{
    /// <summary>
    /// Ventana de skins de una criatura: Base y los cuatro premios de maestría, uno al lado de otro.
    /// Se monta entera por código con el kit WildTactics.
    /// </summary>
    public class SkinWindow : MonoBehaviour
    {
        private const float SLOT_WIDTH = 250f;
        private const float SLOT_HEIGHT = 375f;
        private const float GAP = 36f;
        private const string NOTE = "Las skins son solo estéticas: no cambian los valores ni las habilidades de la criatura.";

        private CardData card;
        private UnityAction on_change;
        private RectTransform content;

        public static SkinWindow Create(Transform canvas)
        {
            ShopStyle style = ShopStyle.Get();

            RectTransform root = ShopStyle.CreateRect("SkinWindow", canvas, Vector2.zero, new Vector2(2600f, 1600f));
            SkinWindow window = root.gameObject.AddComponent<SkinWindow>();

            //Fondo oscurecido: pulsar fuera cierra la ventana
            Image dim = root.gameObject.AddComponent<Image>();
            dim.color = ShopStyle.Dim;
            Button dim_button = root.gameObject.AddComponent<Button>();
            dim_button.transition = Selectable.Transition.None;
            dim_button.onClick.AddListener(window.Close);

            Image frame = ShopStyle.CreateImage("Frame", root, Vector2.zero, new Vector2(1560f, 740f), style.panel_frame);

            //Mismo tamaño, esquina y hover que la X de Maestrías
            Image close = ShopStyle.CreateImage("Close", frame.transform, new Vector2(741f, 330f), new Vector2(70f, 70f), style.close_button);
            close.preserveAspect = true;
            Button close_button = close.gameObject.AddComponent<Button>();
            style.SetCloseHover(close_button, close);
            close_button.onClick.AddListener(window.Close);

            window.content = ShopStyle.CreateRect("Content", frame.transform, Vector2.zero, frame.rectTransform.sizeDelta);
            window.gameObject.SetActive(false);
            return window;
        }

        //Pop-up que enseña la skin recién reclamada; se destruye al cerrarlo
        public static void ShowUnlocked(Transform canvas, CardSkinData skin)
        {
            ShopStyle style = ShopStyle.Get();

            RectTransform root = ShopStyle.CreateRect("SkinUnlocked", canvas, Vector2.zero, new Vector2(2600f, 1600f));
            root.gameObject.AddComponent<Image>().color = ShopStyle.Dim; //Tapa lo que hay detrás

            Image frame = ShopStyle.CreateImage("Frame", root, Vector2.zero, new Vector2(700f, 940f), style.panel_frame);

            Text title = ShopStyle.CreateText("Title", frame.transform, new Vector2(0f, 405f), new Vector2(600f, 60f), style.title_font, 40, ShopStyle.Gold, FontStyle.Bold);
            title.text = "¡NUEVA SKIN!";

            Vector2 art_pos = new Vector2(0f, 70f);
            Image border = ShopStyle.CreateImage("Border", frame.transform, art_pos, new Vector2(396f, 586f), null);
            border.color = ShopStyle.Gold;
            Image art = ShopStyle.CreateImage("Art", frame.transform, art_pos, new Vector2(386.7f, 580f), skin.illustration);
            art.preserveAspect = true;

            Text name = ShopStyle.CreateText("Name", frame.transform, new Vector2(0f, -258f), new Vector2(600f, 44f), style.title_font, 32, ShopStyle.Cream, FontStyle.Bold);
            name.text = skin.title;

            Text note = ShopStyle.CreateText("Note", frame.transform, new Vector2(0f, -318f), new Vector2(560f, 60f), style.text_font, 20, ShopStyle.Cream);
            note.text = NOTE;

            Button accept = style.CreateButton("Accept", frame.transform, new Vector2(0f, -394f), new Vector2(260f, 64f), "ACEPTAR", 26, true);
            accept.onClick.AddListener(() => Destroy(root.gameObject));
        }

        public void Show(CardData card, UnityAction on_change)
        {
            this.card = card;
            this.on_change = on_change;
            transform.SetAsLastSibling(); //Por encima de la barra de menú
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Refresh()
        {
            foreach (Transform child in content)
                Destroy(child.gameObject);

            ShopStyle style = ShopStyle.Get();
            Text title = ShopStyle.CreateText("Title", content, new Vector2(0f, 300f), new Vector2(1200f, 70f), style.title_font, 40, ShopStyle.Gold, FontStyle.Bold);
            title.text = "SKINS DE " + card.GetTitle().ToUpper();

            Text note = ShopStyle.CreateText("Note", content, new Vector2(0f, -310f), new Vector2(1300f, 30f), style.text_font, 20, ShopStyle.Cream);
            note.text = NOTE;

            UserData udata = Authenticator.Get()?.UserData;
            int equipped = card.GetEquippedSkinIndex(udata);
            int count = MasterySystem.SKIN_NAMES.Length + 1; //Base + premios

            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * (SLOT_WIDTH + GAP);
                AddSlot(udata, i, x, i == equipped);
            }
        }

        //index 0 es la base; 1..4 las skins de los tiers I-IV
        private void AddSlot(UserData udata, int index, float x, bool equipped)
        {
            ShopStyle style = ShopStyle.Get();
            int level = index * MasterySystem.LEVELS_PER_TIER;
            CardSkinData skin = index > 0 ? card.GetMasterySkin(level) : null;
            bool has_art = index == 0 || (skin != null && skin.illustration != null);
            bool unlocked = index == 0 || (has_art && udata != null && udata.HasReward(MasterySystem.GetClaimKey(card.id, level)));

            Vector2 pos = new Vector2(x, 50f);
            float thickness = equipped ? 8f : 3f;

            Image border = ShopStyle.CreateImage("Border", content, pos, new Vector2(SLOT_WIDTH + thickness * 2f, SLOT_HEIGHT + thickness * 2f), null);
            border.color = equipped ? ShopStyle.Gold : ShopStyle.Bronze;

            Image back = ShopStyle.CreateImage("Back", content, pos, new Vector2(SLOT_WIDTH, SLOT_HEIGHT), null);
            back.color = new Color(0.06f, 0.05f, 0.04f);

            //Sin arte todavía se ve la silueta de la base
            Sprite sprite = index > 0 && has_art ? skin.illustration : card.GetFullArt(VariantData.GetDefault());
            Image art = ShopStyle.CreateImage("Art", content, pos, new Vector2(SLOT_WIDTH, SLOT_HEIGHT), sprite);
            art.preserveAspect = true;
            float light = unlocked ? 1f : has_art ? 0.35f : 0.12f;
            art.color = new Color(light, light, light);

            if (!has_art)
            {
                Text soon = ShopStyle.CreateText("Soon", content, pos, new Vector2(SLOT_WIDTH, 60f), style.title_font, 26, ShopStyle.Cream, FontStyle.Bold);
                soon.text = "Próximamente";
            }

            Text name = ShopStyle.CreateText("Name", content, new Vector2(x, -175f), new Vector2(SLOT_WIDTH + GAP, 40f), style.title_font, 24, unlocked ? ShopStyle.Cream : ShopStyle.Bronze, FontStyle.Bold);
            name.text = index == 0 ? card.GetTitle() : MasterySystem.SKIN_NAMES[index - 1] + " " + card.GetTitle();

            Vector2 state_pos = new Vector2(x, -245f);
            if (unlocked && !equipped)
            {
                Button equip = style.CreateButton("Equip", content, state_pos, new Vector2(200f, 62f), "EQUIPAR", 24, true);
                equip.onClick.AddListener(() => Equip(index));
                return;
            }

            Text state = ShopStyle.CreateText("State", content, state_pos, new Vector2(SLOT_WIDTH, 70f), style.text_font, 24, equipped ? ShopStyle.Gold : ShopStyle.Cream);
            if (equipped)
                state.text = "EQUIPADA";
            else if (has_art && udata != null && udata.GetMasteryLevel(card.id) >= level)
                state.text = "Reclámala en Maestrías";
            else
                state.text = "Completa el Tier " + MasterySystem.GetRomanNumeral((MasterySystem.MasteryTier)index);
        }

        private void Equip(int index)
        {
            UserData udata = Authenticator.Get()?.UserData;
            if (udata == null)
                return;

            udata.SetSkinIndex(card.id, index);
            _ = Authenticator.Get().SaveUserData();
            Refresh();
            on_change?.Invoke();
        }
    }
}
