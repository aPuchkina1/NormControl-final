using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Interfaces;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    public class TableOfContentsChecker : ITableOfContentsChecker
    {
        public List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var result = new List<DocumentAutoCheckIssueModel>();

            if (pages == null || pages.Count == 0)
                return result;

            var context = DocumentTextHelper.AnalyzeDocument(pages);

            if (!context.ContentsPage.HasValue)
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    "В документе не найден раздел «Содержание» или «Оглавление»."));
                return result;
            }

            var contentsPage = context.ContentsPage.Value;
            var tocText = BuildContentsText(pages, context);
            var tocLines = DocumentTextHelper.GetLines(tocText)
                .Where(x => !IsContentsHeadingLine(x))
                .ToList();

            CheckRequiredItems(result, tocText, contentsPage);
            CheckPageNumbersInContents(result, tocLines, contentsPage);
            CheckMainSectionsInContents(result, tocLines, contentsPage);

            return result;
        }

        private static string BuildContentsText(
            IReadOnlyList<DocumentPageTextModel> pages,
            DocumentAnalysisContext context)
        {
            if (!context.ContentsPage.HasValue)
                return string.Empty;

            var startPage = context.ContentsPage.Value;
            var lastPage = pages.Count == 0 ? startPage : pages.Max(x => x.PageNumber);
            var endPage = context.ContentsEndPage ?? Math.Min(startPage + 3, lastPage);

            if (endPage < startPage)
                endPage = startPage;

            return string.Join(Environment.NewLine, pages
                .Where(x => x.PageNumber >= startPage && x.PageNumber <= endPage)
                .OrderBy(x => x.PageNumber)
                .Select(x => x.Text));
        }

        private static void CheckRequiredItems(
            List<DocumentAutoCheckIssueModel> result,
            string tocText,
            int contentsPage)
        {
            if (!DocumentTextHelper.ContainsNormalized(tocText, "Введение"))
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    "В содержании не найден раздел «Введение».",
                    contentsPage));
            }

            if (!DocumentTextHelper.ContainsNormalized(tocText, "Заключение"))
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    "В содержании не найден раздел «Заключение».",
                    contentsPage));
            }

            var hasBibliography = DocumentTextHelper.BibliographyHeadings.Any(x =>
                DocumentTextHelper.ContainsNormalized(tocText, x));

            if (!hasBibliography)
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    "В содержании не найден раздел со списком использованных источников.",
                    contentsPage));
            }
        }

        private static void CheckPageNumbersInContents(
            List<DocumentAutoCheckIssueModel> result,
            List<string> lines,
            int contentsPage)
        {
            if (lines.Count == 0)
                return;

            var entries = ExtractContentsEntries(lines);

            if (entries.Count < 5)
                return;

            var entriesWithPageNumbers = entries.Count(x => x.HasPageNumber);

            if (entriesWithPageNumbers * 100 < entries.Count * 60)
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    "В содержании у большинства пунктов не удалось определить номера страниц. Проверьте оформление оглавления.",
                    contentsPage));
            }
        }

        private static List<ContentsEntryInfo> ExtractContentsEntries(List<string> lines)
        {
            var entries = new List<ContentsEntryInfo>();

            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];

                if (IsStandalonePageNumber(line) || IsDotsOnlyLine(line))
                    continue;

                if (!LooksLikeContentsEntry(line))
                    continue;

                entries.Add(new ContentsEntryInfo
                {
                    Text = line,
                    HasPageNumber = HasPageNumberAtEnd(line) ||
                                    HasPageNumberInNearbyLines(lines, i)
                });
            }

            return entries;
        }

        private static bool IsContentsHeadingLine(string line)
        {
            var normalizedLine = RemoveTrailingPageNumber(
                DocumentTextHelper.NormalizeForSearch(line));

            return DocumentTextHelper.ContentsHeadings.Any(heading =>
                string.Equals(
                    normalizedLine,
                    DocumentTextHelper.NormalizeForSearch(heading),
                    StringComparison.OrdinalIgnoreCase));
        }

        private static bool LooksLikeContentsEntry(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeForSearch(line);

            if (IsStandalonePageNumber(normalized) || IsDotsOnlyLine(normalized))
                return false;

            if (DocumentTextHelper.IntroductionHeadings.Any(x => normalized.Contains(DocumentTextHelper.NormalizeForSearch(x))) ||
                DocumentTextHelper.ConclusionHeadings.Any(x => normalized.Contains(DocumentTextHelper.NormalizeForSearch(x))) ||
                DocumentTextHelper.BibliographyHeadings.Any(x => normalized.Contains(DocumentTextHelper.NormalizeForSearch(x))) ||
                DocumentTextHelper.TermsHeadings.Any(x => normalized.Contains(DocumentTextHelper.NormalizeForSearch(x))) ||
                DocumentTextHelper.AnnotationHeadings.Any(x => normalized.Contains(DocumentTextHelper.NormalizeForSearch(x))) ||
                DocumentTextHelper.ApplicationHeadings.Any(x => normalized.StartsWith(DocumentTextHelper.NormalizeForSearch(x))))
            {
                return true;
            }

            if (Regex.IsMatch(normalized, @"^РАЗДЕЛ\s+\d{1,2}(\.|\s|$)", RegexOptions.IgnoreCase))
                return true;

            if (Regex.IsMatch(normalized, @"^\d{1,2}\.\d{1,2}(\.|\s)", RegexOptions.IgnoreCase))
                return true;

            if (Regex.IsMatch(normalized, @"^\d{1,2}(\.|\s+)(?!\d)\S+", RegexOptions.IgnoreCase))
                return true;

            return Regex.IsMatch(normalized, @"\.{2,}\s*\d{1,4}$", RegexOptions.IgnoreCase);
        }

        private static bool HasPageNumberAtEnd(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeSpaces(line);

            return Regex.IsMatch(normalized, @"\.{2,}\s*\d{1,4}$") ||
                   Regex.IsMatch(normalized, @"\s{2,}\d{1,4}$") ||
                   Regex.IsMatch(normalized, @"[^\d\.]\s+\d{1,4}$");
        }

        private static bool HasPageNumberInNearbyLines(List<string> lines, int currentIndex)
        {
            if (currentIndex + 1 < lines.Count)
            {
                var nextLine = lines[currentIndex + 1];

                if (IsStandalonePageNumber(nextLine))
                    return true;

                if (!LooksLikeContentsEntry(nextLine) && HasPageNumberAtEnd(nextLine))
                    return true;
            }

            if (currentIndex + 2 < lines.Count &&
                IsDotsOnlyLine(lines[currentIndex + 1]) &&
                IsStandalonePageNumber(lines[currentIndex + 2]))
            {
                return true;
            }

            return false;
        }

        private static bool IsStandalonePageNumber(string line)
        {
            return Regex.IsMatch(line.Trim(), @"^\d{1,4}$");
        }

        private static bool IsDotsOnlyLine(string line)
        {
            return Regex.IsMatch(line.Trim(), @"^[\.\s·…]+$");
        }

        private static string RemoveTrailingPageNumber(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return string.Empty;

            var result = Regex.Replace(line, @"\.{2,}\s*\d{1,4}$", string.Empty);
            result = Regex.Replace(result, @"\s{2,}\d{1,4}$", string.Empty);

            return result.Trim();
        }

        private static void CheckMainSectionsInContents(
            List<DocumentAutoCheckIssueModel> result,
            List<string> lines,
            int contentsPage)
        {
            var topLevelNumbers = ExtractTopLevelSectionNumbers(lines);

            if (topLevelNumbers.Count == 0)
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    "В содержании не найден первый основной раздел работы. Проверьте, что разделы пронумерованы и включены в содержание.",
                    contentsPage));
                return;
            }

            if (!topLevelNumbers.Contains(1))
            {
                result.Add(CheckerIssue.Create(
                    "Содержание",
                    $"В содержании первый найденный основной раздел имеет номер {topLevelNumbers.Min()}, хотя нумерация должна начинаться с 1.",
                    contentsPage));
                return;
            }

            var orderedNumbers = topLevelNumbers
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            if (orderedNumbers.Count <= 1)
                return;

            for (var i = 1; i < orderedNumbers.Count; i++)
            {
                if (orderedNumbers[i] != orderedNumbers[i - 1] + 1)
                {
                    result.Add(CheckerIssue.Create(
                        "Содержание",
                        $"В содержании нарушена последовательность основных разделов: после раздела {orderedNumbers[i - 1]} найден раздел {orderedNumbers[i]}.",
                        contentsPage));
                    return;
                }
            }
        }

        private static List<int> ExtractTopLevelSectionNumbers(List<string> lines)
        {
            var result = new List<int>();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (IsStandalonePageNumber(line) || IsDotsOnlyLine(line))
                    continue;

                var normalized = RemoveTrailingPageNumber(
                    DocumentTextHelper.NormalizeForSearch(line));

                var sectionMatch = Regex.Match(
                    normalized,
                    @"^РАЗДЕЛ\s+(\d{1,2})(\.|\s|$)",
                    RegexOptions.IgnoreCase);

                if (sectionMatch.Success &&
                    int.TryParse(sectionMatch.Groups[1].Value, out var sectionNumber))
                {
                    result.Add(sectionNumber);
                    continue;
                }

                var numberMatch = Regex.Match(
                    normalized,
                    @"^(\d{1,2})(\.|\s+)(?!\d)[А-ЯA-Z]",
                    RegexOptions.IgnoreCase);

                if (numberMatch.Success &&
                    int.TryParse(numberMatch.Groups[1].Value, out var number))
                {
                    result.Add(number);
                }
            }

            return result;
        }

        private class ContentsEntryInfo
        {
            public string Text { get; set; } = string.Empty;
            public bool HasPageNumber { get; set; }
        }
    }
}