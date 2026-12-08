using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace TcgEngine
{
    /// <summary>
    /// Tabla de traducción desde el español (sin dependencias de Unity).
    /// Formato de cada línea: "texto en español => translation". Las líneas con # son comentarios,
    /// "\n" es un salto de línea y {0}, {1}... marcan partes variables.
    /// Lo que no está en la tabla se queda tal cual.
    /// </summary>
    public class TranslationTable
    {
        private const string SEPARATOR = " => ";
        private const int CACHE_LIMIT = 4000;

        private class Pattern
        {
            public Regex regex;
            public List<string> slots = new List<string>(); //Numero de cada {n}, en orden de aparicion
            public string value;
            public int weight; //Letras fijas: los patrones mas concretos se prueban antes
        }

        private static readonly Regex Placeholder = new Regex(@"\{(\d)\}");
        private static readonly Regex Tag = new Regex(@"<[^<>]*>");
        private static readonly Regex Wrapped = new Regex(@"^((?:<[^/<>][^<>]*>)+)(.*?)((?:</[^<>]+>)+)\z", RegexOptions.Singleline);
        private static readonly Regex SpaceBeforeBreak = new Regex(@"[ \t]+\n");

        private readonly Dictionary<string, string> exact = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<Pattern> patterns = new List<Pattern>();
        private readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        public TranslationTable(string content)
        {
            foreach (string raw in content.Split('\n'))
            {
                string line = raw.Trim('\r', ' ', '\t', '﻿');
                int split = line.IndexOf(SEPARATOR, StringComparison.Ordinal);
                if (line.StartsWith("#") || split <= 0)
                    continue;

                string key = Normalize(line.Substring(0, split).Trim().Replace("\\n", "\n"));
                string value = line.Substring(split + SEPARATOR.Length).Trim().Replace("\\n", "\n");

                if (Placeholder.IsMatch(key))
                    AddPattern(key, value);
                else
                    exact[key] = value;
            }

            patterns.Sort((a, b) => b.weight.CompareTo(a.weight));
        }

        public string Translate(string source)
        {
            if (string.IsNullOrEmpty(source))
                return source;
            if (cache.TryGetValue(source, out string result))
                return result;

            result = source;
            string core = source.Trim();
            if (core.Length > 0 && TryTranslate(Normalize(core), out string translated))
            {
                int start = source.Length - source.TrimStart().Length;
                int end = source.TrimEnd().Length;
                result = source.Substring(0, start) + translated + source.Substring(end);
            }

            if (cache.Count > CACHE_LIMIT)
                cache.Clear();
            cache[source] = result;
            return result;
        }

        private void AddPattern(string key, string value)
        {
            Pattern pattern = new Pattern { value = value };
            StringBuilder regex = new StringBuilder("^");
            int last = 0;

            foreach (Match slot in Placeholder.Matches(key))
            {
                string literal = key.Substring(last, slot.Index - last);
                regex.Append(Regex.Escape(literal)).Append("(.+?)");
                pattern.weight += literal.Length;
                pattern.slots.Add(slot.Groups[1].Value);
                last = slot.Index + slot.Length;
            }

            string tail = key.Substring(last);
            regex.Append(Regex.Escape(tail)).Append(@"\z");
            pattern.weight += tail.Length;
            pattern.regex = new Regex(regex.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            patterns.Add(pattern);
        }

        private bool TryTranslate(string text, out string result)
        {
            if (exact.TryGetValue(text, out string value))
            {
                result = MatchCase(text, value);
                return true;
            }

            foreach (Pattern pattern in patterns)
            {
                Match match = pattern.regex.Match(text);
                if (!match.Success)
                    continue;

                string filled = Placeholder.Replace(pattern.value, slot =>
                {
                    int index = pattern.slots.IndexOf(slot.Groups[1].Value);
                    if (index < 0)
                        return slot.Value;
                    string part = match.Groups[index + 1].Value;
                    return TryTranslate(part, out string translated) ? translated : part;
                });
                result = MatchCase(text, filled);
                return true;
            }

            //Texto envuelto en etiquetas: <b>...</b>
            Match wrapped = Wrapped.Match(text);
            if (wrapped.Success && TryTranslate(wrapped.Groups[2].Value, out string inner))
            {
                result = wrapped.Groups[1].Value + inner + wrapped.Groups[3].Value;
                return true;
            }

            //Varias lineas: cada una por separado
            if (text.IndexOf('\n') >= 0)
            {
                string[] lines = text.Split('\n');
                bool any = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length > 0 && TryTranslate(line, out string translated))
                    {
                        lines[i] = translated;
                        any = true;
                    }
                }
                result = string.Join("\n", lines);
                return any;
            }

            //"Nombre: descripcion"
            int colon = text.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 0)
            {
                string left = text.Substring(0, colon);
                string right = text.Substring(colon + 2);
                bool has_left = TryTranslate(left, out string new_left);
                bool has_right = TryTranslate(right, out string new_right);
                result = (has_left ? new_left : left) + ": " + (has_right ? new_right : right);
                return has_left || has_right;
            }

            result = text;
            return false;
        }

        private static string Normalize(string text)
        {
            return SpaceBeforeBreak.Replace(text.Replace("\r", ""), "\n");
        }

        //TODO EN MAYUSCULAS se mantiene en mayusculas, y lo que empieza en minuscula tambien
        private static string MatchCase(string source, string value)
        {
            string plain = Tag.Replace(source, "");
            int upper = 0;
            int lower = 0;
            bool starts_lower = false;

            foreach (char c in plain)
            {
                if (!char.IsLetter(c))
                    continue;
                if (upper + lower == 0)
                    starts_lower = char.IsLower(c);
                if (char.IsLower(c))
                    lower++;
                else
                    upper++;
            }

            if (upper > 1 && lower == 0)
                return UpperOutsideTags(value);
            if (starts_lower && value.Length > 0)
                return char.ToLowerInvariant(value[0]) + value.Substring(1);
            return value;
        }

        private static string UpperOutsideTags(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length);
            bool in_tag = false;
            foreach (char c in value)
            {
                if (c == '<')
                    in_tag = true;
                builder.Append(in_tag ? c : char.ToUpperInvariant(c));
                if (c == '>')
                    in_tag = false;
            }
            return builder.ToString();
        }
    }
}
