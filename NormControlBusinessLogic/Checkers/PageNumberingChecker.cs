using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Interfaces;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    public class PageNumberingChecker : IPageNumberingChecker
    {
        public List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var result = new List<DocumentAutoCheckIssueModel>();

            if (pages == null || pages.Count == 0)
                return result;

            var context = DocumentTextHelper.AnalyzeDocument(pages);
            var maxPageNumber = pages.Max(x => x.PageNumber);

            var pageNumbers = pages
                .Select(x => new PageNumberInfo
                {
                    PageIndex = x.PageNumber,
                    VisibleNumber = ExtractVisiblePageNumber(x, maxPageNumber)
                })
                .OrderBy(x => x.PageIndex)
                .ToList();

            var visibleNumbers = pageNumbers
                .Where(x => x.VisibleNumber.HasValue)
                .ToList();

            if (visibleNumbers.Count == 0)
            {
                result.Add(CheckerIssue.Create(
                    "Нумерация страниц",
                    "На страницах документа не удалось надежно определить видимые номера страниц. Проверьте наличие сквозной нумерации вручную."));
                return result;
            }

            CheckMissingNumbers(result, context, pageNumbers, visibleNumbers);
            CheckDuplicateNumbers(result, visibleNumbers);
            CheckNumberSequence(result, visibleNumbers);
            CheckFirstVisibleNumber(result, visibleNumbers);

            return result;
        }

        private static void CheckMissingNumbers(
            List<DocumentAutoCheckIssueModel> result,
            DocumentAnalysisContext context,
            List<PageNumberInfo> pageNumbers,
            List<PageNumberInfo> visibleNumbers)
        {
            var firstVisiblePage = visibleNumbers.First().PageIndex;

            var missingAfterStart = pageNumbers
                .Where(x => x.PageIndex > firstVisiblePage && !x.VisibleNumber.HasValue)
                .Select(x => x.PageIndex)
                .ToList();

            if (!missingAfterStart.Any())
                return;

            var missingInMainPart = missingAfterStart
                .Where(x => x >= context.MainPartStartPage && x <= context.MainPartEndPage)
                .ToList();

            if (missingInMainPart.Any())
            {
                result.Add(CheckerIssue.Create(
                    "Нумерация страниц",
                    $"В основной части документа не удалось определить номер страницы. Проверьте страницы: {string.Join(", ", missingInMainPart.Take(10))}.",
                    missingInMainPart.First()));
                return;
            }

            if (missingAfterStart.Count >= 3)
            {
                result.Add(CheckerIssue.Create(
                    "Нумерация страниц",
                    $"На нескольких страницах после начала нумерации не удалось определить номер. Проверьте страницы: {string.Join(", ", missingAfterStart.Take(10))}.",
                    missingAfterStart.First()));
            }
        }

        private static void CheckDuplicateNumbers(
            List<DocumentAutoCheckIssueModel> result,
            List<PageNumberInfo> visibleNumbers)
        {
            var duplicate = visibleNumbers
                .GroupBy(x => x.VisibleNumber!.Value)
                .FirstOrDefault(x => x.Count() > 1);

            if (duplicate == null)
                return;

            var firstPage = duplicate.First().PageIndex;

            result.Add(CheckerIssue.Create(
                "Нумерация страниц",
                $"Обнаружено повторение номера страницы {duplicate.Key}. Проверьте сквозную нумерацию.",
                firstPage));
        }

        private static void CheckNumberSequence(
            List<DocumentAutoCheckIssueModel> result,
            List<PageNumberInfo> visibleNumbers)
        {
            if (visibleNumbers.Count < 2)
                return;

            for (var i = 1; i < visibleNumbers.Count; i++)
            {
                var previous = visibleNumbers[i - 1];
                var current = visibleNumbers[i];

                var pageIndexDiff = current.PageIndex - previous.PageIndex;
                var expectedNumber = previous.VisibleNumber!.Value + pageIndexDiff;

                if (current.VisibleNumber!.Value != expectedNumber)
                {
                    result.Add(CheckerIssue.Create(
                        "Нумерация страниц",
                        $"Нарушена последовательность номеров страниц: после номера {previous.VisibleNumber} ожидался номер {expectedNumber}, но найден номер {current.VisibleNumber}.",
                        current.PageIndex));
                    return;
                }
            }
        }

        private static void CheckFirstVisibleNumber(
            List<DocumentAutoCheckIssueModel> result,
            List<PageNumberInfo> visibleNumbers)
        {
            var first = visibleNumbers.First();

            if (first.PageIndex > 6)
            {
                result.Add(CheckerIssue.Create(
                    "Нумерация страниц",
                    $"Первый видимый номер страницы найден только на странице {first.PageIndex}. Проверьте начало нумерации документа.",
                    first.PageIndex));
                return;
            }

            if (first.VisibleNumber <= 0)
            {
                result.Add(CheckerIssue.Create(
                    "Нумерация страниц",
                    "Номер первой пронумерованной страницы должен быть положительным числом.",
                    first.PageIndex));
                return;
            }

            if (Math.Abs(first.VisibleNumber!.Value - first.PageIndex) > 2)
            {
                result.Add(CheckerIssue.Create(
                    "Нумерация страниц",
                    $"Первый обнаруженный номер страницы — {first.VisibleNumber}, при этом это страница PDF №{first.PageIndex}. Проверьте, что нумерация страниц является сквозной.",
                    first.PageIndex));
            }
        }

        private static int? ExtractVisiblePageNumber(DocumentPageTextModel page, int maxPageNumber)
        {
            if (string.IsNullOrWhiteSpace(page.Text))
                return null;

            var lines = DocumentTextHelper.GetLines(page.Text);

            if (lines.Count == 0)
                return null;

            var candidates = new List<PageNumberCandidate>();

            for (var i = 0; i < Math.Min(8, lines.Count); i++)
            {
                if (TryParsePageNumberLine(lines[i], maxPageNumber, out var number))
                {
                    candidates.Add(new PageNumberCandidate
                    {
                        Number = number,
                        DistanceFromEdge = i,
                        IsCloseToPhysicalPage = Math.Abs(number - page.PageNumber) <= 3
                    });
                }
            }

            var bottomStart = Math.Max(0, lines.Count - 10);

            for (var i = bottomStart; i < lines.Count; i++)
            {
                if (TryParsePageNumberLine(lines[i], maxPageNumber, out var number))
                {
                    candidates.Add(new PageNumberCandidate
                    {
                        Number = number,
                        DistanceFromEdge = lines.Count - 1 - i,
                        IsCloseToPhysicalPage = Math.Abs(number - page.PageNumber) <= 3
                    });
                }
            }

            if (!candidates.Any())
                return null;

            return candidates
                .OrderByDescending(x => x.IsCloseToPhysicalPage)
                .ThenBy(x => x.DistanceFromEdge)
                .Select(x => x.Number)
                .First();
        }

        private static bool TryParsePageNumberLine(string line, int maxPageNumber, out int number)
        {
            number = 0;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalized = DocumentTextHelper.NormalizeSpaces(line);

            var match = Regex.Match(
                normalized,
                @"^\s*-?\s*(\d{1,3})\s*-?\s*$",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            if (!int.TryParse(match.Groups[1].Value, out number))
                return false;

            if (number <= 0)
                return false;

            if (number > maxPageNumber + 10)
                return false;

            return true;
        }

        private class PageNumberInfo
        {
            public int PageIndex { get; set; }
            public int? VisibleNumber { get; set; }
        }

        private class PageNumberCandidate
        {
            public int Number { get; set; }
            public int DistanceFromEdge { get; set; }
            public bool IsCloseToPhysicalPage { get; set; }
        }
    }
}