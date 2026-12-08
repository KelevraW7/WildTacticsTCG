using System.Collections.Generic;
using UnityEngine;

namespace TcgEngine
{
    public enum CardType
    {
        None = 0,
        Hero = 5,
        Character = 10,
        Spell = 20,
        Artifact = 30,
        Secret = 40,
        Equipment = 50,
        Event = 60,         // Carta de evento: se juega desde la mano de eventos antes de atacar
        Scenario = 70,      // Carta de escenario: activa en el slot izquierdo, afecta a ambos jugadores
    }

    /// <summary>
    /// Defines all card data
    /// </summary>

    [CreateAssetMenu(fileName = "card", menuName = "TcgEngine/CardData", order = 5)]
    public class CardData : ScriptableObject
    {
        public string id;

        [Header("Display")]
        public string title;
        public Sprite art_full;
        public Sprite art_board;

        [Header("Skins (Maestrías)")]
        [Tooltip("Lista de skins de la carta. [0] = skin Base. Las siguientes se desbloquean por maestría.")]
        public CardSkinData[] skins;

        [Header("Marcos (Maestrías)")]
        [Tooltip("Marco por defecto de la carta.")]
        public CardFrameData default_frame;
        [Tooltip("Marcos adicionales desbloqueables por maestría.")]
        public CardFrameData[] unlockable_frames;

        [Header("Stats")]
        public CardType type;
        public TeamData team;
        public RarityData rarity;
        public int attack;
        public int hp;

        [Header("Traits")]
        public TraitData[] traits;
        public TraitStat[] stats;

        [Header("Abilities")]
        public AbilityData[] abilities;

        [Header("Card Text")]
        [TextArea(3, 5)]
        public string text;

        [Header("Description")]
        [TextArea(5, 10)]
        public string desc;

        [Header("FX")]
        public GameObject spawn_fx;
        public GameObject death_fx;
        public GameObject attack_fx;
        public GameObject damage_fx;
        public GameObject idle_fx;
        public AudioClip spawn_audio;
        public AudioClip death_audio;
        public AudioClip attack_audio;
        public AudioClip damage_audio;

        [Header("Scenario Visual")]
        [Tooltip("Color del overlay semitransparente que tiñe el tablero (solo para CardType.Scenario).")]
        public Color scenario_color = Color.white;
        [Tooltip("Arte de fondo completo opcional (1920x1080 recomendado). Si está vacío se usa solo el tinte de color.")]
        public Sprite scenario_background;

        [Header("Availability")]
        public bool deckbuilding = false;
        public int cost = 100;
        public PackData[] packs;

        public static List<CardData> card_list = new List<CardData>();                              //Faster access in loops
        public static Dictionary<string, CardData> card_dict = new Dictionary<string, CardData>();    //Faster access in Get(id)

        public static void Load(string folder = "")
        {
            Load(new string[] { folder });
        }

        public static void Load(string[] folders)
        {
            if (card_list.Count == 0)
            {
                foreach (string folder in folders)
                {
                    foreach (CardData card in Resources.LoadAll<CardData>(folder))
                    {
                        if (!card_dict.ContainsKey(card.id))
                        {
                            card_list.Add(card);
                            card_dict.Add(card.id, card);
                        }
                    }
                }
            }
        }

        //skins[0] es la base y skins[1..4] los premios de los tiers I-IV
        public CardSkinData GetMasterySkin(int level)
        {
            int index = level / MasterySystem.LEVELS_PER_TIER;
            return skins != null && index > 0 && index < skins.Length ? skins[index] : null;
        }

        //Skin puesta por el jugador: 0 = base. Solo vale si existe el arte y se ha reclamado
        public int GetEquippedSkinIndex(UserData udata)
        {
            if (udata == null)
                return 0;

            int index = udata.GetSkinIndex(id);
            int level = index * MasterySystem.LEVELS_PER_TIER;
            CardSkinData skin = GetMasterySkin(level);
            bool valid = skin != null && skin.illustration != null && udata.HasReward(MasterySystem.GetClaimKey(id, level));
            return valid ? index : 0;
        }

        public Sprite GetBoardArt(VariantData variant)
        {
            if (skins != null && skins.Length > 0 && skins[0] != null && skins[0].illustration != null)
                return skins[0].illustration;
            return art_board;
        }

        public Sprite GetFullArt(VariantData variant)
        {
            if (skins != null && skins.Length > 0 && skins[0] != null && skins[0].illustration != null)
                return skins[0].illustration;
            return art_full;
        }

        //Marco de un elemento: el default_frame de las criaturas de ese team (se calcula una vez)
        private static Dictionary<string, CardFrameData> team_frames = null;

        public static CardFrameData GetTeamFrame(TeamData team)
        {
            if (team == null)
                return null;

            if (team_frames == null)
            {
                team_frames = new Dictionary<string, CardFrameData>();
                foreach (CardData c in card_list)
                {
                    if (c.type == CardType.Character && c.team != null && c.default_frame != null && !team_frames.ContainsKey(c.team.id))
                        team_frames[c.team.id] = c.default_frame;
                }
            }

            team_frames.TryGetValue(team.id, out CardFrameData frame);
            return frame;
        }

