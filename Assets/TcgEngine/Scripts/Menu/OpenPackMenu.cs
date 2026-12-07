using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine.UI;

namespace TcgEngine.Client
{
    /// <summary>
    /// Main script for the open pack scene
    /// </summary>

    public class OpenPackMenu : MonoBehaviour
    {
        public GameObject card_prefab;

        private bool revealing = false;
        private Text new_cards_hint;

        private static OpenPackMenu instance;

        void Awake()
        {
            instance = this;
        }

        void Start()
        {
            ApplyStyle();
        }

        //Fondo, botón de volver y aviso de cartas nuevas con el estilo del juego
        private void ApplyStyle()
        {
            ShopStyle style = ShopStyle.Get();
            if (style == null)
                return;

            SetBackground(style);

            GameObject back = GameObject.Find("Back");
            if (back == null)
                return;

            StyleBackButton(style, back);

            RectTransform hint = ShopStyle.CreateRect("NewCardsHint", back.transform.parent, new Vector2(0f, 170f), new Vector2(1200f, 60f));
            hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0f);
            new_cards_hint = ShopStyle.CreateText("Text", hint, Vector2.zero, hint.sizeDelta, style.text_font, 34, ShopStyle.Cream);
            new_cards_hint.text = "Las cartas nuevas se suman a tu colección y ya pueden aparecer en tus partidas.";
            new_cards_hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            new_cards_hint.enabled = false;
        }

        private void SetBackground(ShopStyle style)
        {
            Transform bg = transform.Find("BG");
            SpriteRenderer render = bg != null ? bg.GetComponent<SpriteRenderer>() : null;
            Camera cam = Camera.main;
            if (render == null || cam == null)
                return;

            render.sprite = style.background;
            render.drawMode = SpriteDrawMode.Simple;
            render.color = Color.white;

            //Cubrir toda la pantalla sin deformar la imagen
            float height = cam.orthographicSize * 2f;
            float width = height * cam.aspect;
            Vector3 size = style.background.bounds.size;
            float scale = Mathf.Max(width / size.x, height / size.y);
            bg.localScale = new Vector3(scale, scale, 1f);
            bg.position = new Vector3(cam.transform.position.x, cam.transform.position.y, bg.position.z);
        }

        private void StyleBackButton(ShopStyle style, GameObject back)
        {
            for (int i = 0; i < back.transform.childCount; i++)
                back.transform.GetChild(i).gameObject.SetActive(false); //Flecha antigua

            RectTransform rect = back.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, 84f);
            rect.anchoredPosition = new Vector2(150f, 70f);

            Image image = back.GetComponent<Image>();
            image.sprite = style.button;
            image.type = Image.Type.Simple;
            image.color = Color.white;

            Button button = back.GetComponent<Button>();
            if (button != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                SpriteState state = new SpriteState();
                state.highlightedSprite = style.button_hover;
                state.pressedSprite = style.button_hover;
                button.spriteState = state;
            }

