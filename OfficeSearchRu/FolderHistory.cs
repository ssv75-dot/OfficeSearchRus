using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OfficeSearchRu
{
    internal sealed class FolderHistory
    {
        private const int MaxCount = 10;
        private const string SectionName = "RecentFolders";

        private readonly string _configPath;
        private readonly List<string> _folders = new List<string>();

        public FolderHistory(string configPath)
        {
            _configPath = configPath;
            Load();
        }

        public IList<string> Folders
        {
            get { return _folders.AsReadOnly(); }
        }

        public void Add(string folder)
        {
            folder = (folder ?? string.Empty).Trim();
            if (folder.Length == 0 || !Directory.Exists(folder))
                return;

            _folders.RemoveAll(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
            _folders.Insert(0, folder);

            while (_folders.Count > MaxCount)
                _folders.RemoveAt(_folders.Count - 1);

            Save();
        }

        private void Load()
        {
            _folders.Clear();
            if (!File.Exists(_configPath))
                return;

            var lines = File.ReadAllLines(_configPath, Encoding.UTF8);
            var inSection = false;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    var section = line.Substring(1, line.Length - 2).Trim();
                    inSection = string.Equals(section, SectionName, StringComparison.OrdinalIgnoreCase);
                    continue;
                }

                if (!inSection)
                    continue;

                var path = line;
                if (line.Contains("="))
                    path = line.Split(new[] { '=' }, 2)[1].Trim();

                if (path.Length > 0 && Directory.Exists(path) &&
                    !_folders.Any(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase)))
                {
                    _folders.Add(path);
                }

                if (_folders.Count >= MaxCount)
                    break;
            }
        }

        private void Save()
        {
            var lines = new List<string>();
            if (File.Exists(_configPath))
                lines.AddRange(File.ReadAllLines(_configPath, Encoding.UTF8));

            lines = RemoveSection(lines, SectionName);

            if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[lines.Count - 1]))
                lines.Add(string.Empty);

            lines.Add("[" + SectionName + "]");
            for (var i = 0; i < _folders.Count; i++)
                lines.Add("folder" + (i + 1) + "=" + _folders[i]);

            File.WriteAllLines(_configPath, lines.ToArray(), Encoding.UTF8);
        }

        private static List<string> RemoveSection(List<string> lines, string sectionName)
        {
            var result = new List<string>();
            var skipping = false;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    var section = line.Substring(1, line.Length - 2).Trim();
                    skipping = string.Equals(section, sectionName, StringComparison.OrdinalIgnoreCase);
                    if (skipping)
                        continue;
                }

                if (!skipping)
                    result.Add(rawLine);
            }

            while (result.Count > 0 && string.IsNullOrWhiteSpace(result[result.Count - 1]))
                result.RemoveAt(result.Count - 1);

            return result;
        }
    }
}