        public Sprite GetFramePreview()
        {
            if (default_frame != null && default_frame.frame_preview != null)
                return default_frame.frame_preview;
            return null;
        }

        public Sprite GetFrameBoard()
        {
            if (default_frame != null && default_frame.frame_board != null)
                return default_frame.frame_board;
            return null;
        }

        public string GetTitle()
        {
            return title;
        }

        public string GetText()
        {
            return text;
        }

        public string GetDesc()
        {
            return desc;
        }

        public string GetTypeId()
        {
            if (type == CardType.Hero)
                return "hero";
            if (type == CardType.Character)
                return "character";
            if (type == CardType.Artifact)
                return "artifact";
            if (type == CardType.Spell)
                return "spell";
            if (type == CardType.Secret)
                return "secret";
            if (type == CardType.Equipment)
                return "equipment";
            if (type == CardType.Event)
                return "event";
            if (type == CardType.Scenario)
                return "scenario";
            return "";
        }

        public string GetAbilitiesDesc()
        {
            string txt = "";
            foreach (AbilityData ability in abilities)
            {
                if (!string.IsNullOrWhiteSpace(ability.desc))
                    txt += "<b>" + ability.GetTitle() + ":</b> " + ability.GetDesc(this) + "\n";
            }
            return txt;
        }

        // Returns only ability names (one per line, uppercased) for compact card display
        public string GetAbilitiesNames()
        {
            string txt = "";
            foreach (AbilityData ability in abilities)
            {
                if (!string.IsNullOrWhiteSpace(ability.title))
                {
                    if (txt.Length > 0) txt += "\n";
                    txt += ability.GetTitle().ToUpper();
                }
            }
            return txt;
        }

        public bool IsCharacter()
        {
            return type == CardType.Character;
        }

        public bool IsSecret()
        {
            return type == CardType.Secret;
        }

        public bool IsBoardCard()
        {
            return type == CardType.Character || type == CardType.Artifact;
        }

        public bool IsRequireTarget()
        {
            return type == CardType.Equipment || IsRequireTargetSpell();
        }

        public bool IsRequireTargetSpell()
        {
            return type == CardType.Spell && HasAbility(AbilityTrigger.OnPlay, AbilityTarget.PlayTarget);
        }

        public bool IsEquipment()
        {
            return type == CardType.Equipment;
        }

        public bool IsEvent()
        {
            return type == CardType.Event;
        }

        public bool IsScenario()
        {
            return type == CardType.Scenario;
        }


        public bool HasTrait(string trait)
        {
            foreach (TraitData t in traits)
            {
                if (t.id == trait)
                    return true;
            }
            return false;
        }

        public bool HasTrait(TraitData trait)
        {
            if(trait != null)
                return HasTrait(trait.id);
            return false;
        }

        public bool HasStat(string trait)
        {
            if (stats == null)
                return false;

            foreach (TraitStat stat in stats)
            {
                if (stat.trait.id == trait)
                    return true;
            }
            return false;
        }

        public bool HasStat(TraitData trait)
        {
            if(trait != null)
                return HasStat(trait.id);
            return false;
        }

        public int GetStat(string trait_id)
        {
            if (stats == null)
                return 0;

            foreach (TraitStat stat in stats)
            {
                if (stat.trait.id == trait_id)
                    return stat.value;
            }
            return 0;
        }

        public int GetStat(TraitData trait)
        {
            if(trait != null)
                return GetStat(trait.id);
            return 0;
        }

        public bool HasAbility(AbilityData tability)
        {
            foreach (AbilityData ability in abilities)
            {
                if (ability && ability.id == tability.id)
                    return true;
            }
            return false;
        }

        public bool HasAbility(AbilityTrigger trigger)
        {
            foreach (AbilityData ability in abilities)
            {
                if (ability && ability.trigger == trigger)
                    return true;
            }
            return false;
        }

        public bool HasAbility(AbilityTrigger trigger, AbilityTarget target)
        {
            foreach (AbilityData ability in abilities)
            {
                if (ability && ability.trigger == trigger && ability.target == target)
                    return true;
            }
            return false;
        }

        public AbilityData GetAbility(AbilityTrigger trigger)
        {
            foreach (AbilityData ability in abilities)
            {
                if (ability && ability.trigger == trigger)
                    return ability;
            }
            return null;
        }

        public bool HasPack(PackData pack)
        {
            foreach (PackData apack in packs)
            {
                if (apack == pack)
                    return true;
            }
            return false;
        }

        public static CardData Get(string id)
        {
            if (id == null)
                return null;
            bool success = card_dict.TryGetValue(id, out CardData card);
            if (success)
                return card;
            return null;
        }

        public static List<CardData> GetAllDeckbuilding()
        {
            List<CardData> multi_list = new List<CardData>();
            foreach (CardData acard in GetAll())
            {
                if (acard.deckbuilding)
                    multi_list.Add(acard);
            }
            return multi_list;
        }

        public static List<CardData> GetAll(PackData pack)
        {
            List<CardData> multi_list = new List<CardData>();
            foreach (CardData acard in GetAll())
            {
                if (acard.HasPack(pack))
                    multi_list.Add(acard);
            }
            return multi_list;
        }

        public static List<CardData> GetAll()
        {
            return card_list;
        }
    }
}