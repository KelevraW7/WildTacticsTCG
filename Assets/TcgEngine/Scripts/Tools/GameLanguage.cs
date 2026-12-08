using UnityEngine;

namespace TcgEngine
{
    /// <summary>
    /// Idioma elegido en Ajustes. El juego está escrito en español; en inglés los textos se
    /// traducen al mostrarse (ver GameLanguageApplier) con la tabla Resources/Localization/en.txt.
    /// </summary>
    public static class GameLanguage
    {
        public const string SPANISH = "es";
        public const string ENGLISH = "en";

        private const string PREF_KEY = "language";
        private const string TABLE_PATH = "Localization/en";

        private static string current;
        private static TranslationTable english;

        public static string Current
        {
            get
            {
                if (current == null)
                {
                    //La primera vez, segun el idioma de Windows
                    string system = Application.systemLanguage == SystemLanguage.Spanish ? SPANISH : ENGLISH;
                    current = PlayerPrefs.GetString(PREF_KEY, system);
                }
                return current;
            }
        }

        public static bool IsEnglish { get { return Current == ENGLISH; } }

        public static void Set(string language)
        {
            current = language;
            PlayerPrefs.SetString(PREF_KEY, language);
            PlayerPrefs.Save();
        }

        public static string Translate(string source)
        {
            if (!IsEnglish)
                return source;

            if (english == null)
            {
                TextAsset file = Resources.Load<TextAsset>(TABLE_PATH);
                if (file == null)
                    Debug.LogWarning("[GameLanguage] No se encuentra Resources/" + TABLE_PATH);
                english = new TranslationTable(file != null ? file.text : "");
            }
            return english.Translate(source);
        }
    }
}