            Text label = ShopStyle.CreateText("Label", back.transform, Vector2.zero, rect.sizeDelta, style.title_font, 32, ShopStyle.Cream, FontStyle.Bold);
            label.text = "VOLVER";
        }

        public void ShowNewCardsHint()
        {
            if (new_cards_hint != null)
                new_cards_hint.enabled = true;
        }

        void Update()
        {
            if (revealing)
            {
                // Seguridad: si no hay cartas en escena, desbloquear inmediatamente
                if (PackCard.GetAll().Count == 0)
                {
                    StopReveal();
                    return;
                }

                if (Input.GetMouseButtonDown(0))
                {
                    bool all_revealed = true;
                    foreach (PackCard card in PackCard.GetAll())
                    {
                        if (!card.IsRevealed())
                            all_revealed = false;
                    }

                    if (all_revealed)
                        StopReveal();
                }
            }
        }

        public void OpenPack(string pack_tid)
        {
            PackData pack = PackData.Get(pack_tid);
            if (pack != null)
            {
                OpenPack(pack);
            }
        }

        public void OpenPack(PackData pack)
        {
            if (Authenticator.Get().IsApi())
            {
                OpenPackApi(pack);
            }
            if (Authenticator.Get().IsTest())
            {
                OpenPackTest(pack);
            }
        }
        
        public async void OpenPackTest(PackData pack)
        {
            UserData udata = Authenticator.Get().UserData;
            if (!udata.HasPack(pack.id))
                return;

            List<UserCardData> cards = new List<UserCardData>();
            List<CardData> all_cards = CardData.GetAll(pack);

            if (pack.type == PackType.Random)
            {
                for (int i = 0; i < pack.cards; i++)
                {
                    RarityData rarity = GetRandomRarity(pack, i == 0);
                    VariantData variant = GetRandomVariant(pack);
                    List<CardData> vcards = GetCardArray(all_cards, rarity);
                    if (vcards.Count > 0)
                    {
                        CardData card = vcards[Random.Range(0, vcards.Count)];
                        cards.Add(new UserCardData(card, variant));
                    }
                }
            }

            if (pack.type == PackType.Fixed)
            {
                for (int i = 0; i < Mathf.Min(pack.cards, all_cards.Count); i++)
                {
                    CardData card = all_cards[i];
                    cards.Add(new UserCardData(card, VariantData.GetDefault()));
                }
            }

            // ── Pools completos con igual probabilidad ─────────────────────────────
            if (pack.type == PackType.AllCreatures || pack.type == PackType.AllEvents)
            {
                List<CardData> pool;
                if (pack.type == PackType.AllCreatures)
                    pool = CardData.GetAll().FindAll(c => c.IsCharacter());
                else
                    pool = CardData.GetAll().FindAll(c => c.IsEvent());

                VariantData def = VariantData.GetDefault();
                for (int i = 0; i < pack.cards; i++)
                {
                    if (pool.Count == 0) break;
                    CardData card = pool[Random.Range(0, pool.Count)];
                    cards.Add(new UserCardData(card, def));
                }
            }

            // Guardia: si no se generaron cartas, no bloquear la UI
            if (cards.Count == 0)
            {
                Debug.LogWarning($"[OpenPack] Pack '{pack.id}' generó 0 cartas. Comprueba el Type y que el pool no esté vacío.");
                return;
            }

            // Revelar primero (PackCard.SetCard comprueba is_new ANTES de añadir)
            RevealCards(pack, cards.ToArray());

            // Guardar en la colección
            udata.AddPack(pack.id, -1);
            foreach (UserCardData card in cards)
                udata.AddCard(card.tid, card.variant, card.quantity);

            // XP por abrir pack
            int pack_xp = ProgressionData.Get()?.xp_pack_open ?? 20;
            udata.xp += pack_xp;
            Debug.Log($"[OpenPack] +{pack_xp} XP por abrir pack");

            await Authenticator.Get().SaveUserData();
            HandPackArea.Get().LoadPacks();
        }

        public async void OpenPackApi(PackData pack)
        {
            UserData udata = Authenticator.Get().UserData;
            if (!udata.HasPack(pack.id))
                return;

            udata.AddPack(pack.id, -1);

            OpenPackRequest req = new OpenPackRequest();
            req.pack = pack.id;

            string url = ApiClient.ServerURL + "/users/packs/open";
            string json = ApiTool.ToJson(req);

            WebResponse res = await ApiClient.Get().SendPostRequest(url, json);
            if (res.success)
            {
                UserCardData[] cards = ApiTool.JsonToArray<UserCardData>(res.data);
                RevealCards(pack, cards);

                // XP por abrir pack
                UserData udata2 = Authenticator.Get().UserData;
                if (udata2 != null)
                {
                    int pack_xp2 = ProgressionData.Get()?.xp_pack_open ?? 20;
                    udata2.xp += pack_xp2;
                    Debug.Log($"[OpenPack] +{pack_xp2} XP por abrir pack");
                    await Authenticator.Get().SaveUserData();
                }
            }

            HandPackArea.Get().LoadPacks();
        }

        public void RevealCards(PackData pack, UserCardData[] cards)
        {
            UserData udata = Authenticator.Get().UserData;
            CardbackData cb = CardbackData.Get(udata.cardback);
            HandPackArea.Get().Lock(true);
            revealing = true;

            int index = 0;
            foreach (UserCardData card in cards)
            {
                CardData icard = CardData.Get(card.tid);
                VariantData variant = VariantData.Get(card.variant);
                if (icard != null && variant != null)
                {
                    GameObject cobj = Instantiate(card_prefab, new Vector3(0f, -3f, 0f), Quaternion.identity);
                    PackCard pcard = cobj.GetComponent<PackCard>();
                    pcard.SetCard(pack, icard, variant);
                    BoardRef bref = BoardRef.Get(BoardRefType.PackCard, index);
                    Vector3 pos = bref != null ? bref.transform.position : Vector3.zero;
                    pcard.SetTarget(pos);
                    index++;
                }
            }
        }

        private List<CardData> GetCardArray(List<CardData>  all_cards, RarityData rarity)
        {
            List<CardData> cards = new List<CardData>();
            foreach (CardData acard in all_cards)
            {
                if (acard.rarity == rarity)
                    cards.Add(acard);
            }
            return cards;
        }

        private RarityData GetRandomRarity(PackData pack, bool is_first)
        {
            PackRarity[] rarities = is_first ? pack.rarities_1st : pack.rarities;
            if (rarities == null || rarities.Length == 0)
                return RarityData.GetFirst();

            int total = 0;
            foreach (PackRarity rarity in rarities)
            {
                total += rarity.probability;
            }

            int rvalue = Mathf.FloorToInt(Random.value * total);
            for (int i = 0; i < rarities.Length; i++)
            {
                PackRarity rarity = rarities[i];
                if (rvalue < rarity.probability)
                {
                    return rarity.rarity;
                }
                rvalue -= rarity.probability;
            }
            return RarityData.GetFirst();
        }

        private VariantData GetRandomVariant(PackData pack)
        {
            PackVariant[] variants = pack.variants;
            if (variants == null || variants.Length == 0)
                return VariantData.GetDefault();

            int total = 0;
            foreach (PackVariant variant in variants)
            {
                total += variant.probability;
            }

            int rvalue = Mathf.FloorToInt(Random.value * total);
            for (int i = 0; i < variants.Length; i++)
            {
                PackVariant variant = variants[i];
                if (rvalue < variant.probability)
                {
                    return variant.variant;
                }
                rvalue -= variant.probability;
            }
            return VariantData.GetDefault();
        }

        public void StopReveal()
        {
            revealing = false;
            HandPackArea.Get().Lock(false);
            if (new_cards_hint != null)
                new_cards_hint.enabled = false;
            foreach (PackCard card in PackCard.GetAll())
            {
                card.Remove();
            }
        }

        public void OnClickBack()
        {
            MainMenu.OpenShopOnLoad();
            SceneNav.GoTo("Menu");
        }

        public static OpenPackMenu Get()
        {
            return instance;
        }
    }

}