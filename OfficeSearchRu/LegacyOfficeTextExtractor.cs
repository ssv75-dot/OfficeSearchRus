using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace OfficeSearchRu
{
    internal static class LegacyOfficeTextExtractor
    {
        public static string ExtractText(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (!IsLegacyFormat(extension))
                return string.Empty;

            var comText = TryComExtract(filePath, extension);
            if (!string.IsNullOrWhiteSpace(comText))
                return comText;

            return ExtractReadableStrings(filePath);
        }

        private static bool IsLegacyFormat(string extension)
        {
            return extension == ".doc" || extension == ".dot"
                || extension == ".xls" || extension == ".xlt" || extension == ".xla"
                || extension == ".ppt" || extension == ".pps" || extension == ".pot"
                || extension == ".rtf";
        }

        private static string TryComExtract(string filePath, string extension)
        {
            if (extension == ".doc" || extension == ".dot")
                return TryWordCom(filePath);
            if (extension == ".xls" || extension == ".xlt" || extension == ".xla")
                return TryExcelCom(filePath);
            if (extension == ".ppt" || extension == ".pps" || extension == ".pot")
                return TryPowerPointCom(filePath);
            return null;
        }

        private static string TryWordCom(string filePath)
        {
            object wordApp = null;
            object doc = null;
            try
            {
                var wordType = Type.GetTypeFromProgID("Word.Application");
                if (wordType == null)
                    return null;

                wordApp = Activator.CreateInstance(wordType);
                SetProperty(wordApp, "Visible", false);

                var documents = GetProperty(wordApp, "Documents");
                doc = InvokeMethod(documents, "Open", new object[]
                {
                    filePath, Missing.Value, true, Missing.Value, Missing.Value,
                    Missing.Value, Missing.Value, Missing.Value, Missing.Value,
                    Missing.Value, Missing.Value, false
                });

                var content = GetProperty(doc, "Content");
                var text = GetProperty(content, "Text") as string;
                return text ?? string.Empty;
            }
            catch
            {
                return null;
            }
            finally
            {
                ReleaseCom(doc, "Close", new object[] { false, Missing.Value, Missing.Value });
                ReleaseCom(wordApp, "Quit", new object[] { false, Missing.Value, Missing.Value });
            }
        }

        private static string TryExcelCom(string filePath)
        {
            object excelApp = null;
            object workbook = null;
            try
            {
                var excelType = Type.GetTypeFromProgID("Excel.Application");
                if (excelType == null)
                    return null;

                excelApp = Activator.CreateInstance(excelType);
                SetProperty(excelApp, "Visible", false);
                SetProperty(excelApp, "DisplayAlerts", false);

                var workbooks = GetProperty(excelApp, "Workbooks");
                workbook = InvokeMethod(workbooks, "Open", new object[] { filePath, Missing.Value, true });

                var sheet = GetProperty(workbook, "ActiveSheet");
                var usedRange = GetProperty(sheet, "UsedRange");
                var value = GetProperty(usedRange, "Value2");

                return FlattenExcelValue(value);
            }
            catch
            {
                return null;
            }
            finally
            {
                ReleaseCom(workbook, "Close", new object[] { false });
                ReleaseCom(excelApp, "Quit");
            }
        }

        private static string TryPowerPointCom(string filePath)
        {
            object pptApp = null;
            object presentation = null;
            try
            {
                var pptType = Type.GetTypeFromProgID("PowerPoint.Application");
                if (pptType == null)
                    return null;

                pptApp = Activator.CreateInstance(pptType);
                SetProperty(pptApp, "Visible", 0);

                var presentations = GetProperty(pptApp, "Presentations");
                presentation = InvokeMethod(presentations, "Open", new object[] { filePath, -1, -1, 0 });

                var slides = GetProperty(presentation, "Slides");
                var count = (int)GetProperty(slides, "Count");
                var sb = new StringBuilder();

                for (var i = 1; i <= count; i++)
                {
                    var slide = InvokeMethod(slides, "Item", new object[] { i });
                    var shapes = GetProperty(slide, "Shapes");
                    var shapeCount = (int)GetProperty(shapes, "Count");

                    for (var j = 1; j <= shapeCount; j++)
                    {
                        var shape = InvokeMethod(shapes, "Item", new object[] { j });
                        var hasText = Convert.ToInt32(GetProperty(shape, "HasTextFrame"));
                        if (hasText != 0)
                        {
                            var textFrame = GetProperty(shape, "TextFrame");
                            var textRange = GetProperty(textFrame, "TextRange");
                            var text = GetProperty(textRange, "Text") as string;
                            if (!string.IsNullOrWhiteSpace(text))
                                sb.Append(text).Append(' ');
                        }
                    }
                }

                return sb.ToString();
            }
            catch
            {
                return null;
            }
            finally
            {
                ReleaseCom(presentation, "Close");
                ReleaseCom(pptApp, "Quit");
            }
        }

        private static string FlattenExcelValue(object value)
        {
            if (value == null)
                return string.Empty;

            var sb = new StringBuilder();
            var array = value as Array;
            if (array != null)
            {
                foreach (var item in array)
                {
                    if (item != null)
                    {
                        sb.Append(item.ToString());
                        sb.Append(' ');
                    }
                }
            }
            else
            {
                sb.Append(value.ToString());
            }

            return sb.ToString();
        }

        private static string ExtractReadableStrings(string filePath)
        {
            var bytes = File.ReadAllBytes(filePath);
            var sb = new StringBuilder();

            AppendUtf16Strings(bytes, sb);
            AppendAsciiStrings(bytes, sb);

            if (Path.GetExtension(filePath).Equals(".rtf", StringComparison.OrdinalIgnoreCase))
                return CleanRtf(sb.ToString());

            return sb.ToString();
        }

        private static void AppendUtf16Strings(byte[] bytes, StringBuilder sb)
        {
            var current = new StringBuilder();
            for (var i = 0; i + 1 < bytes.Length; i += 2)
            {
                var ch = (char)(bytes[i] | (bytes[i + 1] << 8));
                if (IsReadableChar(ch))
                {
                    current.Append(ch);
                }
                else
                {
                    FlushString(current, sb);
                }
            }
            FlushString(current, sb);
        }

        private static void AppendAsciiStrings(byte[] bytes, StringBuilder sb)
        {
            var current = new StringBuilder();
            foreach (var b in bytes)
            {
                var ch = (char)b;
                if (ch >= 32 && ch < 127)
                    current.Append(ch);
                else
                    FlushString(current, sb);
            }
            FlushString(current, sb);
        }

        private static void FlushString(StringBuilder current, StringBuilder target)
        {
            if (current.Length >= 3)
                target.Append(current).Append(' ');
            current.Clear();
        }

        private static bool IsReadableChar(char ch)
        {
            if (char.IsLetterOrDigit(ch))
                return true;
            return ch == ' ' || ch == '.' || ch == ',' || ch == '-' || ch == '_' || ch == ':' || ch == ';';
        }

        private static string CleanRtf(string text)
        {
            text = Regex.Replace(text, @"\\'[0-9a-fA-F]{2}", " ");
            text = Regex.Replace(text, @"\\[a-z]+\d*\s?", " ");
            text = Regex.Replace(text, "[{}]", " ");
            return text;
        }

        private static object GetProperty(object target, string name)
        {
            return target.GetType().InvokeMember(name, BindingFlags.GetProperty, null, target, null);
        }

        private static void SetProperty(object target, string name, object value)
        {
            target.GetType().InvokeMember(name, BindingFlags.SetProperty, null, target, new[] { value });
        }

        private static object InvokeMethod(object target, string name, object[] args)
        {
            return target.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, target, args);
        }

        private static void ReleaseCom(object comObject, string quitMethod, object[] args)
        {
            if (comObject == null)
                return;

            try
            {
                if (!string.IsNullOrEmpty(quitMethod))
                    InvokeMethod(comObject, quitMethod, args ?? new object[0]);
            }
            catch
            {
                // игнорируем ошибки при закрытии COM
            }
        }

        private static void ReleaseCom(object comObject, string quitMethod)
        {
            ReleaseCom(comObject, quitMethod, null);
        }
    }
}
