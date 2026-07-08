using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace OfficeSearchRu
{
    internal enum SearchMatchMode
    {
        Any,
        All
    }

    internal sealed class SearchResultItem
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string Folder { get; set; }
        public long FileSize { get; set; }
        public string Status { get; set; }
        public ResultStatusKind StatusKind { get; set; }
        public Dictionary<string, bool> WordMatches { get; set; }
    }

    internal enum ResultStatusKind
    {
        Found,
        Partial,
        NotFound,
        Error,
        Skipped
    }

    internal sealed class SearchOptions
    {
        public string Folder { get; set; }
        public IList<string> Words { get; set; }
        public SearchMatchMode MatchMode { get; set; }
        public bool Recursive { get; set; }
        public bool MatchCase { get; set; }
        public bool UseWordForms { get; set; }
        public bool FilenameOnly { get; set; }
        public bool MatchedOnly { get; set; }
        public string FilePattern { get; set; }
        public AppConfig Config { get; set; }
    }

    internal sealed class FileSearcher
    {
        private volatile bool _cancelRequested;

        public event Action<SearchResultItem> ResultFound;
        public event Action<int> ProgressChanged;
        public event Action<string> StatusChanged;
        public event Action SearchCompleted;

        public void Cancel()
        {
            _cancelRequested = true;
        }

        public void Search(SearchOptions options)
        {
            _cancelRequested = false;
            var files = EnumerateFiles(options).ToList();
            var total = files.Count;
            var processed = 0;

            if (StatusChanged != null)
                StatusChanged("Найдено файлов для проверки: " + total);

            foreach (var file in files)
            {
                if (_cancelRequested)
                {
                    if (StatusChanged != null)
                        StatusChanged("Поиск отменён.");
                    break;
                }

                processed++;
                if (ProgressChanged != null)
                    ProgressChanged(total == 0 ? 0 : (processed * 100 / total));

                try
                {
                    var result = AnalyzeFile(file, options);
                    if (result == null)
                        continue;

                    if (options.MatchedOnly && result.StatusKind != ResultStatusKind.Found && result.StatusKind != ResultStatusKind.Partial)
                        continue;

                    if (ResultFound != null)
                        ResultFound(result);
                }
                catch (Exception ex)
                {
                    if (ResultFound != null)
                    {
                        ResultFound(new SearchResultItem
                        {
                            FileName = Path.GetFileName(file),
                            FullPath = file,
                            Folder = Path.GetDirectoryName(file),
                            FileSize = SafeFileSize(file),
                            Status = "Ошибка: " + ex.Message,
                            StatusKind = ResultStatusKind.Error,
                            WordMatches = options.Words.ToDictionary(w => w, w => false)
                        });
                    }
                }

                Thread.Sleep(0);
            }

            if (SearchCompleted != null)
                SearchCompleted();
        }

        private static SearchResultItem AnalyzeFile(string file, SearchOptions options)
        {
            var extension = Path.GetExtension(file);
            if (!options.Config.ShouldSearchExtension(extension))
                return null;

            if (!MatchesPattern(Path.GetFileName(file), options.FilePattern))
                return null;

            var wordMatches = new Dictionary<string, bool>();
            string searchableText;

            if (options.FilenameOnly)
            {
                searchableText = Path.GetFileName(file);
            }
            else
            {
                searchableText = OfficeTextExtractor.ExtractText(file);
                if (string.IsNullOrWhiteSpace(searchableText))
                    searchableText = string.Empty;
            }

            foreach (var word in options.Words)
            {
                wordMatches[word] = WordFormHelper.ContainsAnyForm(searchableText, word, options.MatchCase, options.UseWordForms);
            }

            var foundCount = wordMatches.Count(kv => kv.Value);
            var allFound = foundCount == options.Words.Count;
            var anyFound = foundCount > 0;

            bool isMatch;
            if (options.MatchMode == SearchMatchMode.All)
                isMatch = allFound;
            else
                isMatch = anyFound;

            if (!isMatch && options.MatchedOnly)
                return null;

            var statusKind = ResultStatusKind.NotFound;
            var status = "Не найдено";

            if (allFound)
            {
                statusKind = ResultStatusKind.Found;
                status = "Найдено";
            }
            else if (anyFound)
            {
                statusKind = ResultStatusKind.Partial;
                status = "Частично";
            }
            else if (!options.MatchedOnly)
            {
                statusKind = ResultStatusKind.NotFound;
                status = "Не найдено";
            }
            else
            {
                return null;
            }

            return new SearchResultItem
            {
                FileName = Path.GetFileName(file),
                FullPath = file,
                Folder = Path.GetDirectoryName(file),
                FileSize = SafeFileSize(file),
                Status = status,
                StatusKind = statusKind,
                WordMatches = wordMatches
            };
        }

        private static IEnumerable<string> EnumerateFiles(SearchOptions options)
        {
            if (!Directory.Exists(options.Folder))
                yield break;

            var searchOption = options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(options.Folder, "*.*", searchOption);
            }
            catch
            {
                yield break;
            }

            foreach (var file in files)
            {
                yield return file;
            }
        }

        private static bool MatchesPattern(string fileName, string pattern)
        {
            if (string.IsNullOrWhiteSpace(pattern) || pattern == "*.*" || pattern == "*")
                return true;

            pattern = pattern.Trim();
            if (pattern.StartsWith("*"))
                return fileName.EndsWith(pattern.TrimStart('*'), StringComparison.OrdinalIgnoreCase);

            return fileName.IndexOf(pattern.Replace("*", ""), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static long SafeFileSize(string path)
        {
            try
            {
                return new FileInfo(path).Length;
            }
            catch
            {
                return 0;
            }
        }
    }
}
