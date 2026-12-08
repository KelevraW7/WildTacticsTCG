using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// Scripts to display all stats of a card, 
    /// is used by other script that display cards like BoardCard, and HandCard, CollectionCard..
    /// </summary>

    public class CardUI : MonoBehaviour, IPointerClickHandler
    {
        public Image card_image;
        public Image frame_image;
        public Image team_icon;
        public Image rarity_icon;
        public Image attack_icon;
        public Image hp_icon;
        public Image cost_icon;
        public Text attack;
        public Text hp;
        public Text cost;

        public Text card_title;
        public Text card_text;

        public TraitUI[] stats;

        public MasteryIconUI    mastery_icon;
        public MasteryTierIcon  mastery_tier_icon;

        public UnityAction<CardUI> onClick;
        public UnityAction<CardUI> onClickRight;

        private CardData card;
        private VariantData variant;

        void Awake()
        {

        }

        public void SetCard(Card card)
        {
            if (card == null)
                return;

            SetCard(card.CardData, card.VariantData);
            ApplyTeam(card);
            ApplyGameSkin(card);

            if (attack != null)
                attack.text = card.GetAttack().ToString();
            if (hp != null)
                hp.text = card.GetHP().ToString();

            foreach (TraitUI stat in stats)
                stat.SetCard(card);
        }

        //Si la carta ha cambiado de elemento en partida, muestra el marco y el icono del elemento nuevo
        public void ApplyTeam(Card card)
        {
            if (card == null || string.IsNullOrEmpty(card.team_override))
                return;

            if (frame_image != null)
            {
                Sprite frame = card.GetFramePreview();
                if (frame != null)
                {
                    frame_image.sprite = frame;
                    frame_image.enabled = true;
                }
            }
            if (team_icon != null)
            {
                TeamData team = card.GetTeam();
                team_icon.sprite = team != null ? team.icon : null;
                team_icon.enabled = team_icon.sprite != null;
            }
        }

        public void SetCard(CardData card, VariantData variant)
        {
            if (card == null)
                return;

            this.card = card;
            this.variant = variant;

            if (card_image != null)
                card_image.sprite = card.GetFullArt(variant);
            if (frame_image != null)
            {
                Sprite frame = card.GetFramePreview();
                frame_image.sprite = frame != null ? frame : variant.frame;
                frame_image.enabled = frame_image.sprite != null;
            }
            if (card_title != null)
                card_title.text = card.GetTitle().ToUpper();
            if (card_text != null)
                card_text.text = card.GetAbilitiesNames();

            if (attack_icon != null)
                attack_icon.enabled = card.IsCharacter();
            if (attack != null)
                attack.enabled = card.IsCharacter();
            if (hp_icon != null)
                hp_icon.enabled = card.IsBoardCard() || card.IsEquipment();
            if (hp != null)
                hp.enabled = card.IsBoardCard() || card.IsEquipment();
            if (cost_icon != null)
                cost_icon.enabled = card.type != CardType.Hero;
            if (cost != null)
                cost.enabled = card.type != CardType.Hero;

            if (attack != null)
                attack.text = card.attack.ToString();
            if (hp != null)
                hp.text = card.hp.ToString();

            if (team_icon != null)
            {
                team_icon.sprite = card.team != null ? card.team.icon : null;
                team_icon.enabled = team_icon.sprite != null;
            }

            if (rarity_icon != null)
            {
                rarity_icon.sprite = card.rarity != null ? card.rarity.icon : null;
                rarity_icon.enabled = rarity_icon.sprite != null && card.type != CardType.Hero;
            }

            foreach (TraitUI stat in stats)
                stat.SetCard(card);

            if (card.IsCharacter())
            {
                int level = Authenticator.Get()?.UserData?.GetMasteryLevel(card.id) ?? 0;
                if (mastery_icon != null) mastery_icon.SetMastery(level);
                if (mastery_tier_icon != null)
                {
                    mastery_tier_icon.SetMastery(level);
                    mastery_tier_icon.gameObject.SetActive(true);
                }
            }
            else
            {
                if (mastery_icon != null) mastery_icon.gameObject.SetActive(false);
                if (mastery_tier_icon != null) mastery_tier_icon.gameObject.SetActive(false);
            }

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        //Pone el arte y el nombre de la skin elegida; la carta base si es la 0
        public void ApplySkin(int index)
        {
            if (card == null)
                return;

            CardSkinData skin = index > 0 ? card.GetMasterySkin(index * MasterySystem.LEVELS_PER_TIER) : null;
            if (card_image != null)
                card_image.sprite = skin != null ? skin.illustration : card.GetFullArt(variant);
            if (card_title != null)
                card_title.text = (skin != null ? skin.title : card.GetTitle()).ToUpper();
        }

        //En partida solo las cartas propias llevan la skin equipada; las del rival salen con la base
        public static CardSkinData GetGameSkin(Card card)
        {
            GameClient client = GameClient.Get();
            if (client == null || card == null || card.player_id != client.GetPlayerID())
                return null;

            int index = card.CardData.GetEquippedSkinIndex(Authenticator.Get()?.UserData);
            return card.CardData.GetMasterySkin(index * MasterySystem.LEVELS_PER_TIER);
        }

        public void ApplyGameSkin(Card card)
        {
            CardSkinData skin = GetGameSkin(card);
            if (skin == null)
                return;

            if (card_image != null)
                card_image.sprite = skin.illustration;
            if (card_title != null)
                card_title.text = skin.title.ToUpper();
        }

        public void RefreshMastery()
        {
            if (card == null) return;
            if (card.IsCharacter())
            {
                int level = Authenticator.Get()?.UserData?.GetMasteryLevel(card.id) ?? 0;
                if (mastery_icon != null) mastery_icon.SetMastery(level);
                if (mastery_tier_icon != null)
                {
                    mastery_tier_icon.SetMastery(level);
                    mastery_tier_icon.gameObject.SetActive(true);
                }
            }
        }

        public void SetHP(int hp_value)
        {
            if (hp != null)
                hp.text = hp_value.ToString();
        }

        /// <summary>
        /// Oculta o muestra los indicadores de ataque y HP.
        /// Útil para vistas compactas como la Pokédex, donde el detalle completo
        /// se ve en el preview lateral al hacer clic.
        /// </summary>
        public void SetStatsVisible(bool visible)
        {
            if (attack_icon != null) attack_icon.enabled = visible;
            if (attack      != null) attack.enabled      = visible;
            if (hp_icon     != null) hp_icon.enabled     = visible;
            if (hp          != null) hp.enabled           = visible;
        }

        public void SetMaterial(Material mat)
        {
            if (card_image != null)
                card_image.material = mat;
            if (frame_image != null)
                frame_image.material = mat;
            if (team_icon != null)
                team_icon.material = mat;
            if (rarity_icon != null)
                rarity_icon.material = mat;
            if (attack_icon != null)
                attack_icon.material = mat;
            if (hp_icon != null)
                hp_icon.material = mat;
            if (cost_icon != null)
                cost_icon.material = mat;
        }

        public void SetOpacity(float opacity)
        {
            if (card_image != null)
                card_image.color = new Color(card_image.color.r, card_image.color.g, card_image.color.b, opacity);
            if (frame_image != null)
                frame_image.color = new Color(frame_image.color.r, frame_image.color.g, frame_image.color.b, opacity);
            if (team_icon != null)
                team_icon.color = new Color(team_icon.color.r, team_icon.color.g, team_icon.color.b, opacity);
            if (rarity_icon != null)
                rarity_icon.color = new Color(rarity_icon.color.r, rarity_icon.color.g, rarity_icon.color.b, opacity);
            if (attack_icon != null)
                attack_icon.color = new Color(attack_icon.color.r, attack_icon.color.g, attack_icon.color.b, opacity);
            if (hp_icon != null)
                hp_icon.color = new Color(hp_icon.color.r, hp_icon.color.g, hp_icon.color.b, opacity);
            if (cost_icon != null)
                cost_icon.color = new Color(cost_icon.color.r, cost_icon.color.g, cost_icon.color.b, opacity);
            if (attack != null)
                attack.color = new Color(attack.color.r, attack.color.g, attack.color.b, opacity);
            if (hp != null)
                hp.color = new Color(hp.color.r, hp.color.g, hp.color.b, opacity);
            if (cost != null)
                cost.color = new Color(cost.color.r, cost.color.g, cost.color.b, opacity);
            if (card_title != null)
                card_title.color = new Color(card_title.color.r, card_title.color.g, card_title.color.b, opacity);
            if (card_text != null)
                card_text.color = new Color(card_text.color.r, card_text.color.g, card_text.color.b, opacity);
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (onClick != null)
                    onClick.Invoke(this);
            }

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (onClickRight != null)
                    onClickRight.Invoke(this);
            }
        }

        public CardData GetCard()
        {
            return card;
        }

        public VariantData GetVariant()
        {
            return variant;
        }
    }
}
