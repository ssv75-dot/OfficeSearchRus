using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OfficeSearchRu
{
    internal sealed class AppConfig
    {
        public const string ConfigFileName = "OfficeSearchRu.ini";

        public List<string> TextExtensions { get; private set; }
        public List<string> BinaryExtensions { get; private set; }
        public List<string> OfficeExtensions { get; private set; }

        public string ConfigPath { get; private set; }

        public AppConfig()
        {
            ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);
            LoadDefaults();
            if (File.Exists(ConfigPath))
            {
                LoadFromFile(ConfigPath);
                EnsureLegacyExtensions();
            }
            else
                SaveToFile(ConfigPath);
        }

        private void EnsureLegacyExtensions()
        {
            var legacy = new[] { ".doc", ".dot", ".xls", ".xlt", ".xla", ".ppt", ".pps", ".pot" };
            var changed = false;
            foreach (var ext in legacy)
            {
                if (!OfficeExtensions.Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)))
                {
                    OfficeExtensions.Add(ext);
                    changed = true;
                }
            }
            if (changed)
                SaveToFile(ConfigPath);
        }

        private void LoadDefaults()
        {
            OfficeExtensions = new List<string>
            {
                ".docx", ".docm", ".dotx", ".dotm", ".doc", ".dot",
                ".xlsx", ".xlsm", ".xltx", ".xltm", ".xls", ".xlt", ".xla",
                ".pptx", ".pptm", ".potx", ".potm", ".ppt", ".pps", ".pot",
                ".odt", ".ods", ".odp",
                ".vsdx", ".vsdm"
            };

            TextExtensions = new List<string>
            {
                ".txt", ".log", ".csv", ".xml", ".json", ".md", ".rtf", ".ini", ".cfg", ".html", ".htm"
            };

            BinaryExtensions = new List<string>
            {
                ".exe", ".dll", ".zip", ".rar", ".7z", ".jpg", ".jpeg", ".png", ".gif", ".bmp",
                ".mp3", ".mp4", ".avi", ".pdf", ".iso", ".bin"
            };
        }

        public void LoadFromFile(string path)
        {
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            string section = null;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                var value = line;
                if (line.Contains("="))
                    value = line.Split(new[] { '=' }, 2)[1].Trim();

                var items = ParseList(value);
                if (items.Count == 0)
                    continue;

                if (string.Equals(section, "TextExtensionList", StringComparison.OrdinalIgnoreCase))
                    TextExtensions = items;
                else if (string.Equals(section, "BinaryExtensionList", StringComparison.OrdinalIgnoreCase))
                    BinaryExtensions = items;
                else if (string.Equals(section, "OfficeExtensionList", StringComparison.OrdinalIgnoreCase))
                    OfficeExtensions = items;
            }
        }

        public void SaveToFile(string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine("; Конфигурация «Поиск в Office»");
            sb.AppendLine("; Расширения указываются через точку с запятой");
            sb.AppendLine();
            sb.AppendLine("[OfficeExtensionList]");
            sb.AppendLine(JoinList(OfficeExtensions));
            sb.AppendLine();
            sb.AppendLine("[TextExtensionList]");
            sb.AppendLine(JoinList(TextExtensions));
            sb.AppendLine();
            sb.AppendLine("[BinaryExtensionList]");
            sb.AppendLine(JoinList(BinaryExtensions));
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        public bool ShouldSearchExtension(string extension)
        {
            extension = NormalizeExtension(extension);
            if (BinaryExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase)))
                return false;
            return OfficeExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase))
                || TextExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
        }

        public string GetSearchDescription()
        {
            return "Поиск внутри: Word (.doc, .docx), Excel (.xls, .xlsx), PowerPoint (.ppt, .pptx), LibreOffice, Visio. " +
                   "Также в текстовых: " + JoinList(TextExtensions) + ". " +
                   "Пропускаются: " + JoinList(BinaryExtensions) + ".";
        }

        private static List<string> ParseList(string value)
        {
            return value
                .Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(NormalizeExtension)
                .Where(s => s.Length > 1)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string JoinList(IEnumerable<string> items)
        {
            return string.Join(";", items);
        }

        private static string NormalizeExtension(string ext)
        {
            ext = ext.Trim().ToLowerInvariant();
            if (!ext.StartsWith("."))
                ext = "." + ext;
            return ext;
        }
    }
}
