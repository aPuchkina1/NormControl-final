using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Checkers;
using NormControlBusinessLogic.Interfaces;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.Services
{
    public class DocumentAutoCheckService : IDocumentAutoCheckService
    {
        private readonly ITableOfContentsChecker _tableOfContentsChecker;
        private readonly IBibliographyChecker _bibliographyChecker;
        private readonly IDocumentStructureChecker _documentStructureChecker;
        private readonly ITableAndFigureNumberingChecker _tableAndFigureNumberingChecker;
        private readonly ILogicalSequenceChecker _logicalSequenceChecker;
        private readonly IPageNumberingChecker _pageNumberingChecker;

        public DocumentAutoCheckService(
            ITableOfContentsChecker tableOfContentsChecker,
            IBibliographyChecker bibliographyChecker,
            IDocumentStructureChecker documentStructureChecker,
            ITableAndFigureNumberingChecker tableAndFigureNumberingChecker,
            ILogicalSequenceChecker logicalSequenceChecker,
            IPageNumberingChecker pageNumberingChecker)
        {
            _tableOfContentsChecker = tableOfContentsChecker;
            _bibliographyChecker = bibliographyChecker;
            _documentStructureChecker = documentStructureChecker;
            _tableAndFigureNumberingChecker = tableAndFigureNumberingChecker;
            _logicalSequenceChecker = logicalSequenceChecker;
            _pageNumberingChecker = pageNumberingChecker;
        }

        public DocumentAutoCheckResultModel Check(string pdfPath)
        {
            if (string.IsNullOrWhiteSpace(pdfPath))
                throw new InvalidOperationException("Не указан путь к PDF-файлу.");

            if (!File.Exists(pdfPath))
                throw new InvalidOperationException("PDF-файл не найден.");

            var pages = ExtractPages(pdfPath);

            var result = new DocumentAutoCheckResultModel
            {
                PagesCount = pages.Count
            };

            RunChecker(result, pages, _documentStructureChecker, "Структура документа");
            RunChecker(result, pages, _tableOfContentsChecker, "Содержание");
            RunChecker(result, pages, _bibliographyChecker, "Список источников");
            RunChecker(result, pages, _tableAndFigureNumberingChecker, "Таблицы и рисунки");
            RunChecker(result, pages, _logicalSequenceChecker, "Логическая последовательность");
            RunChecker(result, pages, _pageNumberingChecker, "Нумерация страниц");

            return result;
        }

        private static void RunChecker(
            DocumentAutoCheckResultModel result,
            IReadOnlyList<DocumentPageTextModel> pages,
            IDocumentChecker checker,
            string defaultCategory)
        {
            try
            {
                var issues = checker.CheckDocument(pages);

                foreach (var issue in issues)
                {
                    AddIssue(
                        result,
                        issue.Text,
                        issue.PageNumber,
                        string.IsNullOrWhiteSpace(issue.Category)
                            ? defaultCategory
                            : issue.Category);
                }
            }
            catch
            {
                AddIssue(
                    result,
                    $"Не удалось выполнить правило автопроверки «{defaultCategory}». Проверьте PDF-файл вручную.",
                    null,
                    defaultCategory);
            }
        }

        private static List<DocumentPageTextModel> ExtractPages(string pdfPath)
        {
            var result = new List<DocumentPageTextModel>();

            using var reader = new PdfReader(pdfPath);
            using var document = new PdfDocument(reader);

            for (var pageNumber = 1; pageNumber <= document.GetNumberOfPages(); pageNumber++)
            {
                var text = PdfTextExtractor.GetTextFromPage(document.GetPage(pageNumber)) ?? string.Empty;

                result.Add(new DocumentPageTextModel
                {
                    PageNumber = pageNumber,
                    Text = NormalizeText(text)
                });
            }

            return result;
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

        private static void AddIssue(
            DocumentAutoCheckResultModel result,
            string text,
            int? pageNumber,
            string category)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            var normalizedText = text.Trim();
            var normalizedCategory = string.IsNullOrWhiteSpace(category)
                ? "Общее"
                : category.Trim();

            if (result.Issues.Any(x =>
                    string.Equals(x.Text, normalizedText, StringComparison.OrdinalIgnoreCase) &&
                    x.PageNumber == pageNumber &&
                    string.Equals(x.Category, normalizedCategory, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            result.Issues.Add(new DocumentAutoCheckIssueModel
            {
                Text = normalizedText,
                PageNumber = pageNumber,
                Category = normalizedCategory
            });
        }
    }
}