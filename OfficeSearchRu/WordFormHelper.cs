using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace OfficeSearchRu
{
    internal static class WordFormHelper
    {
        private static readonly string[] RussianEndings =
        {
            "иями", "ями", "ами", "ого", "его", "ому", "ему", "ыми", "ими",
            "иях", "ях", "ах", "ов", "ев", "ей", "ий", "ый", "ая", "яя", "ое", "ее",
            "ую", "юю", "ом", "ем", "ам", "ям", "ах", "ях", "ию", "ью", "ия", "ья",
            "а", "я", "о", "е", "ы", "и", "у", "ю", "ь"
        };

        private static readonly string[] EnglishEndings =
        {
            "ies", "ing", "ed", "es", "s"
        };

        public static IEnumerable<string> GetForms(string word)
        {
            var forms = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { word };

            var stem = GetStem(word);
            if (!string.IsNullOrEmpty(stem) && stem.Length >= 3)
                forms.Add(stem);

            return forms;
        }

        public static bool ContainsAnyForm(string text, string word, bool matchCase, bool useWordForms)
        {
            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(text))
                return false;

            text = NormalizeYo(text);
            word = NormalizeYo(word);

            var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            var forms = useWordForms ? GetForms(word).ToList() : new List<string> { word };

            foreach (var form in forms)
            {
                if (string.IsNullOrEmpty(form))
                    continue;

                if (useWordForms)
                {
                    if (text.IndexOf(form, comparison) >= 0)
                        return true;
                }
                else if (ContainsWholeWord(text, form, comparison))
                {
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeYo(string value)
        {
            return value.Replace('ё', 'е').Replace('Ё', 'Е');
        }

        private static bool ContainsWholeWord(string text, string word, StringComparison comparison)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(word))
                return false;

            var pattern = matchCaseFromComparison(comparison)
                ? @"(?<!\p{L})" + Regex.Escape(word) + @"(?!\p{L})"
                : @"(?<![\p{L}])" + Regex.Escape(word) + @"(?![\p{L}])";

            return Regex.IsMatch(text, pattern, comparison == StringComparison.Ordinal
                ? RegexOptions.CultureInvariant
                : RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static bool matchCaseFromComparison(StringComparison comparison)
        {
            return comparison == StringComparison.Ordinal;
        }

        private static string GetStem(string word)
        {
            word = word.Trim();
            if (word.Length < 4)
                return word;

            foreach (var ending in RussianEndings.OrderByDescending(e => e.Length))
            {
                if (word.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                {
                    var stem = word.Substring(0, word.Length - ending.Length);
                    if (stem.Length >= 3)
                        return stem;
                }
            }

            foreach (var ending in EnglishEndings.OrderByDescending(e => e.Length))
            {
                if (word.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                {
                    var stem = word.Substring(0, word.Length - ending.Length);
                    if (stem.Length >= 3)
                        return stem;
                }
            }

            return word;
        }
    }
}
