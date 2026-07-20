using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TcgEngine.UI;

namespace TcgEngine.Client
{
    /// <summary>
    /// Representa una única carta de evento en la zona face-up (BoardEventHand).
    ///
    /// Hover  : preview de la carta en grande (CardPreviewUI).
    /// Drag   : arrastra la carta; al soltarla sobre el tablero se juega.
    ///          El tablero se oscurece mientras se arrastra.
    ///
    /// Requiere en escena (busca por nombre):
    ///   "BoardDropZone"  → RectTransform transparente que cubre el tablero
    ///   "BoardOverlay"   → Image semitransparente oscura sobre el tablero (desactivada por defecto)
    ///
    /// Estructura de prefab recomendada:
    ///   EventHandCard (RectTransform)
    ///   ├── Frame      (Image – borde/fondo decorativo, opcional)
    ///   ├── BoardImage (Image – art_board)
    ///   ├── TitleBg    (Image – franja semitransparente, opcional)
    ///   └── TitleLabel (Text  – nombre de la carta)
    /// </summary>
    public class EventHandCard : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Referencias del prefab")]
        public Image  board_image;      // Muestra card.CardData.art_board
        public Image  frame_image;      // Marco de la carta (GetFrameBoard) — silver_frame para eventos
        public Text   title_label;      // Muestra card.CardData.GetTitle()
        public Image  hover_highlight;  // Borde luminoso al hacer hover (puede ser null)
        public Sprite cardback_sprite;  // Reverso que se muestra cuando es carta del rival

        [Header("Animación")]
        public float hover_lift   = 12f;   // Píxeles que sube al hacer hover
        public float anim_speed   = 10f;

        // ── Estado ────────────────────────────────────────────────────────────────
        private string  card_uid;
        private bool    is_opponent;
        private bool    hovering;
        private bool    is_dragging;
        private int     sibling_index_before_drag;
        private Vector2 base_pos;       // asignado por BoardEventHand, no al Awake

        // ── Estado de animación ───────────────────────────────────────────────────
        public bool IsVanishing { get; private set; }

        // ── Componentes cacheados ─────────────────────────────────────────────────
        private RectTransform rt;
        private Canvas        parent_canvas;
        private CanvasGroup   canvas_group;

        // ── Referencias de escena (búsqueda lazy) ─────────────────────────────────
        private RectTransform drop_zone;    // "BoardDropZone"
        private GameObject    board_overlay; // "BoardOverlay"
        private bool          refs_searched;

        // ── Foco global (leído por CardPreviewUI) ─────────────────────────────────
        private static EventHandCard s_focused;
        public  static EventHandCard GetFocus() => s_focused;

        // ─────────────────────────────────────────────────────────────────────────

