using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TcgEngine.Client;

namespace TcgEngine.UI
{
    /// <summary>
    /// The choice selector is a box that appears when using an ability with ChoiceSelector as target
    /// it let you choose between different abilities
    /// </summary>

    public class ChoiceSelector : SelectorPanel
    {
        public ChoiceSelectorChoice[] choices;

        private Card caster;
        private AbilityData ability;
        private ElementChoicePanel element_panel;

        private static ChoiceSelector instance;

        protected override void Awake()
        {
            base.Awake();
            instance = this;
        }

        protected override void Start()
        {
            base.Start();

            foreach (ChoiceSelectorChoice choice in choices)
                choice.onClick += OnClickChoice;
        }

        protected override void Update()
        {
            base.Update();

            Game game = GameClient.Get().GetGameData();
            if (game != null && game.selector == SelectorType.None)
                Hide();
        }

        //Si todas las opciones son EffectChangeTeam (Trasmutacion elemental) se muestra el modal visual de elementos
        private static TeamData GetOptionTeam(AbilityData choice)
        {
            if (choice == null)
                return null;
            foreach (EffectData effect in choice.effects)
            {
                EffectChangeTeam change = effect as EffectChangeTeam;
                if (change != null)
                    return change.new_team;
            }
            return null;
        }

        private bool IsElementChoice()
        {
            if (ability == null || ability.chain_abilities == null || ability.chain_abilities.Length == 0)
                return false;
            foreach (AbilityData choice in ability.chain_abilities)
            {
                if (choice != null && GetOptionTeam(choice) == null)
                    return false;
            }
            return true;
        }

        private void SetDefaultVisualsActive(bool active)
        {
            foreach (Transform child in transform)
            {
                if (element_panel != null && child == element_panel.transform)
                    continue;
                child.gameObject.SetActive(active);
            }
        }

        //Modal de elementos: solo las opciones distintas al elemento actual de la criatura objetivo
        private bool RefreshElementPanel(Game gdata)
        {
            if (element_panel == null)
                element_panel = ElementChoicePanel.Create(transform);
            if (element_panel == null)
                return false; //No se encontro el panel TIPOS: usamos el modal normal

            element_panel.onChoose = OnClickChoice;
            element_panel.onCancel = OnClickCancel;

            Card target = gdata.GetCard(gdata.last_target);
            string current = target != null ? target.GetTeamId() : null;

            List<KeyValuePair<int, TeamData>> options = new List<KeyValuePair<int, TeamData>>();
            List<string> descs = new List<string>();
            for (int i = 0; i < ability.chain_abilities.Length; i++)
            {
                AbilityData choice = ability.chain_abilities[i];
                TeamData team = GetOptionTeam(choice);
                if (choice == null || team == null)
                    continue;
                if (current != null && team.id != null && team.id.ToLower() == current)
                    continue;
                if (!gdata.CanSelectAbility(caster, choice))
                    continue;
                options.Add(new KeyValuePair<int, TeamData>(i, team)); //Indice original de chain_abilities
                descs.Add(choice.desc);
            }

            string card_title = caster != null && caster.CardData != null ? caster.CardData.GetTitle() : ability.title;
            string target_name = target != null && target.CardData != null ? target.CardData.GetTitle() : null;
            element_panel.Setup(card_title, target_name, options, descs);

            SetDefaultVisualsActive(false);
            element_panel.gameObject.SetActive(true);
            return true;
        }

        public void RefreshPanel()
        {
            if (ability == null)
                return;

            Game gdata = GameClient.Get().GetGameData();

            if (element_panel != null)
                element_panel.gameObject.SetActive(false);

            if (IsElementChoice() && RefreshElementPanel(gdata))
                return;

            SetDefaultVisualsActive(true);

            foreach (ChoiceSelectorChoice choice in choices)
                choice.Hide();

            Player player = GameClient.Get().GetPlayer();

            int index = 0;
            foreach (AbilityData choice in ability.chain_abilities)
            {
                if (choice != null && index < choices.Length)
                {
                    ChoiceSelectorChoice achoice = choices[index];
                    achoice.SetChoice(index, choice);
                    achoice.SetInteractable(gdata.CanSelectAbility(caster, choice));
                    index++;
                }
            }
        }

        public void OnClickChoice(int index)
        {
            Game data = GameClient.Get().GetGameData();
            if (data.selector == SelectorType.SelectorChoice)
            {
                GameClient.Get().SelectChoice(index);
                Hide();
            }
            else
            {
                Hide();
            }
        }

        public void OnClickCancel()
        {
            GameClient.Get().CancelSelection();
            Hide();
        }

        public override void Show(AbilityData iability, Card caster)
        {
            this.caster = caster;
            this.ability = iability;
            Show();
        }

        public override void Show(bool instant = false)
        {
            base.Show(instant);
            RefreshPanel();
        }

        public override bool ShouldShow()
        {
            Game data = GameClient.Get().GetGameData();
            int player_id = GameClient.Get().GetPlayerID();
            return data.selector == SelectorType.SelectorChoice && data.selector_player_id == player_id;
        }

        public static ChoiceSelector Get()
        {
            return instance;
        }
    }
}
