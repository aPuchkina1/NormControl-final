using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    internal static class DocumentTextHelper
    {
        public static readonly string[] ContentsHeadings =
        {
            "СОДЕРЖАНИЕ",
            "ОГЛАВЛЕНИЕ"
        };

        public static readonly string[] AnnotationHeadings =
        {
            "АННОТАЦИЯ",
            "РЕФЕРАТ"
        };

        public static readonly string[] TermsHeadings =
        {
            "ПЕРЕЧЕНЬ УСЛОВНЫХ ОБОЗНАЧЕНИЙ",
            "ПЕРЕЧЕНЬ УСЛОВНЫХ ОБОЗНАЧЕНИЙ И СОКРАЩЕНИЙ",
            "ПЕРЕЧЕНЬ СОКРАЩЕНИЙ",
            "ОБОЗНАЧЕНИЯ И СОКРАЩЕНИЯ",
            "СПИСОК СОКРАЩЕНИЙ"
        };

        public static readonly string[] IntroductionHeadings =
        {
            "ВВЕДЕНИЕ"
        };

        public static readonly string[] ConclusionHeadings =
        {
            "ЗАКЛЮЧЕНИЕ"
        };

        public static readonly string[] BibliographyHeadings =
        {
            "СПИСОК ИСПОЛЬЗОВАННЫХ ИСТОЧНИКОВ",
            "СПИСОК ИСПОЛЬЗОВАННОЙ ЛИТЕРАТУРЫ",
            "СПИСОК ИСПОЛЬЗУЕМЫХ ИСТОЧНИКОВ",
            "СПИСОК ЛИТЕРАТУРЫ",
            "БИБЛИОГРАФИЧЕСКИЙ СПИСОК",
            "БИБЛИОГРАФИЧЕСКИЙ СПИСОК ЛИТЕРАТУРЫ",
            "БИБЛИОГРАФИЯ"
        };

        public static readonly string[] ApplicationHeadings =
        {
            "ПРИЛОЖЕНИЕ",
            "ПРИЛОЖЕНИЯ"
        };

        public static DocumentAnalysisContext AnalyzeDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var safePages = pages ?? Array.Empty<DocumentPageTextModel>();
            var lastPageNumber = safePages.Count == 0 ? 0 : safePages.Max(x => x.PageNumber);

            var contentsPage = FindContentsPage(safePages);
            var contentsEndPage = FindContentsEndPage(safePages, contentsPage);

            var searchStart = contentsPage.HasValue
                ? contentsPage.Value + 1
                : 1;

            var introductionPage = FindPageByAnyHeading(
                safePages,
                IntroductionHeadings,
                searchStart);

            var conclusionPage = FindPageByAnyHeading(
                safePages,
                ConclusionHeadings,
                introductionPage ?? searchStart);

            var bibliographyPage = FindBibliographyPage(
                safePages,
                conclusionPage ?? introductionPage ?? searchStart);

            var applicationStartPage = FindApplicationStartPage(
                safePages,
                bibliographyPage ?? conclusionPage ?? introductionPage ?? searchStart);

            var mainPartStartPage = introductionPage
                ?? (contentsEndPage.HasValue ? contentsEndPage.Value + 1 : searchStart);

            var mainPartEndPage = lastPageNumber;

            if (bibliographyPage.HasValue)
                mainPartEndPage = bibliographyPage.Value - 1;
            else if (applicationStartPage.HasValue)
                mainPartEndPage = applicationStartPage.Value - 1;

            if (mainPartEndPage < mainPartStartPage)
                mainPartEndPage = mainPartStartPage;

            return new DocumentAnalysisContext
            {
                Pages = safePages,
                ContentsPage = contentsPage,
                ContentsEndPage = contentsEndPage,
                IntroductionPage = introductionPage,
                ConclusionPage = conclusionPage,
                BibliographyPage = bibliographyPage,
                ApplicationStartPage = applicationStartPage,
                MainPartStartPage = mainPartStartPage,
                MainPartEndPage = mainPartEndPage
            };
        }

        public static string BuildFullText(IReadOnlyList<DocumentPageTextModel> pages)
        {
            return string.Join(Environment.NewLine, pages.Select(x => x.Text));
        }

        public static List<string> GetLines(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<string>();

            return text
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(NormalizeSpaces)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();
        }

        public static string NormalizeSpaces(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var result = value
                .Replace('\u00A0', ' ')
                .Replace('\u00AD', '-')
                .Replace('\u2011', '-')
                .Replace('–', '-')
                .Replace('—', '-')
                .Replace('ё', 'е')
                .Replace('Ё', 'Е');

            result = Regex.Replace(result, @"[ \t]+", " ");

            return result.Trim();
        }

        public static string NormalizeForSearch(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var result = NormalizeSpaces(value);
            result = Regex.Replace(result, @"\s+", " ");

            return result.ToUpperInvariant();
        }

        public static bool ContainsNormalized(string text, string value)
        {
            var normalizedText = NormalizeForSearch(text);
            var normalizedValue = NormalizeForSearch(value);

            return normalizedText.Contains(normalizedValue);
        }

        public static bool ContainsHeading(string text, string heading)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(heading))
                return false;

            var normalizedHeading = NormalizeForSearch(heading);

            return GetLines(text)
                .Select(NormalizeForSearch)
                .Any(line => IsHeadingLine(line, normalizedHeading));
        }

        public static int? FindPageByHeading(
            IReadOnlyList<DocumentPageTextModel> pages,
            string heading,
            int minPageNumber = 1)
        {
            return FindPageByAnyHeading(pages, new[] { heading }, minPageNumber);
        }

        public static int? FindPageByAnyHeading(
            IReadOnlyList<DocumentPageTextModel> pages,
            IReadOnlyList<string> headings,
            int minPageNumber = 1)
        {
            foreach (var page in pages.Where(x => x.PageNumber >= minPageNumber))
            {
                if (headings.Any(heading => ContainsHeading(page.Text, heading)))
                    return page.PageNumber;
            }

            return null;
        }

        public static int? FindContentsPage(IReadOnlyList<DocumentPageTextModel> pages)
        {
            return FindPageByAnyHeading(pages, ContentsHeadings);
        }

        public static int? FindContentsEndPage(
            IReadOnlyList<DocumentPageTextModel> pages,
            int? contentsPage)
        {
            if (!contentsPage.HasValue)
                return null;

            var lastPageNumber = pages.Count == 0 ? contentsPage.Value : pages.Max(x => x.PageNumber);

            var nextSectionPage = FindPageByAnyHeading(
                pages,
                TermsHeadings
                    .Concat(IntroductionHeadings)
                    .ToArray(),
                contentsPage.Value + 1);

            if (nextSectionPage.HasValue)
                return Math.Max(contentsPage.Value, nextSectionPage.Value - 1);

            return Math.Min(contentsPage.Value + 3, lastPageNumber);
        }

        public static int? FindBibliographyPage(
            IReadOnlyList<DocumentPageTextModel> pages,
            int minPageNumber = 1)
        {
            return FindPageByAnyHeading(pages, BibliographyHeadings, minPageNumber);
        }

        public static int? FindApplicationStartPage(
            IReadOnlyList<DocumentPageTextModel> pages,
            int minPageNumber = 1)
        {
            foreach (var page in pages.Where(x => x.PageNumber >= minPageNumber))
            {
                var lines = GetLines(page.Text)
                    .Select(NormalizeForSearch)
                    .ToList();

                if (lines.Any(IsApplicationHeadingLine))
                    return page.PageNumber;
            }

            return null;
        }

        public static bool IsApplicationHeadingLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalizedLine = NormalizeForSearch(line);

            return Regex.IsMatch(
                normalizedLine,
                @"^ПРИЛОЖЕНИ(Е|Я)(\s+[А-ЯA-Z0-9]+)?(\.|\s|$)",
                RegexOptions.IgnoreCase);
        }

        public static bool TryExtractTopLevelHeadingNumber(string line, out int number)
        {
            number = 0;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalizedLine = NormalizeForSearch(line);

            var sectionMatch = Regex.Match(
                normalizedLine,
                @"^РАЗДЕЛ\s+(\d{1,2})(\.|\s|$)",
                RegexOptions.IgnoreCase);

            if (sectionMatch.Success && int.TryParse(sectionMatch.Groups[1].Value, out number))
                return true;

            var numberMatch = Regex.Match(
                normalizedLine,
                @"^(\d{1,2})(\.|\s+)[А-ЯA-Z]",
                RegexOptions.IgnoreCase);

            if (!numberMatch.Success)
                return false;

            return int.TryParse(numberMatch.Groups[1].Value, out number);
        }

        public static bool TryExtractSecondLevelHeadingNumber(
            string line,
            out int firstLevelNumber,
            out int secondLevelNumber)
        {
            firstLevelNumber = 0;
            secondLevelNumber = 0;

            if (string.IsNullOrWhiteSpace(line))
                return false;

            var normalizedLine = NormalizeForSearch(line);

            var match = Regex.Match(
                normalizedLine,
                @"^(\d{1,2})\.(\d{1,2})(\.|\s+)[А-ЯA-Z]",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return false;

            return int.TryParse(match.Groups[1].Value, out firstLevelNumber)
                   && int.TryParse(match.Groups[2].Value, out secondLevelNumber);
        }

        public static IReadOnlyList<DocumentPageTextModel> GetPagesRange(
            IReadOnlyList<DocumentPageTextModel> pages,
            int startPage,
            int endPage)
        {
            return pages
                .Where(x => x.PageNumber >= startPage && x.PageNumber <= endPage)
                .OrderBy(x => x.PageNumber)
                .ToList();
        }

        public static string ExtractPageRangeText(
            IReadOnlyList<DocumentPageTextModel> pages,
            int startPage,
            int pagesCount)
        {
            var endPage = startPage + Math.Max(1, pagesCount) - 1;

            return string.Join(Environment.NewLine, pages
                .Where(x => x.PageNumber >= startPage && x.PageNumber <= endPage)
                .Select(x => x.Text));
        }

        public static string ToDisplayHeading(string heading)
        {
            if (string.IsNullOrWhiteSpace(heading))
                return string.Empty;

            var words = heading
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(x =>
                {
                    var lower = x.ToLowerInvariant();
                    return char.ToUpperInvariant(lower[0]) + lower[1..];
                });

            return string.Join(" ", words);
        }

        private static bool IsHeadingLine(string normalizedLine, string normalizedHeading)
        {
            if (string.IsNullOrWhiteSpace(normalizedLine) || string.IsNullOrWhiteSpace(normalizedHeading))
                return false;

            var escapedHeading = Regex.Escape(normalizedHeading);
            var lineWithoutPageNumber = RemoveTrailingPageNumber(normalizedLine);

            if (Regex.IsMatch(lineWithoutPageNumber, $@"^{escapedHeading}$", RegexOptions.IgnoreCase))
                return true;

            if (Regex.IsMatch(lineWithoutPageNumber, $@"^{escapedHeading}(\.|\:)?$", RegexOptions.IgnoreCase))
                return true;

            return false;
        }

        private static string RemoveTrailingPageNumber(string normalizedLine)
        {
            var result = Regex.Replace(normalizedLine, @"\.{2,}\s*\d{1,4}$", string.Empty);
            result = Regex.Replace(result, @"\s{2,}\d{1,4}$", string.Empty);

            return result.Trim();
        }
    }

    internal class DocumentAnalysisContext
    {
        public IReadOnlyList<DocumentPageTextModel> Pages { get; set; } = Array.Empty<DocumentPageTextModel>();

        public int? ContentsPage { get; set; }
        public int? ContentsEndPage { get; set; }

        public int? IntroductionPage { get; set; }
        public int? ConclusionPage { get; set; }
        public int? BibliographyPage { get; set; }
        public int? ApplicationStartPage { get; set; }

        public int MainPartStartPage { get; set; } = 1;
        public int MainPartEndPage { get; set; } = 1;

        public IReadOnlyList<DocumentPageTextModel> MainPartPages =>
            DocumentTextHelper.GetPagesRange(Pages, MainPartStartPage, MainPartEndPage);

        public IReadOnlyList<DocumentPageTextModel> PagesBeforeApplications
        {
            get
            {
                if (!ApplicationStartPage.HasValue)
                    return Pages;

                return Pages
                    .Where(x => x.PageNumber < ApplicationStartPage.Value)
                    .OrderBy(x => x.PageNumber)
                    .ToList();
            }
        }
    }
}