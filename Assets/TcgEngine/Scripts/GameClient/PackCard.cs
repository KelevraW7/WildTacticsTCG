using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine.UI;
using TcgEngine.FX;

namespace TcgEngine.Client
{
    /// <summary>
    /// Visual representation of a card found in a pack (once opened)
    /// The card can be flipped by clicking on it
    /// </summary>

    public class PackCard : MonoBehaviour
    {
        public float move_speed = 5f;
        public float flip_speed = 10f;

        public SpriteRenderer cardback;
        public CardUI card_ui;

        public GameObject new_card;

        [Header("FX")]
        public GameObject card_flip_fx;
        public GameObject card_rare_flip_fx;
        public AudioClip card_flip_audio;
        public AudioClip card_rare_flip_audio;

        [Header("FX carta nueva")]
        public GameObject new_card_fx;          // Efecto de partículas al revelar carta nueva
        public Color      new_card_flash_color  = new Color(1f, 0.85f, 0.25f, 1f); // Dorado
        public float      new_card_flash_in     = 0.12f; // segundos para llegar al dorado
        public float      new_card_flash_out    = 1.4f;  // segundos para volver al color base

        private CardData icard;
        private VariantData variant;

        private Vector3 target;
        private Quaternion rtarget;
        private bool revealed = false;
        private bool removed = false;
        private bool is_new = false;
        private float timer = 0f;
        private CanvasGroup front_group;
        private SpriteRenderer rim;     //Borde dorado fijo de carta nueva
        private SpriteRenderer burst;   //Destello al girar una carta nueva
        private float rim_timer = 0f;
        private bool animating = false;

        private const float SuspenseTime = 0.55f;
        private const float BurstTime = 0.8f;
        private const float RimMargin = 0.18f; //Cabe en el hueco entre cartas

        private static Sprite rim_sprite;
        private static Sprite burst_sprite;

        private static List<PackCard> card_list = new List<PackCard>();

        void Awake()
        {
            card_list.Add(this);

            front_group = card_ui.GetComponent<CanvasGroup>();
            if (front_group == null)
                front_group = card_ui.gameObject.AddComponent<CanvasGroup>();
        }

        private void OnDestroy()
        {
            card_list.Remove(this);
            if (burst != null)
                Destroy(burst.gameObject);
        }

        void Update()
        {
            transform.position = Vector3.MoveTowards(transform.position, target, move_speed * Time.deltaTime);

            if (revealed)
            {
                timer += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation, rtarget, flip_speed * Time.deltaTime);
            }

            //Boca abajo no se dibuja el frente: los emblemas de ataque/vida sobresalen del dorso
            front_group.alpha = transform.forward.z > 0f ? 1f : 0f;

            UpdateRim();

            if (removed && timer > 4f)
                Destroy(gameObject);
        }

        //Aparece suave y luego "respira" despacio
        private void UpdateRim()
        {
            if (rim == null)
                return;

            rim_timer += Time.deltaTime;
            float alpha = Mathf.Clamp01(rim_timer / SuspenseTime) * (0.85f + 0.15f * Mathf.Sin(rim_timer * 2.6f));
            rim.color = new Color(1f, 1f, 1f, alpha);
        }

        private SpriteRenderer CreateLight(string name, Transform parent, Sprite sprite, int order)
        {
            GameObject obj = new GameObject(name);
            obj.layer = gameObject.layer;
            obj.transform.SetParent(parent, false);

            SpriteRenderer render = obj.AddComponent<SpriteRenderer>();
            render.sprite = sprite;
            render.sortingLayerID = cardback.sortingLayerID;
            render.sortingOrder = order;
            render.color = new Color(1f, 1f, 1f, 0f);
            return render;
        }

        //Tamaño de la cara de la carta en unidades locales de este objeto
        private Vector2 GetCardSize()
        {
            RectTransform rect = card_ui.GetComponent<RectTransform>();
            Vector3 scale = rect.lossyScale;
            Vector3 root = transform.lossyScale;
            return new Vector2(rect.rect.width * Mathf.Abs(scale.x / root.x), rect.rect.height * Mathf.Abs(scale.y / root.y));
        }

