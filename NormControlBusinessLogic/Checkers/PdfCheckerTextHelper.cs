using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Checkers
{
    internal static class PdfCheckerTextHelper
    {
        public static List<PdfCheckerPageText> ExtractPages(PdfReader reader)
        {
            var result = new List<PdfCheckerPageText>();

            using var document = new PdfDocument(reader);

            for (var pageNumber = 1; pageNumber <= document.GetNumberOfPages(); pageNumber++)
            {
                var text = PdfTextExtractor.GetTextFromPage(document.GetPage(pageNumber)) ?? string.Empty;

                result.Add(new PdfCheckerPageText
                {
                    PageNumber = pageNumber,
                    Text = NormalizeText(text)
                });
            }

            return result;
        }

        public static string BuildFullText(List<PdfCheckerPageText> pages)
        {
            return string.Join(Environment.NewLine, pages.Select(x => x.Text));
        }

        public static bool ContainsHeading(string text, string heading)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var escapedHeading = Regex.Escape(heading);
            var pattern = $@"(^|\n)\s*{escapedHeading}\s*(\n|$)";

            return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase);
        }

        public static int? FindPageByHeading(List<PdfCheckerPageText> pages, string heading)
        {
            foreach (var page in pages)
            {
                if (ContainsHeading(page.Text, heading))
                    return page.PageNumber;
            }

            return null;
        }

        private static string NormalizeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var normalized = text.Replace('\u00A0', ' ');
            normalized = Regex.Replace(normalized, @"[ \t]+", " ");
            normalized = Regex.Replace(normalized, @"\r\n|\r", "\n");

            return normalized.Trim();
        }
    }

    internal class PdfCheckerPageText
    {
        public int PageNumber { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}