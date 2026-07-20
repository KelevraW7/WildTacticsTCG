using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine.Client;
using TcgEngine;

namespace TcgEngine.UI
{
    /// <summary>
    /// In the game scene, the CardPreviewUI is what shows the card in big with extra info when hovering a card
    /// </summary>

    public class CardPreviewUI : MonoBehaviour
    {
        public UIPanel ui_panel;
        public CardUI card_ui;
        public Text desc;
        public float hover_delay_board = 0.7f;
        public float hover_delay_hand = 0.4f;
        public float hover_delay_mobile = 0.1f;

        public RectTransform[] side_rows;
        public StatusLine[] status_lines;
        public EffectLine[] effect_lines;

        private float preview_timer = 0f;
        private Vector2[] start_pos;

        private void Start()
        {
            start_pos = new Vector2[side_rows.Length];
            for (int i = 0; i < side_rows.Length; i++)
            {
                start_pos[i] = side_rows[i].anchoredPosition;
            }
        }

        void Update()
        {
            if (!GameClient.Get().IsReady())
                return;

            foreach (StatusLine line in status_lines)
                line.Hide();
            foreach (EffectLine line in effect_lines)
                line.Hide();

            PlayerControls controls = PlayerControls.Get();
            HandCard hcard = HandCard.GetFocus();
            BoardCard bcard = BoardCard.GetFocus();
            Card histcard = TurnHistoryLine.GetHoverCard();
            Card secret_card = SecretIconUI.GetHoverCard();

            // Cartas de evento (zona face-up inferior) y escenario (slot izquierdo)
            EventHandCard ecard_focused    = EventHandCard.GetFocus();
            CardData      scenario_focused = BoardScenario.GetFocusData();

            float delay = hcard != null ? hover_delay_hand : hover_delay_board;
            if (ecard_focused != null || scenario_focused != null) delay = hover_delay_hand;
            if (GameTool.IsMobile()) delay = hover_delay_mobile;

            // Escenario tiene prioridad sobre bcard (bcard puede quedar "pegado" al último hover)
            Card pcard = hcard != null ? hcard?.GetCard()
                       : (scenario_focused == null ? bcard?.GetFocusCard() : null);
            if (pcard == null) pcard = histcard;
            if (pcard == null) pcard = secret_card;
            if (pcard == null && ecard_focused != null)
                pcard = ecard_focused.GetCard();

            bool hover_only = !Input.GetMouseButton(0) && !HandCardArea.Get().IsDragging();
            bool has_focus  = pcard != null || scenario_focused != null;
            bool should_show_preview = hover_only && has_focus && !GameUI.IsUIOpened();

            if (should_show_preview)
                preview_timer += Time.deltaTime;
            else
                preview_timer = 0f;

            bool show_preview = should_show_preview && preview_timer >= delay;
            ui_panel.SetVisible(show_preview);

            if (show_preview)
            {
                // ── Escenario: solo tenemos CardData, no un Card vivo ─────────────
                if (pcard == null && scenario_focused != null)
                {
                    card_ui.SetCard(scenario_focused, VariantData.GetDefault());

                    string cdesc = scenario_focused.GetDesc();
                    string adesc = scenario_focused.GetAbilitiesDesc();
                    this.desc.text = !string.IsNullOrWhiteSpace(cdesc)
                        ? cdesc + "\n\n" + adesc
                        : adesc;
                    // Los escenarios no tienen status en curso, no hay líneas extra
                    foreach (StatusLine line in status_lines) line.Hide();
                    return;
                }

                // ── Caso normal: Card con toda su información ─────────────────────
                CardData icard = pcard.CardData;
                card_ui.SetCard(icard, pcard.VariantData);

                string desc_c = icard.GetDesc();
                this.desc.text = desc_c ?? "";

                //Abilities — todas (base y extra) con icono en StatusLine
                int index = 0;
                foreach (AbilityData ability in pcard.GetAbilities())
                {
                    if (index < status_lines.Length && !string.IsNullOrWhiteSpace(ability.desc))
                    {
                        status_lines[index].SetLine(pcard.CardData, ability);
                        index++;
                    }
                }

                // Active effects (escenario, equipamiento futuro...)
                var effects = ActiveEffectHelper.GetActiveEffects(GameClient.Get().GetGameData(), pcard);
                int ei = 0;
                foreach (ActiveEffect eff in effects)
                {
                    if (ei < effect_lines.Length)
                    {
                        effect_lines[ei].SetLine(eff);
                        ei++;
                    }
                }

            }

        }
    }
}