        void Awake()
        {
            rt            = GetComponent<RectTransform>();
            parent_canvas = GetComponentInParent<Canvas>();
            canvas_group  = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>
        /// BoardEventHand llama a esto cada vez que recalcula el layout horizontal.
        /// La carta anima desde/hacia este punto aplicando el lift del hover.
        /// </summary>
        public void SetBasePosition(Vector2 pos)
        {
            base_pos = pos;
        }

        void Update()
        {
            if (is_dragging) return; // El drag mueve la carta: no interferir
            if (!GameClient.Get().IsReady()) return;

            Card card = GetCard();
            if (card == null) return;

            // ── Imagen del board art ──────────────────────────────────────────────
            if (board_image != null && card.CardData != null)
                board_image.sprite = is_opponent && cardback_sprite != null
                    ? cardback_sprite
                    : card.CardData.art_board;

            // ── Marco de la carta ─────────────────────────────────────────────────
            if (frame_image != null && card.CardData != null)
                frame_image.sprite = card.CardData.GetFramePreview();

            // ── Título (oculto para el rival) ─────────────────────────────────────
            if (title_label != null)
            {
                title_label.enabled = !is_opponent;
                if (!is_opponent && card.CardData != null)
                    title_label.text = card.CardData.GetTitle();
            }

            // ── Highlight ────────────────────────────────────────────────────────
            if (hover_highlight != null)
                hover_highlight.enabled = hovering;

            // ── Lift al hacer hover ───────────────────────────────────────────────
            if (rt != null)
            {
                float target_y = hovering ? base_pos.y + hover_lift : base_pos.y;
                rt.anchoredPosition = Vector2.Lerp(
                    rt.anchoredPosition,
                    new Vector2(base_pos.x, target_y),
                    Time.deltaTime * anim_speed);
            }
        }

        /// <summary>Llamado por BoardEventHand al instanciar esta carta.</summary>
        public void Init(string uid, bool opponent)
        {
            card_uid    = uid;
            is_opponent = opponent;

            Card card = GetCard();
            if (card == null) return;

            if (board_image != null && card.CardData != null)
                board_image.sprite = is_opponent && cardback_sprite != null
                    ? cardback_sprite
                    : card.CardData.art_board;
            if (frame_image != null && card.CardData != null)
                frame_image.sprite = card.CardData.GetFramePreview();
            if (title_label != null)
            {
                title_label.enabled = !is_opponent;
                if (!is_opponent && card.CardData != null)
                    title_label.text = card.CardData.GetTitle();
            }
        }

        // ── Hover ─────────────────────────────────────────────────────────────────

        public void OnPointerEnter(PointerEventData _)
        {
            if (is_dragging || is_opponent) return;
            hovering  = true;
            s_focused = this;
        }

        public void OnPointerExit(PointerEventData _)
        {
            if (is_dragging) return; // Unity dispara Exit al iniciar drag; ignorarlo
            hovering = false;
            if (s_focused == this) s_focused = null;
        }

        // ── Drag ──────────────────────────────────────────────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (is_opponent) return;
            if (!CanPlay())
            {
                Debug.LogWarning($"[EventHandCard] No se puede jugar ahora (uid={card_uid}): no es tu turno o ya atacaste este turno.");
                return;
            }

            is_dragging = true;
            hovering    = false;
            if (s_focused == this) s_focused = null;

            // Llevar la carta al frente visualmente
            sibling_index_before_drag = transform.GetSiblingIndex();
            transform.SetAsLastSibling();

            EnsureSceneRefs();
            if (board_overlay != null) board_overlay.SetActive(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!is_dragging) return;

            // Convertir posición de pantalla a posición local en el padre
            RectTransform parent_rt = transform.parent as RectTransform;
            Camera cam = parent_canvas != null ? parent_canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent_rt, eventData.position, cam, out Vector2 localPos))
            {
                rt.anchoredPosition = localPos;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!is_dragging) return;
            is_dragging = false;

            if (board_overlay != null) board_overlay.SetActive(false);
            transform.SetSiblingIndex(sibling_index_before_drag);

            // Comprobar si se soltó sobre la zona de tablero
            bool dropped_on_board = drop_zone != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    drop_zone, eventData.position,
                    parent_canvas != null ? parent_canvas.worldCamera : null);

            if (dropped_on_board)
            {
                Card card = GetCard();
                if (card != null)
                {
                    // Si el evento requiere un objetivo concreto (p.ej. equipar), se resuelve
                    // directamente desde el punto donde se soltó, igual que hace HandCard con
                    // hechizos/equipamiento normales. Para el resto de eventos (todo el tablero,
                    // aleatorio, etc.) esta slot simplemente no se usa y el comportamiento no cambia.
                    Slot slot = Slot.None;
                    if (card.CardData != null && card.CardData.HasAbility(AbilityTrigger.OnPlay, AbilityTarget.PlayTarget))
                    {
                        Vector3 board_pos = GameBoard.Get().RaycastMouseBoard();
                        BSlot bslot = BSlot.GetNearest(board_pos);
                        if (bslot != null)
                            slot = bslot.GetSlot(board_pos);
                    }

                    GameClient.Get().PlayCard(card, slot);
                    Debug.Log($"[EventHandCard] Carta de evento jugada (drag): {card.card_id} (uid={card.uid})");
                    return; // La carta se destruirá cuando BoardEventHand actualice la mano
                }
                Debug.LogWarning($"[EventHandCard] Drop sobre el tablero pero GetCard() devolvió null (uid={card_uid}).");
            }
            else
            {
                Debug.LogWarning($"[EventHandCard] No se soltó sobre el tablero (uid={card_uid}): drop_zone={(drop_zone != null ? "ok" : "NULL")}.");
            }

            // Snap back si no se jugó
            rt.anchoredPosition = base_pos;
        }

        private void OnDisable()
        {
            hovering    = false;
            is_dragging = false;
            if (s_focused == this) s_focused = null;
            if (board_overlay != null) board_overlay.SetActive(false);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private bool CanPlay()
        {
            if (is_opponent) return false;
            Game gdata = GameClient.Get()?.GetGameData();
            if (gdata == null) return false;
            Player player = gdata.GetPlayer(GameClient.Get().GetPlayerID());
            return gdata.IsPlayerActionTurn(player) && !gdata.has_attacked_this_turn;
        }

        public Card GetCard()
            => GameClient.Get()?.GetGameData()?.GetCard(card_uid);

        public string CardUID => card_uid;

        // ── Animaciones ───────────────────────────────────────────────────────────

        public void PlayVanish(System.Action onComplete)
        {
            if (IsVanishing) return;
            IsVanishing = true;
            StartCoroutine(VanishRoutine(onComplete));
        }

        public void PlaySpawn()
        {
            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator VanishRoutine(System.Action onComplete)
        {
            float duration = 0.4f;
            float elapsed  = 0f;
            Vector3 startScale = transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                if (canvas_group != null) canvas_group.alpha = Mathf.Lerp(1f, 0f, t);
                yield return null;
            }
            onComplete?.Invoke();
        }

        private IEnumerator SpawnRoutine()
        {
            float duration = 0.35f;
            float elapsed  = 0f;
            transform.localScale = Vector3.zero;
            if (canvas_group != null) canvas_group.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, t);
                if (canvas_group != null) canvas_group.alpha = Mathf.Lerp(0f, 1f, t);
                yield return null;
            }

            transform.localScale = Vector3.one;
            if (canvas_group != null) canvas_group.alpha = 1f;
        }

        /// <summary>Busca los objetos de escena la primera vez que se arrastra.
        /// Usa GetComponentsInChildren(true) para encontrar también objetos desactivados.</summary>
        private void EnsureSceneRefs()
        {
            if (refs_searched) return;

            // Buscar desde la raíz del canvas padre (incluye objetos desactivados)
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.transform : transform.root;

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "BoardDropZone" && drop_zone == null)
                    drop_zone = t.GetComponent<RectTransform>();
                if (t.name == "BoardOverlay" && board_overlay == null)
                    board_overlay = t.gameObject;
            }

            if (drop_zone == null)
                Debug.LogWarning("[EventHandCard] No se encontró 'BoardDropZone'.");
            if (board_overlay == null)
                Debug.LogWarning("[EventHandCard] No se encontró 'BoardOverlay'.");

            // Solo marcar como buscado si encontramos ambas referencias; si alguna falló
            // (p.ej. el Canvas padre aún no estaba listo en el primer drag), reintentar
            // en el próximo drag en vez de dejar esta carta inutilizable para siempre.
            refs_searched = drop_zone != null && board_overlay != null;
        }
    }
}
