using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Interfaces;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    public class LogicalSequenceChecker : ILogicalSequenceChecker
    {
        public List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var result = new List<DocumentAutoCheckIssueModel>();

            if (pages == null || pages.Count == 0)
                return result;

            var context = DocumentTextHelper.AnalyzeDocument(pages);

            CheckRequiredSectionsOrder(result, context);
            CheckTopLevelHeadingSequence(result, context);
            CheckSecondLevelHeadingSequence(result, context);

            return result;
        }

        private static void CheckRequiredSectionsOrder(
            List<DocumentAutoCheckIssueModel> result,
            DocumentAnalysisContext context)
        {
            var firstMainHeading = ExtractTopLevelHeadings(context).FirstOrDefault();

            if (context.IntroductionPage.HasValue &&
                firstMainHeading != null &&
                context.IntroductionPage.Value > firstMainHeading.PageNumber)
            {
                result.Add(CheckerIssue.Create(
                    "Логическая последовательность",
                    "Раздел «Введение» расположен после первого основного раздела. Проверьте порядок разделов пояснительной записки.",
                    context.IntroductionPage));
            }

            if (context.IntroductionPage.HasValue &&
                context.ConclusionPage.HasValue &&
                context.IntroductionPage.Value > context.ConclusionPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Логическая последовательность",
                    "Раздел «Введение» расположен после раздела «Заключение». Проверьте порядок разделов.",
                    context.IntroductionPage));
            }

            if (context.ConclusionPage.HasValue &&
                context.BibliographyPage.HasValue &&
                context.ConclusionPage.Value > context.BibliographyPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Логическая последовательность",
                    "Раздел «Заключение» расположен после списка использованных источников. Проверьте порядок разделов.",
                    context.ConclusionPage));
            }

            if (context.BibliographyPage.HasValue &&
                context.ApplicationStartPage.HasValue &&
                context.BibliographyPage.Value > context.ApplicationStartPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Логическая последовательность",
                    "Список использованных источников расположен после приложений. Проверьте порядок разделов.",
                    context.BibliographyPage));
            }
        }

        private static void CheckTopLevelHeadingSequence(
            List<DocumentAutoCheckIssueModel> result,
            DocumentAnalysisContext context)
        {
            var headings = ExtractTopLevelHeadings(context);

            if (headings.Count == 0)
                return;

            var uniqueInDocumentOrder = new List<TopLevelHeading>();
            var seenNumbers = new HashSet<int>();

            foreach (var heading in headings)
            {
                if (seenNumbers.Add(heading.Number))
                    uniqueInDocumentOrder.Add(heading);
            }

            if (uniqueInDocumentOrder.Count <= 1)
                return;

            if (uniqueInDocumentOrder.First().Number != 1)
            {
                result.Add(CheckerIssue.Create(
                    "Логическая последовательность",
                    $"Первый основной раздел имеет номер {uniqueInDocumentOrder.First().Number}. Нумерация основных разделов должна начинаться с 1.",
                    uniqueInDocumentOrder.First().PageNumber));
                return;
            }

            for (var i = 1; i < uniqueInDocumentOrder.Count; i++)
            {
                var previous = uniqueInDocumentOrder[i - 1];
                var current = uniqueInDocumentOrder[i];
                var expectedNumber = previous.Number + 1;

                if (current.Number != expectedNumber)
                {
                    result.Add(CheckerIssue.Create(
                        "Логическая последовательность",
                        $"Нарушена последовательность основных разделов: после раздела {previous.Number} ожидался раздел {expectedNumber}, но найден раздел {current.Number}.",
                        current.PageNumber));
                    return;
                }
            }
        }

        private static void CheckSecondLevelHeadingSequence(
            List<DocumentAutoCheckIssueModel> result,
            DocumentAnalysisContext context)
        {
            var secondLevelHeadings = ExtractSecondLevelHeadings(context);

            if (secondLevelHeadings.Count == 0)
                return;

            foreach (var group in secondLevelHeadings.GroupBy(x => x.ParentNumber))
            {
                var uniqueInDocumentOrder = new List<SecondLevelHeading>();
                var seenChildNumbers = new HashSet<int>();

                foreach (var heading in group)
                {
                    if (seenChildNumbers.Add(heading.ChildNumber))
                        uniqueInDocumentOrder.Add(heading);
                }

                if (uniqueInDocumentOrder.Count <= 1)
                    continue;

                if (uniqueInDocumentOrder.First().ChildNumber != 1)
                {
                    result.Add(CheckerIssue.Create(
                        "Логическая последовательность",
                        $"Подразделы раздела {group.Key} начинаются с номера {group.Key}.{uniqueInDocumentOrder.First().ChildNumber}. Нумерация подразделов должна начинаться с {group.Key}.1.",
                        uniqueInDocumentOrder.First().PageNumber));
                    return;
                }

                for (var i = 1; i < uniqueInDocumentOrder.Count; i++)
                {
                    var previous = uniqueInDocumentOrder[i - 1];
                    var current = uniqueInDocumentOrder[i];
                    var expectedChildNumber = previous.ChildNumber + 1;

                    if (current.ChildNumber != expectedChildNumber)
                    {
                        result.Add(CheckerIssue.Create(
                            "Логическая последовательность",
                            $"Нарушена последовательность подразделов: после {group.Key}.{previous.ChildNumber} ожидался подраздел {group.Key}.{expectedChildNumber}, но найден {group.Key}.{current.ChildNumber}.",
                            current.PageNumber));
                        return;
                    }
                }
            }
        }

        private static List<TopLevelHeading> ExtractTopLevelHeadings(DocumentAnalysisContext context)
        {
            var result = new List<TopLevelHeading>();

            foreach (var page in context.MainPartPages)
            {
                foreach (var line in DocumentTextHelper.GetLines(page.Text))
                {
                    if (!TryExtractTopLevelHeading(line, out var number))
                        continue;

                    result.Add(new TopLevelHeading
                    {
                        Number = number,
                        PageNumber = page.PageNumber
                    });
                }
            }

            return result;
        }

        private static List<SecondLevelHeading> ExtractSecondLevelHeadings(DocumentAnalysisContext context)
        {
            var result = new List<SecondLevelHeading>();

            foreach (var page in context.MainPartPages)
            {
                foreach (var line in DocumentTextHelper.GetLines(page.Text))
                {
                    if (!TryExtractSecondLevelHeading(line, out var parentNumber, out var childNumber))
                        continue;

                    result.Add(new SecondLevelHeading
                    {
                        ParentNumber = parentNumber,
                        ChildNumber = childNumber,
                        PageNumber = page.PageNumber
                    });
                }
            }

            return result;
        }

        private static bool TryExtractTopLevelHeading(string line, out int number)
        {
            number = 0;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalizedLine = DocumentTextHelper.NormalizeForSearch(line);

            if (ShouldSkipLine(line))
                return false;

            var sectionMatch = Regex.Match(
                normalizedLine,
                @"^РАЗДЕЛ\s+(\d{1,2})(\.|\s|$)",
                RegexOptions.IgnoreCase);

            if (sectionMatch.Success &&
                int.TryParse(sectionMatch.Groups[1].Value, out number))
            {
                return number > 0 && number <= 20;
            }

            var numberMatch = Regex.Match(
                line.Trim(),
                @"^(\d{1,2})(?:\.)?\s+[А-ЯA-ZЁ][А-ЯA-ZЁа-яa-zё0-9\s,.;:()""«»\-–—]+$",
                RegexOptions.IgnoreCase);

            if (!numberMatch.Success)
                return false;

            if (!int.TryParse(numberMatch.Groups[1].Value, out number))
                return false;

            return number > 0 && number <= 20;
        }

        private static bool TryExtractSecondLevelHeading(
            string line,
            out int parentNumber,
            out int childNumber)
        {
            parentNumber = 0;
            childNumber = 0;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            if (ShouldSkipLine(line))
                return false;

            var trimmed = DocumentTextHelper.NormalizeSpaces(line);

            var match = Regex.Match(
                trimmed,
                @"^(\d{1,2})\.(\d{1,2})(?:\.)?\s+(.{4,})$",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            if (!int.TryParse(match.Groups[1].Value, out parentNumber))
                return false;

            if (!int.TryParse(match.Groups[2].Value, out childNumber))
                return false;

            var title = match.Groups[3].Value.Trim();

            if (parentNumber <= 0 || parentNumber > 20)
                return false;

            if (childNumber <= 0 || childNumber > 50)
                return false;

            if (Regex.IsMatch(title, @"^\d{1,4}$"))
                return false;

            if (!Regex.IsMatch(title, @"[А-Яа-яA-Za-zЁё]"))
                return false;

            return true;
        }

        private static bool ShouldSkipLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return true;

            var normalized = DocumentTextHelper.NormalizeForSearch(line);
            var trimmed = line.Trim();

            if (trimmed.Length < 5 || trimmed.Length > 180)
                return true;

            if (Regex.IsMatch(trimmed, @"^\d{1,4}$"))
                return true;

            if (Regex.IsMatch(normalized, @"\.{2,}\s*\d{1,4}$"))
                return true;

            if (Regex.IsMatch(normalized, @"\b\d{1,2}\.\d{1,2}\.\d{2,4}\b"))
                return true;

            if (Regex.IsMatch(normalized, @"\b\d{2}\.\d{2}\.\d{2}\s*[-–—]\s*\d{2}\.\d{2}\.\d{2}\b"))
                return true;

            if (normalized.Contains("HTTP://") || normalized.Contains("HTTPS://") || normalized.Contains("WWW."))
                return true;

            if (normalized.Contains("РИСУНОК ") || normalized.Contains("ТАБЛИЦА "))
                return true;

            if (DocumentTextHelper.ContentsHeadings.Any(x =>
                    string.Equals(normalized, DocumentTextHelper.NormalizeForSearch(x), StringComparison.OrdinalIgnoreCase)))
                return true;

            if (DocumentTextHelper.BibliographyHeadings.Any(x =>
                    string.Equals(normalized, DocumentTextHelper.NormalizeForSearch(x), StringComparison.OrdinalIgnoreCase)))
                return true;

            if (DocumentTextHelper.IntroductionHeadings.Any(x =>
                    string.Equals(normalized, DocumentTextHelper.NormalizeForSearch(x), StringComparison.OrdinalIgnoreCase)))
                return true;

            if (DocumentTextHelper.ConclusionHeadings.Any(x =>
                    string.Equals(normalized, DocumentTextHelper.NormalizeForSearch(x), StringComparison.OrdinalIgnoreCase)))
                return true;

            if (DocumentTextHelper.IsApplicationHeadingLine(normalized))
                return true;

            return false;
        }

        private class TopLevelHeading
        {
            public int Number { get; set; }
            public int PageNumber { get; set; }
        }

        private class SecondLevelHeading
        {
            public int ParentNumber { get; set; }
            public int ChildNumber { get; set; }
            public int PageNumber { get; set; }
        }
    }
}