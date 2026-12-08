using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TcgEngine
{
    /// <summary>
    /// Traduce en pantalla todos los textos (Text y TextMeshPro) justo antes de dibujarse.
    /// Se crea solo al arrancar, no hay que ponerlo en ninguna escena. Lo que el jugador
    /// escribe en un campo de texto no se toca.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class GameLanguageApplier : MonoBehaviour
    {
        private class Entry
        {
            public string source;
            public string shown;
            public bool typed;              //Es lo que escribe el jugador
            public RectTransform gap_icon;  //Icono colocado sobre un hueco del texto
            public Vector2 gap_icon_pos;
        }

        private static readonly Regex Gap = new Regex(@" {4,}");
        private const float CLEANUP_DELAY = 5f;

        private readonly Dictionary<Component, Entry> entries = new Dictionary<Component, Entry>();
        private readonly List<Component> dead = new List<Component>();
        private float cleanup_timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            GameObject obj = new GameObject("GameLanguage");
            DontDestroyOnLoad(obj);
            obj.AddComponent<GameLanguageApplier>();
        }

        private void LateUpdate()
        {
            if (!GameLanguage.IsEnglish)
            {
                if (entries.Count > 0)
                    Restore();
                return;
            }

            foreach (Text text in FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                Entry entry = GetEntry(text);
                if (entry.typed || text.text == entry.shown)
                    continue;

                entry.source = text.text;
                entry.shown = GameLanguage.Translate(entry.source);
                if (entry.shown != entry.source)
                    text.text = entry.shown;
            }

            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                Entry entry = GetEntry(text);
                if (entry.typed || text.text == entry.shown)
                    continue;

                entry.source = text.text;
                entry.shown = GameLanguage.Translate(entry.source);
                if (entry.shown != entry.source)
                {
                    text.text = entry.shown;
                    MoveGapIcon(text, entry);
                }
            }

            cleanup_timer += Time.unscaledDeltaTime;
            if (cleanup_timer > CLEANUP_DELAY)
                Cleanup();
        }

        private Entry GetEntry(Component text)
        {
            if (!entries.TryGetValue(text, out Entry entry))
            {
                entry = new Entry { typed = IsTypedText(text) };
                entries[text] = entry;
            }
            return entry;
        }

        private static bool IsTypedText(Component text)
        {
            if (text is Text legacy)
            {
                InputField field = legacy.GetComponentInParent<InputField>(true);
                return field != null && field.textComponent == legacy;
            }

            TMP_InputField input = text.GetComponentInParent<TMP_InputField>(true);
            return input != null && input.textComponent == (TMP_Text)text;
        }

        //"PLANTA vence a      AGUA": el segundo icono va sobre el hueco, que se mueve al traducir
        private static void MoveGapIcon(TMP_Text text, Entry entry)
        {
            Match before = Gap.Match(entry.source);
            Match after = Gap.Match(entry.shown);
            if (!before.Success || !after.Success)
                return;

            if (entry.gap_icon == null)
            {
                Transform icon = text.transform.parent != null ? text.transform.parent.Find("Icon2") : null;
                if (icon == null)
                    return;
                entry.gap_icon = (RectTransform)icon;
                entry.gap_icon_pos = entry.gap_icon.anchoredPosition;
            }

            float old_width = text.GetPreferredValues(entry.source.Substring(0, before.Index)).x;
            float new_width = text.GetPreferredValues(entry.shown.Substring(0, after.Index)).x;
            entry.gap_icon.anchoredPosition = entry.gap_icon_pos + new Vector2(new_width - old_width, 0f);
        }

        private void Restore()
        {
            foreach (KeyValuePair<Component, Entry> pair in entries)
            {
                Entry entry = pair.Value;
                if (pair.Key == null)
                    continue;

                if (pair.Key is Text legacy && legacy.text == entry.shown)
                    legacy.text = entry.source;
                else if (pair.Key is TMP_Text tmp && tmp.text == entry.shown)
                    tmp.text = entry.source;

                if (entry.gap_icon != null)
                    entry.gap_icon.anchoredPosition = entry.gap_icon_pos;
            }
            entries.Clear();
        }

        //Olvida los textos ya destruidos
        private void Cleanup()
        {
            cleanup_timer = 0f;
            foreach (Component key in entries.Keys)
            {
                if (key == null)
                    dead.Add(key);
            }
            foreach (Component key in dead)
                entries.Remove(key);
            dead.Clear();
        }
    }
}
