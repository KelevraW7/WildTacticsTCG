using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace TcgEngine
{
    /// <summary>
    /// Contain UserData retrieved from the web api database
    /// </summary>


    [System.Serializable]
    public class UserData
    {
        public string id;
        public string username;

        public string email;
        public string avatar;
        public string cardback;
        public int permission_level = 1;
        public int validation_level = 1;

        public int coins;
        public int xp;
        public int elo;

        public int matches;
        public int victories;
        public int defeats;
        public int competitive_victories;
        public int competitive_defeats;
        //OptionalField: las partidas guardadas antes de existir estos campos siguen cargando
        [System.Runtime.Serialization.OptionalField] public int draws;
        [System.Runtime.Serialization.OptionalField] public int competitive_draws;
        [System.Runtime.Serialization.OptionalField] public string[] card_skins; //Skin puesta: "carta:indice"

        public UserCardData[] cards;
        public UserCardData[] packs;
        public UserDeckData[] decks;
        public string[] rewards;
        public string[] avatars;
        public string[] cardbacks;
        public string[] friends;

        public UserCardMasteryData[] card_masteries;

        public UserData()
        {
            cards = new UserCardData[0];
            packs = new UserCardData[0];
            decks = new UserDeckData[0];
            rewards = new string[0];
            avatars = new string[0];
            cardbacks = new string[0];
            friends = new string[0];
            card_masteries = new UserCardMasteryData[0];
            permission_level = 1;
            coins = 0;
            elo = 1000;
        }

        /// <summary>Nivel actual calculado iterativamente a partir del XP total.</summary>
        public int GetLevel()
        {
            ProgressionData pd = ProgressionData.Get();
            int level = 1;
            int cumulative = 0;
            while (cumulative + GetXpForLevel(pd, level) <= xp)
            {
                cumulative += GetXpForLevel(pd, level);
                level++;
                if (level > 9999) break;
            }
            return level;
        }

        /// <summary>XP acumulada al inicio del nivel actual.</summary>
        public int GetXpAtLevelStart()
        {
            ProgressionData pd = ProgressionData.Get();
            int level = GetLevel();
            int cumulative = 0;
            for (int i = 1; i < level; i++)
                cumulative += GetXpForLevel(pd, i);
            return cumulative;
        }

        /// <summary>XP necesaria para pasar del nivel actual al siguiente.</summary>
        public int GetXpNeededForNextLevel()
        {
            return GetXpForLevel(ProgressionData.Get(), GetLevel());
        }

        /// <summary>XP dentro del nivel actual.</summary>
        public int GetXpInCurrentLevel()
        {
            return xp - GetXpAtLevelStart();
        }

        /// <summary>Progreso dentro del nivel actual, de 0 a 1.</summary>
        public float GetXpProgress()
        {
            return Mathf.Clamp01(GetXpInCurrentLevel() / (float)GetXpNeededForNextLevel());
        }

        private static int GetXpForLevel(ProgressionData pd, int level)
        {
            if (pd != null) return pd.GetXpForLevel(level);
            // Fallback hardcoded si el asset no está cargado
            switch (level)
            {
                case 1: return 500;  case 2: return 1000; case 3: return 1500;
                case 4: return 2500; case 5: return 3500; case 6: return 5000;
                case 7: return 6500;
                default: return 6500 + (level - 7) * 2250;
            }
        }

        public string GetAvatar()
        {
            if (avatar != null)
                return avatar;
            return "";
        }

        public string GetCardback()
        {
            if (cardback != null)
                return cardback;
            return "";
        }

        public void SetDeck(UserDeckData deck)
        {
            for(int i=0; i<decks.Length; i++)
            {
                if (decks[i].tid == deck.tid)
                {
                    decks[i] = deck;
                    return;
                }
            }

            //Not found
            List<UserDeckData> ldecks = new List<UserDeckData>(decks);
            ldecks.Add(deck);
            this.decks = ldecks.ToArray();
        }

        public UserDeckData GetDeck(string tid)
        {
            foreach (UserDeckData deck in decks)
            {
                if (deck.tid == tid)
                    return deck;
            }
            return null;
        }

        public UserCardData GetCard(string tid, string variant)
        {
            foreach (UserCardData card in cards)
            {
                if (card.tid == tid && card.variant == variant)
                    return card;
            }
            return null;
        }

        public int GetCardQuantity(CardData card, VariantData variant)
        {
            return GetCardQuantity(card.id, variant.id, variant.is_default);
        }

        public int GetCardQuantity(string tid, string variant, bool default_variant = false)
        {
            if (cards == null)
                return 0;

            foreach (UserCardData card in cards)
            {
                if (card.tid == tid && card.variant == variant)
                    return card.quantity;
                if (card.tid == tid && card.variant == "" && default_variant)
                    return card.quantity;
            }
            return 0;
        }

        public UserCardData GetPack(string tid)
        {
            foreach (UserCardData pack in packs)
            {
                if (pack.tid == tid)
                    return pack;
            }
            return null;
        }

        public int GetPackQuantity(string tid)
        {
            if (packs == null)
                return 0;

            foreach (UserCardData pack in packs)
            {
                if (pack.tid == tid)
                    return pack.quantity;
            }
            return 0;
        }

        public int CountUniqueCards()
        {
            if (cards == null)
                return 0;

            HashSet<string> unique_cards = new HashSet<string>();
            foreach (UserCardData card in cards)
            {
                if (!unique_cards.Contains(card.tid))
                    unique_cards.Add(card.tid);
            }
            return unique_cards.Count;
        }

        public int CountCardType(VariantData variant)
        {
            int value = 0;
            foreach (UserCardData card in cards)
            {
                if (card.variant == variant.id)
                    value += 1;
            }
            return value;
        }

        public bool HasDeckCards(UserDeckData deck)
        {
            foreach (UserCardData card in deck.cards)
            {
                bool default_variant = true; //Count "" variant as valid for compatibilty with older vers
                if (GetCardQuantity(card.tid, card.variant, default_variant) < card.quantity)
                    return false;
            }

            return true;
        }

        public bool IsDeckValid(UserDeckData deck)
        {
            if (Authenticator.Get().IsApi())
                return HasDeckCards(deck) && deck.IsValid();
            return deck.IsValid();
        }

        public void AddDeck(UserDeckData deck)
        {
            List<UserDeckData> udecks = new List<UserDeckData>(decks);
            udecks.Add(deck);
            decks = udecks.ToArray();

            foreach (UserCardData card in deck.cards)
            {
                AddCard(card.tid, card.variant, 1);
            }
        }
    
        public void AddPack(string tid, int quantity)
        {
            bool found = false;
            foreach (UserCardData pack in packs)
            {
                if (pack.tid == tid)
                {
                    found = true;
                    pack.quantity += quantity;
                }
            }
            if (!found)
            {
                UserCardData npack = new UserCardData();
                npack.tid = tid;
                npack.quantity = quantity;
                List<UserCardData> apacks = new List<UserCardData>(packs);
                apacks.Add(npack);
                packs = apacks.ToArray();
            }
        }

        public void AddCard(string tid, string variant, int quantity)
        {
            bool found = false;
            foreach (UserCardData card in cards)
            {
                if (card.tid == tid && card.variant == variant)
                {
                    found = true;
                    card.quantity += quantity;
                }
            }
            if (!found)
            {
                UserCardData ncard = new UserCardData();
                ncard.tid = tid;
                ncard.variant = variant;
                ncard.quantity = quantity;
                List<UserCardData> acards = new List<UserCardData>(cards);
                acards.Add(ncard);
                cards = acards.ToArray();
            }
        }

        /// <summary>
        /// Resta <paramref name="quantity"/> copias de una carta (mínimo 0).
        /// Busca primero por tid+variant exacto; como fallback busca variant vacío
        /// (compatibilidad con datos guardados en versiones antiguas).
        /// </summary>
        public void RemoveCard(string tid, string variant, int quantity)
        {
            UserCardData found = null;
            foreach (UserCardData card in cards)
            {
                if (card.tid == tid && card.variant == variant)
                { found = card; break; }
                if (card.tid == tid && card.variant == "" && found == null)
                    found = card; // fallback variant vacío
            }
            if (found != null)
                found.quantity = Mathf.Max(0, found.quantity - quantity);
        }

        public void AddReward(string tid)
        {
            if (!HasReward(tid))
            {
                List<string> arewards = new List<string>(rewards);
                arewards.Add(tid);
                rewards = arewards.ToArray();
            }
        }

        public bool HasCard(string card_tid, string variant, int quantity = 1)
        {
            foreach (UserCardData card in cards)
            {
                if (card.tid == card_tid && card.variant == variant && card.quantity >= quantity)
                    return true;
            }
            return false;
        }

        public bool HasPack(string pack_tid, int quantity=1)
        {
            foreach (UserCardData pack in packs)
            {
                if (pack.tid == pack_tid && pack.quantity >= quantity)
                    return true;
            }
            return false;
        }
		
		public bool HasAvatar(string avatar_tid)
		{
			return avatars.Contains(avatar_tid);
		}

		public void AddAvatar(string avatar_tid)
        {
            if (!HasAvatar(avatar_tid))
            {
                List<string> list = new List<string>(avatars);
                list.Add(avatar_tid);
                avatars = list.ToArray();
            }
        }

		public bool HasCardback(string cardback_tid)
		{
			return cardbacks.Contains(cardback_tid);
		}

        public int GetSkinIndex(string card_id)
        {
            foreach (string entry in card_skins ?? new string[0])
            {
                if (entry.StartsWith(card_id + ":") && int.TryParse(entry.Substring(card_id.Length + 1), out int index))
                    return index;
            }
            return 0;
        }

        public void SetSkinIndex(string card_id, int index)
        {
            List<string> list = new List<string>(card_skins ?? new string[0]);
            list.RemoveAll(entry => entry.StartsWith(card_id + ":"));
            if (index > 0)
                list.Add(card_id + ":" + index);
            card_skins = list.ToArray();
        }

        public bool HasReward(string reward_id)
        {
            foreach (string reward in rewards)
            {
                if (reward == reward_id)
                    return true;
            }
            return false;
        }

        public string GetCoinsString()
        {
            return coins.ToString();
        }

        public bool HasFriend(string username)
        {
            List<string> flist = new List<string>(friends);
            return flist.Contains(username);
        }

        public void AddFriend(string username)
        {
            List<string> flist = new List<string>(friends);
            if (!flist.Contains(username))
                flist.Add(username);
            friends = flist.ToArray();
        }

        public void RemoveFriend(string username)
        {
            List<string> flist = new List<string>(friends);
            if (flist.Contains(username))
                flist.Remove(username);
            friends = flist.ToArray();
        }

        // ── Maestrías ─────────────────────────────────────────────────────

        public float GetMasteryXp(string card_id)
        {
            if (card_masteries == null) return 0f;
            foreach (UserCardMasteryData m in card_masteries)
                if (m.card_id == card_id) return m.total_xp;
            return 0f;
        }

        public void AddMasteryXp(string card_id, float xp)
        {
            if (card_masteries != null)
            {
                foreach (UserCardMasteryData m in card_masteries)
                {
                    if (m.card_id == card_id) { m.total_xp += xp; return; }
                }
            }
            var list = new List<UserCardMasteryData>(card_masteries ?? new UserCardMasteryData[0]);
            list.Add(new UserCardMasteryData { card_id = card_id, total_xp = xp });
            card_masteries = list.ToArray();
        }

        /// <summary>
        /// Nivel de maestría de una carta (0 = sin maestría, 1-24 = Tiers I-IV, 25-29 = Master).
        /// Cada 100 XP = 1 nivel.
        /// </summary>
        public int GetMasteryLevel(string card_id)
        {
            float xp = GetMasteryXp(card_id);
            if (xp <= 0f) return 0;
            return Mathf.Clamp(Mathf.FloorToInt(xp / 100f) + 1, 1, MasterySystem.LAST_LEVEL);
        }

        /// <summary>Progreso dentro del nivel actual, de 0 a 1.</summary>
        public float GetMasteryProgress(string card_id)
        {
            int level = GetMasteryLevel(card_id);
            if (level <= 0) return 0f;
            if (level >= MasterySystem.LAST_LEVEL) return 1f;
            float xp_in_level = GetMasteryXp(card_id) - (level - 1) * 100f;
            return Mathf.Clamp01(xp_in_level / 100f);
        }
    }

    [System.Serializable]
    public class UserDeckData : INetworkSerializable
    {
        public string tid;
        public string title;
        public UserCardData hero;
        public UserCardData[] cards;

        public UserDeckData() {}

        public UserDeckData(string tid, string title)
        {
            this.tid = tid;
            this.title = title;
            hero = new UserCardData();
            cards = new UserCardData[0];
        }

        public UserDeckData(DeckData deck)
        {
            tid = deck.id;
            title = deck.title;
            hero = new UserCardData(deck.hero, VariantData.GetDefault());
            cards = new UserCardData[deck.cards.Length];
            for (int i = 0; i < deck.cards.Length; i++)
            {
                cards[i] = new UserCardData(deck.cards[i], VariantData.GetDefault());
            }
        }

        public int GetQuantity()
        {
            int count = 0;
            foreach (UserCardData card in cards)
                count += card.quantity;
            return count;
        }

        public bool IsValid()
        {
            return !string.IsNullOrEmpty(tid) && !string.IsNullOrWhiteSpace(title) && GetQuantity() >= GameplayData.Get().deck_size;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref tid);
            serializer.SerializeValue(ref title);
            serializer.SerializeValue(ref hero);
            NetworkTool.NetSerializeArray(serializer, ref cards);
        }

        public static UserDeckData Default
        {
            get
            {
                UserDeckData deck = new UserDeckData();
                deck.tid = "";
                deck.title = "";
                deck.hero = new UserCardData();
                deck.cards = new UserCardData[0];
                return deck;
            }
        }
    }

    [System.Serializable]
    public class UserCardMasteryData
    {
        public string card_id;
        public float  total_xp; // acumulativo; cada 100 XP = 1 nivel de maestría (max útil: 2800)
    }

    [System.Serializable]
    public class UserCardData : INetworkSerializable
    {
        public string tid;
        public string variant;
        public int quantity;

        public UserCardData() { tid = ""; variant = ""; quantity = 1; }
        public UserCardData(string id, string v) { tid = id; variant = v; quantity = 1; }
        public UserCardData(CardData card, VariantData variant) 
        {
            this.tid = card != null ? card.id : "";
            this.variant = variant != null ? variant.id : "";
            this.quantity = 1;
        }


        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref tid);
            serializer.SerializeValue(ref variant);
            serializer.SerializeValue(ref quantity);
        }
    }

}

