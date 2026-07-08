using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace OfficeSearchRu
{
    internal static class OfficeTextExtractor
    {
        public static string ExtractText(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();

            if (IsZipBasedOffice(extension))
                return ExtractFromZipOffice(filePath, extension);

            if (IsLegacyOffice(extension))
                return LegacyOfficeTextExtractor.ExtractText(filePath);

            if (extension == ".rtf")
                return ExtractFromRtf(File.ReadAllText(filePath, Encoding.Default));

            if (IsPlainText(extension))
                return ReadPlainText(filePath);

            return string.Empty;
        }

        private static bool IsLegacyOffice(string extension)
        {
            return extension == ".doc" || extension == ".dot"
                || extension == ".xls" || extension == ".xlt" || extension == ".xla"
                || extension == ".ppt" || extension == ".pps" || extension == ".pot";
        }

        private static bool IsZipBasedOffice(string extension)
        {
            return extension == ".docx" || extension == ".docm" || extension == ".dotx" || extension == ".dotm"
                || extension == ".xlsx" || extension == ".xlsm" || extension == ".xltx" || extension == ".xltm"
                || extension == ".pptx" || extension == ".pptm" || extension == ".potx" || extension == ".potm"
                || extension == ".odt" || extension == ".ods" || extension == ".odp"
                || extension == ".vsdx" || extension == ".vsdm";
        }

        private static bool IsPlainText(string extension)
        {
            return extension == ".txt" || extension == ".log" || extension == ".csv" || extension == ".xml"
                || extension == ".json" || extension == ".md" || extension == ".ini" || extension == ".cfg"
                || extension == ".html" || extension == ".htm";
        }

        private static string ReadPlainText(string filePath)
        {
            try
            {
                return File.ReadAllText(filePath, Encoding.UTF8);
            }
            catch
            {
                return File.ReadAllText(filePath, Encoding.Default);
            }
        }

        private static string ExtractFromZipOffice(string filePath, string extension)
        {
            var parts = new List<string>();

            using (var archive = ZipFile.OpenRead(filePath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (!ShouldReadEntry(entry.FullName, extension))
                        continue;

                    try
                    {
                        using (var stream = entry.Open())
                        using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                        {
                            var content = reader.ReadToEnd();
                            parts.Add(ExtractXmlText(content));
                        }
                    }
                    catch
                    {
                        // пропускаем повреждённые записи
                    }
                }
            }

            return string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
        }

        private static bool ShouldReadEntry(string entryName, string extension)
        {
            entryName = entryName.Replace('\\', '/').ToLowerInvariant();

            switch (extension)
            {
                case ".docx":
                case ".docm":
                case ".dotx":
                case ".dotm":
                    return entryName.StartsWith("word/") && entryName.EndsWith(".xml");
                case ".odt":
                    return entryName.EndsWith(".xml");
                case ".xlsx":
                case ".xlsm":
                case ".xltx":
                case ".xltm":
                    return entryName.StartsWith("xl/") && entryName.EndsWith(".xml");
                case ".ods":
                    return entryName.EndsWith(".xml");
                case ".pptx":
                case ".pptm":
                case ".potx":
                case ".potm":
                    return entryName.StartsWith("ppt/") && entryName.EndsWith(".xml");
                case ".odp":
                    return entryName.EndsWith(".xml");
                case ".vsdx":
                case ".vsdm":
                    return entryName.StartsWith("visio/pages/") && entryName.EndsWith(".xml");
                default:
                    return entryName.EndsWith(".xml");
            }
        }

        private static string ExtractXmlText(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml))
                return string.Empty;

            try
            {
                var doc = XDocument.Parse(xml);
                return string.Join(" ", doc.DescendantNodes()
                    .OfType<XText>()
                    .Select(t => t.Value)
                    .Where(v => !string.IsNullOrWhiteSpace(v)));
            }
            catch
            {
                return Regex.Replace(xml, "<[^>]+>", " ");
            }
        }

        private static string ExtractFromRtf(string rtf)
        {
            var text = Regex.Replace(rtf, @"\\'[0-9a-fA-F]{2}", " ");
            text = Regex.Replace(text, @"\\[a-z]+\d*\s?", " ");
            text = Regex.Replace(text, "[{}]", " ");
            return text;
        }
    }
}
