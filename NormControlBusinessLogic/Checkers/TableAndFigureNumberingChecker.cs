using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Interfaces;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    public class TableAndFigureNumberingChecker : ITableAndFigureNumberingChecker
    {
        public List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var result = new List<DocumentAutoCheckIssueModel>();

            if (pages == null || pages.Count == 0)
                return result;

            var context = DocumentTextHelper.AnalyzeDocument(pages);
            var pagesForCheck = context.MainPartPages;

            if (pagesForCheck.Count == 0)
                return result;

            CheckItemType(
                result,
                pagesForCheck,
                "Рисунок",
                "рисунок",
                "Нумерация рисунков",
                ItemKind.Figure);

            CheckItemType(
                result,
                pagesForCheck,
                "Таблица",
                "таблицу",
                "Нумерация таблиц",
                ItemKind.Table);

            return result;
        }

        private static void CheckItemType(
            List<DocumentAutoCheckIssueModel> result,
            IReadOnlyList<DocumentPageTextModel> pages,
            string captionWord,
            string itemNameInMessage,
            string categoryName,
            ItemKind itemKind)
        {
            var captions = ExtractCaptions(pages, itemKind);
            var references = ExtractReferences(pages, itemKind);

            CheckDuplicateCaptions(result, captions, captionWord, categoryName);
            CheckCaptionSequence(result, captions, captionWord, categoryName);
            CheckClearlyInvalidReferences(result, references, captions, itemNameInMessage);
        }

        private static List<NumberOccurrence> ExtractCaptions(
            IReadOnlyList<DocumentPageTextModel> pages,
            ItemKind itemKind)
        {
            var result = new List<NumberOccurrence>();

            foreach (var page in pages)
            {
                var lines = DocumentTextHelper.GetLines(page.Text);

                foreach (var line in lines)
                {
                    if (TryExtractCaptionNumber(line, itemKind, out var number))
                    {
                        result.Add(new NumberOccurrence
                        {
                            Number = NormalizeNumber(number),
                            PageNumber = page.PageNumber
                        });
                    }
                }
            }

            return result
                .GroupBy(x => $"{x.PageNumber}:{x.Number}", StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First())
                .ToList();
        }

        private static List<NumberOccurrence> ExtractReferences(
            IReadOnlyList<DocumentPageTextModel> pages,
            ItemKind itemKind)
        {
            var result = new List<NumberOccurrence>();

            foreach (var page in pages)
            {
                var lines = DocumentTextHelper.GetLines(page.Text);

                foreach (var line in lines)
                {
                    if (IsCaptionLine(line, itemKind))
                        continue;

                    if (IsContentsLikeLine(line))
                        continue;

                    foreach (var number in ExtractReferenceNumbers(line, itemKind))
                    {
                        result.Add(new NumberOccurrence
                        {
                            Number = NormalizeNumber(number),
                            PageNumber = page.PageNumber
                        });
                    }
                }
            }

            return result
                .GroupBy(x => $"{x.PageNumber}:{x.Number}", StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First())
                .ToList();
        }

        private static bool TryExtractCaptionNumber(
            string line,
            ItemKind itemKind,
            out string number)
        {
            number = string.Empty;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeSpaces(line);

            if (IsContinuationCaptionLine(normalized, itemKind))
                return false;

            var word = itemKind == ItemKind.Figure ? "Рисунок" : "Таблица";

            var match = Regex.Match(
                normalized,
                $@"^\s*{word}\s+([А-ЯA-Z]?\d+(?:\.\d+)*|[А-ЯA-Z]\.\d+(?:\.\d+)*)\s*($|[—\-–.:\s])",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            number = match.Groups[1].Value;

            return IsValidItemNumber(number);
        }

        private static bool IsCaptionLine(string line, ItemKind itemKind)
        {
            return TryExtractCaptionNumber(line, itemKind, out _);
        }

        private static bool IsContinuationCaptionLine(string line, ItemKind itemKind)
        {
            var normalized = DocumentTextHelper.NormalizeForSearch(line);

            if (itemKind == ItemKind.Table)
            {
                return Regex.IsMatch(
                    normalized,
                    @"^(ПРОДОЛЖЕНИЕ|ОКОНЧАНИЕ)\s+ТАБЛИЦЫ\s+",
                    RegexOptions.IgnoreCase);
            }

            return false;
        }

        private static IEnumerable<string> ExtractReferenceNumbers(string line, ItemKind itemKind)
        {
            if (string.IsNullOrWhiteSpace(line))
                yield break;

            var normalized = DocumentTextHelper.NormalizeSpaces(line);

            var pattern = itemKind == ItemKind.Figure
                ? @"\b(?:рисунке|рисунку|рисунка|рисунок|рис\.)\s+([А-ЯA-Z]?\d+(?:\.\d+)*|[А-ЯA-Z]\.\d+(?:\.\d+)*)"
                : @"\b(?:таблице|таблицу|таблицы|таблица|табл\.)\s+([А-ЯA-Z]?\d+(?:\.\d+)*|[А-ЯA-Z]\.\d+(?:\.\d+)*)";

            foreach (Match match in Regex.Matches(normalized, pattern, RegexOptions.IgnoreCase))
            {
                var number = match.Groups[1].Value;

                if (IsValidItemNumber(number))
                    yield return number;
            }
        }

        private static bool IsValidItemNumber(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var normalized = NormalizeNumber(value);

            if (Regex.IsMatch(normalized, @"^\d{1,3}$"))
                return true;

            if (Regex.IsMatch(normalized, @"^\d{1,2}\.\d{1,3}(\.\d{1,3})?$"))
                return true;

            if (Regex.IsMatch(normalized, @"^[А-ЯA-Z]\.\d{1,3}(\.\d{1,3})?$"))
                return true;

            if (Regex.IsMatch(normalized, @"^[А-ЯA-Z]\d{1,3}$"))
                return true;

            return false;
        }

        private static void CheckDuplicateCaptions(
            List<DocumentAutoCheckIssueModel> result,
            List<NumberOccurrence> captions,
            string captionWord,
            string categoryName)
        {
            if (captions.Count < 2)
                return;

            var duplicate = captions
                .GroupBy(x => x.Number, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(x => x.Count() > 1);

            if (duplicate == null)
                return;

            result.Add(CheckerIssue.Create(
                categoryName,
                $"Обнаружен повтор номера: {captionWord} {duplicate.Key}. Проверьте нумерацию и подписи.",
                duplicate.First().PageNumber));
        }

        private static void CheckCaptionSequence(
            List<DocumentAutoCheckIssueModel> result,
            List<NumberOccurrence> captions,
            string captionWord,
            string categoryName)
        {
            if (captions.Count < 3)
                return;

            var parsed = captions
                .Select(x => new ParsedNumberOccurrence
                {
                    OriginalNumber = x.Number,
                    PageNumber = x.PageNumber,
                    Parts = ParseNumberParts(x.Number)
                })
                .Where(x => x.Parts.Count > 0)
                .ToList();

            if (parsed.Count < 3)
                return;

            var simpleNumbers = parsed
                .Where(x => x.Parts.Count == 1)
                .ToList();

            if (simpleNumbers.Count >= 3)
            {
                CheckSimpleNumberSequence(result, simpleNumbers, captionWord, categoryName);
                return;
            }

            var chapterNumbers = parsed
                .Where(x => x.Parts.Count >= 2)
                .ToList();

            CheckChapterNumberSequence(result, chapterNumbers, captionWord, categoryName);
        }

        private static void CheckSimpleNumberSequence(
            List<DocumentAutoCheckIssueModel> result,
            List<ParsedNumberOccurrence> captions,
            string captionWord,
            string categoryName)
        {
            var ordered = captions
                .OrderBy(x => x.PageNumber)
                .ToList();

            for (var i = 1; i < ordered.Count; i++)
            {
                var previous = ordered[i - 1];
                var current = ordered[i];

                if (current.Parts[0] == previous.Parts[0])
                    continue;

                if (current.Parts[0] < previous.Parts[0])
                {
                    result.Add(CheckerIssue.Create(
                        categoryName,
                        $"Нарушен порядок нумерации: после «{captionWord} {previous.OriginalNumber}» найден «{captionWord} {current.OriginalNumber}».",
                        current.PageNumber));
                    return;
                }

                if (current.Parts[0] > previous.Parts[0] + 1)
                {
                    result.Add(CheckerIssue.Create(
                        categoryName,
                        $"В нумерации есть пропуск: после «{captionWord} {previous.OriginalNumber}» найден «{captionWord} {current.OriginalNumber}».",
                        current.PageNumber));
                    return;
                }
            }
        }

        private static void CheckChapterNumberSequence(
            List<DocumentAutoCheckIssueModel> result,
            List<ParsedNumberOccurrence> captions,
            string captionWord,
            string categoryName)
        {
            if (captions.Count < 3)
                return;

            foreach (var group in captions
                         .Where(x => x.Parts.Count >= 2)
                         .GroupBy(x => x.Parts[0])
                         .Where(x => x.Count() >= 2))
            {
                var ordered = group
                    .OrderBy(x => x.PageNumber)
                    .ToList();

                for (var i = 1; i < ordered.Count; i++)
                {
                    var previous = ordered[i - 1];
                    var current = ordered[i];

                    if (current.Parts[1] == previous.Parts[1])
                        continue;

                    if (current.Parts[1] < previous.Parts[1])
                    {
                        result.Add(CheckerIssue.Create(
                            categoryName,
                            $"Нарушен порядок нумерации: после «{captionWord} {previous.OriginalNumber}» найден «{captionWord} {current.OriginalNumber}».",
                            current.PageNumber));
                        return;
                    }

                    if (current.Parts[1] > previous.Parts[1] + 1)
                    {
                        result.Add(CheckerIssue.Create(
                            categoryName,
                            $"В нумерации есть пропуск: после «{captionWord} {previous.OriginalNumber}» найден «{captionWord} {current.OriginalNumber}».",
                            current.PageNumber));
                        return;
                    }
                }
            }
        }

        private static void CheckClearlyInvalidReferences(
            List<DocumentAutoCheckIssueModel> result,
            List<NumberOccurrence> references,
            List<NumberOccurrence> captions,
            string itemNameInMessage)
        {
            if (references.Count == 0 || captions.Count == 0)
                return;

            var captionNumbers = captions
                .Select(x => x.Number)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var reference in references)
            {
                if (captionNumbers.Contains(reference.Number))
                    continue;

                if (!IsClearlyOutsideCaptionRange(reference.Number, captions))
                    continue;

                result.Add(CheckerIssue.Create(
                    "Ссылки на таблицы и рисунки",
                    $"В тексте есть ссылка на {itemNameInMessage} {reference.Number}, но соответствующая подпись не найдена.",
                    reference.PageNumber));
                return;
            }
        }

        private static bool IsClearlyOutsideCaptionRange(
            string referenceNumber,
            List<NumberOccurrence> captions)
        {
            var referenceParts = ParseNumberParts(referenceNumber);

            if (referenceParts.Count == 0)
                return false;

            var captionParts = captions
                .Select(x => ParseNumberParts(x.Number))
                .Where(x => x.Count > 0)
                .ToList();

            if (captionParts.Count == 0)
                return false;

            if (referenceParts.Count == 1)
            {
                var simpleCaptionNumbers = captionParts
                    .Where(x => x.Count == 1)
                    .Select(x => x[0])
                    .ToList();

                if (simpleCaptionNumbers.Count == 0)
                    return false;

                return referenceParts[0] > simpleCaptionNumbers.Max() + 3;
            }

            if (referenceParts.Count >= 2)
            {
                var sameChapterCaptionNumbers = captionParts
                    .Where(x => x.Count >= 2 && x[0] == referenceParts[0])
                    .Select(x => x[1])
                    .ToList();

                if (sameChapterCaptionNumbers.Count == 0)
                    return false;

                return referenceParts[1] > sameChapterCaptionNumbers.Max() + 3;
            }

            return false;
        }

        private static bool IsContentsLikeLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeForSearch(line);

            if (Regex.IsMatch(normalized, @"\.{2,}\s*\d{1,4}$"))
                return true;

            if (Regex.IsMatch(normalized, @"\s{2,}\d{1,4}$"))
                return true;

            return false;
        }

        private static List<int> ParseNumberParts(string value)
        {
            var normalized = NormalizeNumber(value);

            if (!Regex.IsMatch(normalized, @"^\d+(\.\d+)*$"))
                return new List<int>();

            return normalized
                .Split('.', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.TryParse(x, out var number) ? number : 0)
                .Where(x => x > 0)
                .ToList();
        }

        private static string NormalizeNumber(string value)
        {
            return DocumentTextHelper.NormalizeForSearch(value)
                .Replace(" ", string.Empty)
                .Replace("Ё", "Е");
        }

        private enum ItemKind
        {
            Figure,
            Table
        }

        private class NumberOccurrence
        {
            public string Number { get; set; } = string.Empty;
            public int PageNumber { get; set; }
        }

        private class ParsedNumberOccurrence
        {
            public string OriginalNumber { get; set; } = string.Empty;
            public int PageNumber { get; set; }
            public List<int> Parts { get; set; } = new();
        }
    }
}