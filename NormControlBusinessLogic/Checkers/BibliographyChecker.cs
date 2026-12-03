using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Interfaces;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    public class BibliographyChecker : IBibliographyChecker
    {
        public List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var result = new List<DocumentAutoCheckIssueModel>();

            if (pages == null || pages.Count == 0)
                return result;

            var context = DocumentTextHelper.AnalyzeDocument(pages);

            if (!context.BibliographyPage.HasValue)
                return result;

            var bibliographyPage = context.BibliographyPage.Value;
            var records = ExtractBibliographyRecords(pages, context);

            if (records.Count == 0)
            {
                result.Add(CheckerIssue.Create(
                    "Список источников",
                    "В списке использованных источников не найдены пронумерованные записи. Проверьте оформление списка литературы.",
                    bibliographyPage));
                return result;
            }

            CheckNumbering(result, records, bibliographyPage);
            CheckReferencesToSources(result, pages, records, bibliographyPage);
            CheckYears(result, records, bibliographyPage);

            return result;
        }

        private static List<BibliographyRecord> ExtractBibliographyRecords(
            IReadOnlyList<DocumentPageTextModel> pages,
            DocumentAnalysisContext context)
        {
            var result = new List<BibliographyRecord>();

            if (!context.BibliographyPage.HasValue)
                return result;

            var startPage = context.BibliographyPage.Value;
            var endPage = context.ApplicationStartPage.HasValue
                ? context.ApplicationStartPage.Value - 1
                : pages.Max(x => x.PageNumber);

            BibliographyRecord? currentRecord = null;

            foreach (var page in pages
                         .Where(x => x.PageNumber >= startPage && x.PageNumber <= endPage)
                         .OrderBy(x => x.PageNumber))
            {
                var lines = DocumentTextHelper.GetLines(page.Text);

                foreach (var line in lines)
                {
                    if (IsBibliographyHeadingLine(line))
                        continue;

                    if (IsPageNumberLine(line))
                        continue;

                    if (TryParseRecordStart(line, out var number, out var text))
                    {
                        if (currentRecord != null)
                            result.Add(currentRecord);

                        currentRecord = new BibliographyRecord
                        {
                            Number = number,
                            Text = text,
                            PageNumber = page.PageNumber
                        };

                        continue;
                    }

                    if (currentRecord != null && LooksLikeRecordContinuation(line))
                    {
                        currentRecord.Text = string.IsNullOrWhiteSpace(currentRecord.Text)
                            ? line.Trim()
                            : $"{currentRecord.Text} {line.Trim()}";
                    }
                }
            }

            if (currentRecord != null)
                result.Add(currentRecord);

            return result
                .Where(x => !string.IsNullOrWhiteSpace(x.Text) && x.Text.Length >= 8)
                .ToList();
        }

        private static bool TryParseRecordStart(string line, out int number, out string text)
        {
            number = 0;
            text = string.Empty;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeSpaces(line);

            var match = Regex.Match(
                normalized,
                @"^\s*(?:\[(\d{1,3})\]\s+|(\d{1,3})[\.\)]\s+|(\d{1,3})[\.\)]\s*$|(\d{1,3})\s+)(.*)$",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            var numberText = match.Groups[1].Success
                ? match.Groups[1].Value
                : match.Groups[2].Success
                    ? match.Groups[2].Value
                    : match.Groups[3].Success
                        ? match.Groups[3].Value
                        : match.Groups[4].Value;

            if (!int.TryParse(numberText, out number))
                return false;

            text = match.Groups[5].Value.Trim();

            if (number <= 0 || number > 300)
                return false;

            if (Regex.IsMatch(normalized, @"^\s*\d{1,2}\.\d{1,2}\.\d{2,4}\.?\s*$"))
                return false;

            if (Regex.IsMatch(normalized, @"^\s*\d{1,2}\.\d{1,2}\.\d{2,4}"))
                return false;

            if (Regex.IsMatch(normalized, @"^\s*\d{1,2}\.\d{1,2}\.\d{1,2}"))
                return false;

            if (string.IsNullOrWhiteSpace(text))
                return true;

            if (Regex.IsMatch(text, @"^\d{1,4}$"))
                return false;

            return true;
        }

        private static bool LooksLikeRecordContinuation(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeForSearch(line);

            if (IsPageNumberLine(normalized))
                return false;

            if (IsBibliographyHeadingLine(normalized))
                return false;

            if (DocumentTextHelper.IsApplicationHeadingLine(normalized))
                return false;

            if (Regex.IsMatch(normalized, @"^ПРИЛОЖЕНИ", RegexOptions.IgnoreCase))
                return false;

            return true;
        }

        private static bool IsBibliographyHeadingLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalizedLine = DocumentTextHelper.NormalizeForSearch(line);

            return DocumentTextHelper.BibliographyHeadings.Any(heading =>
                string.Equals(
                    normalizedLine,
                    DocumentTextHelper.NormalizeForSearch(heading),
                    StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsPageNumberLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            return Regex.IsMatch(line.Trim(), @"^\d{1,4}$");
        }

        private static void CheckNumbering(
            List<DocumentAutoCheckIssueModel> result,
            List<BibliographyRecord> records,
            int bibliographyPage)
        {
            var duplicateNumbers = records
                .GroupBy(x => x.Number)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .OrderBy(x => x)
                .ToList();

            if (duplicateNumbers.Any())
            {
                result.Add(CheckerIssue.Create(
                    "Список источников",
                    $"В списке источников повторяются номера записей: {string.Join(", ", duplicateNumbers.Take(10))}.",
                    bibliographyPage));
            }

            var numbers = records
                .Select(x => x.Number)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            if (numbers.Count == 0)
                return;

            if (numbers.First() != 1)
            {
                result.Add(CheckerIssue.Create(
                    "Список источников",
                    $"Нумерация списка источников начинается с номера {numbers.First()}, хотя должна начинаться с 1.",
                    bibliographyPage));
                return;
            }

            for (var expected = 1; expected <= numbers.Last(); expected++)
            {
                if (!numbers.Contains(expected))
                {
                    result.Add(CheckerIssue.Create(
                        "Список источников",
                        $"В списке источников пропущен номер {expected}. Проверьте последовательность нумерации.",
                        bibliographyPage));
                    return;
                }
            }
        }

        private static void CheckReferencesToSources(
            List<DocumentAutoCheckIssueModel> result,
            IReadOnlyList<DocumentPageTextModel> pages,
            List<BibliographyRecord> records,
            int bibliographyPage)
        {
            var existingNumbers = records
                .Select(x => x.Number)
                .ToHashSet();

            if (existingNumbers.Count == 0)
                return;

            var maxSourceNumber = existingNumbers.Max();

            foreach (var page in pages.Where(x => x.PageNumber < bibliographyPage))
            {
                var textWithoutContents = RemoveContentsLikeLines(page.Text);
                var matches = Regex.Matches(textWithoutContents, @"\[(\d{1,3})\]");

                foreach (Match match in matches)
                {
                    if (!int.TryParse(match.Groups[1].Value, out var number))
                        continue;

                    if (number <= 0 || number > Math.Max(maxSourceNumber + 20, 300))
                        continue;

                    if (!existingNumbers.Contains(number))
                    {
                        result.Add(CheckerIssue.Create(
                            "Ссылки на источники",
                            $"В тексте есть ссылка на источник [{number}], но записи с таким номером нет в списке источников.",
                            page.PageNumber));
                        return;
                    }
                }
            }
        }

        private static string RemoveContentsLikeLines(string text)
        {
            var lines = DocumentTextHelper.GetLines(text)
                .Where(line =>
                {
                    var normalized = DocumentTextHelper.NormalizeForSearch(line);

                    if (DocumentTextHelper.ContentsHeadings.Any(x =>
                            string.Equals(normalized, DocumentTextHelper.NormalizeForSearch(x), StringComparison.OrdinalIgnoreCase)))
                    {
                        return false;
                    }

                    if (Regex.IsMatch(normalized, @"\.{2,}\s*\d{1,4}$"))
                        return false;

                    return true;
                });

            return string.Join(Environment.NewLine, lines);
        }

        private static void CheckYears(
            List<DocumentAutoCheckIssueModel> result,
            List<BibliographyRecord> records,
            int bibliographyPage)
        {
            if (records.Count < 10)
                return;

            var recordsWithoutYear = records
                .Where(x => !Regex.IsMatch(x.Text, @"\b(19|20)\d{2}\b"))
                .ToList();

            if (recordsWithoutYear.Count > records.Count * 0.7)
            {
                result.Add(CheckerIssue.Create(
                    "Список источников",
                    "У большинства источников не найден год издания. Проверьте полноту библиографического описания.",
                    bibliographyPage));
            }
        }

        private class BibliographyRecord
        {
            public int Number { get; set; }
            public string Text { get; set; } = string.Empty;
            public int PageNumber { get; set; }
        }
    }
}