        private void RaiseSorting(int offset)
        {
            foreach (SpriteRenderer render in GetComponentsInChildren<SpriteRenderer>(true))
                render.sortingOrder += offset;
            foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
                canvas.sortingOrder += offset;
        }

        //Borde con forma de carta: línea dorada pegada al canto y un resplandor corto
        private static Sprite GetRimSprite(Vector2 card)
        {
            if (rim_sprite != null)
                return rim_sprite;

            const float ppu = 100f;
            const float radius = 0.1f;
            const float line = 0.05f;
            int width = Mathf.CeilToInt((card.x + RimMargin * 2f) * ppu);
            int height = Mathf.CeilToInt((card.y + RimMargin * 2f) * ppu);
            Vector2 inner = card * 0.5f - new Vector2(radius, radius);
            Color core = new Color(1f, 0.93f, 0.62f);
            Color outer = new Color(1f, 0.68f, 0.16f);

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float qx = Mathf.Abs((x + 0.5f - width * 0.5f) / ppu) - inner.x;
                    float qy = Mathf.Abs((y + 0.5f - height * 0.5f) / ppu) - inner.y;
                    float out_x = Mathf.Max(qx, 0f);
                    float out_y = Mathf.Max(qy, 0f);
                    float dist = Mathf.Sqrt(out_x * out_x + out_y * out_y) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;

                    float fade = Mathf.Clamp01((dist - line) / (RimMargin - line));
                    float alpha = dist <= line ? 1f : 0.8f * Mathf.Pow(1f - fade, 1.6f);
                    if (dist < -0.1f)
                        alpha = 0f;

                    Color color = Color.Lerp(core, outer, Mathf.Clamp01(dist / line - 0.4f));
                    color.a = alpha;
                    pixels[y * width + x] = color;
                }
            }

            rim_sprite = CreateSprite(pixels, width, height, ppu);
            return rim_sprite;
        }

        //Luz redonda de 1x1 unidades para el destello
        private static Sprite GetBurstSprite()
        {
            if (burst_sprite != null)
                return burst_sprite;

            const int size = 128;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.4f);
                    pixels[y * size + x] = new Color(1f, 0.82f, 0.35f, alpha);
                }
            }

            burst_sprite = CreateSprite(pixels, size, size, size);
            return burst_sprite;
        }

        private static Sprite CreateSprite(Color[] pixels, int width, int height, float ppu)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), ppu);
        }

        public void SetCard(PackData pack, CardData card, VariantData variant)
        {
            this.icard = card;
            this.variant = variant;

            if (cardback != null)
                cardback.sprite = pack.cardback_img;

            card_ui.SetCard(card, variant);
            //En eventos el texto de abajo repetiría el nombre: mostramos la descripción
            if (card.IsEvent() && card_ui.card_text != null && !string.IsNullOrWhiteSpace(card.GetDesc()))
                card_ui.card_text.text = card.GetDesc();
            new_card?.SetActive(false);
            StyleNewLabel();

            UserData udata = Authenticator.Get().GetUserData();
            is_new = !udata.HasCard(icard.id, variant.id);
        }

        //Rótulo "NUEVA" con la fuente del juego, sin el parpadeo de tamaño
        private void StyleNewLabel()
        {
            ShopStyle style = ShopStyle.Get();
            if (style == null || new_card == null)
                return;

            Text label = new_card.GetComponent<Text>();
            if (label != null)
            {
                label.font = style.title_font;
                label.fontStyle = FontStyle.Bold;
                label.fontSize = 60;
                label.color = ShopStyle.Gold;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
            }

            foreach (Shadow shadow in new_card.GetComponents<Shadow>())
                shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);

            NewCardBadge badge = new_card.GetComponent<NewCardBadge>();
            if (badge != null)
                badge.pulse_amount = 0f;
        }

        public void SetTarget(Vector3 pos)
        {
            target = pos;
            rtarget = Quaternion.Euler(0f, 180f, 0f);
            transform.rotation = rtarget;
        }

        public void Reveal()
        {
            if (revealed)
                return;

            revealed = true;

            if (is_new && OpenPackMenu.Get() != null)
                is_new = OpenPackMenu.Get().ClaimNewCard(icard, variant);

            if (is_new)
                StartCoroutine(RevealNewCard());
            else
                Flip();
        }

        private void Flip()
        {
            rtarget = Quaternion.Euler(0f, 0f, 0f);

            if (icard != null && icard.rarity != null && icard.rarity.rank >= 3) //Los eventos no tienen rareza
            {
                FXTool.DoFX(card_rare_flip_fx, transform.position);
                AudioTool.Get().PlaySFX("pack_open", card_rare_flip_audio);
            }
            else
            {
                FXTool.DoFX(card_flip_fx, transform.position);
                AudioTool.Get().PlaySFX("pack_open", card_flip_audio);
            }
        }

        //Carta nueva: suspense (se levanta y tiembla), giro con destello y se asienta
        private IEnumerator RevealNewCard()
        {
            animating = true;
            Vector3 scale = transform.localScale;
            Vector2 size = GetCardSize();
            RaiseSorting(2); //Al crecer queda por delante de las vecinas

            rim = CreateLight("NewRim", transform, GetRimSprite(size), cardback.sortingOrder - 1);

            float time = 0f;
            while (time < SuspenseTime)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / SuspenseTime);
                transform.localScale = scale * Mathf.Lerp(1f, 1.1f, Mathf.SmoothStep(0f, 1f, k));
                transform.rotation = Quaternion.Euler(0f, 180f, Mathf.Sin(time * 45f) * 3f * k);
                yield return null;
            }

            Flip();
            if (new_card_fx != null)
                FXTool.DoFX(new_card_fx, transform.position);
            StartCoroutine(FlashNewCardBorder());
            OpenPackMenu.Get()?.OnNewCardRevealed(icard, variant);

            //El destello no es hijo de la carta para que no gire con ella
            burst = CreateLight("NewBurst", null, GetBurstSprite(), cardback.sortingOrder - 4); //Detrás de las vecinas
            burst.transform.position = transform.position;
            Vector2 burst_size = new Vector2(size.x * 2.6f, size.y * 2f);

            time = 0f;
            while (time < BurstTime)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / BurstTime);

                float grow = k < 0.3f ? Mathf.Lerp(1.1f, 1.2f, k / 0.3f) : Mathf.Lerp(1.2f, 1f, Mathf.SmoothStep(0f, 1f, (k - 0.3f) / 0.7f));
                transform.localScale = scale * grow;

                float spread = Mathf.Lerp(0.6f, 1.2f, Mathf.Sqrt(k));
                burst.transform.localScale = new Vector3(burst_size.x * spread, burst_size.y * spread, 1f);
                float alpha = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
                burst.color = new Color(1f, 1f, 1f, alpha);

                if (k > 0.35f && new_card != null && !new_card.activeSelf)
                    new_card.SetActive(true); //NewCardBadge hace el rebote

                yield return null;
            }

            transform.localScale = scale;
            RaiseSorting(-2);
            Destroy(burst.gameObject);
            animating = false;
        }

        private IEnumerator FlashNewCardBorder()
        {
            if (card_ui?.frame_image == null) yield break;

            Color original = card_ui.frame_image.color;

            // Flash rápido → dorado
            float t = 0f;
            while (t < new_card_flash_in)
            {
                t += Time.deltaTime;
                card_ui.frame_image.color = Color.Lerp(original, new_card_flash_color, t / new_card_flash_in);
                yield return null;
            }
            card_ui.frame_image.color = new_card_flash_color;

            // Fade suave → color original
            t = 0f;
            while (t < new_card_flash_out)
            {
                t += Time.deltaTime;
                card_ui.frame_image.color = Color.Lerp(new_card_flash_color, original, t / new_card_flash_out);
                yield return null;
            }
            card_ui.frame_image.color = original;
        }

        public void Remove()
        {
            if (removed)
                return;

            removed = true;
            timer = 0f;
            target = Vector3.up * 10f;
        }

        public void OnMouseDown()
        {
            if (!GameUI.IsOverUILayer("UI"))
            {
                Reveal();
            }
        }

        public bool IsRevealed()
        {
            return revealed && !animating && timer > 0.5f;
        }

        public static List<PackCard> GetAll()
        {
            return card_list;
        }
    }
}