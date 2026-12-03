using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Interfaces;

namespace NormControlBusinessLogic.Checkers
{
    public class DocumentStructureChecker : IDocumentStructureChecker
    {
        private const int RecommendedMinPagesCount = 20;

        public List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages)
        {
            var result = new List<DocumentAutoCheckIssueModel>();

            if (pages == null || pages.Count == 0 || pages.All(x => string.IsNullOrWhiteSpace(x.Text)))
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "Не удалось извлечь текст из PDF-файла. Возможно, документ является сканом без распознанного текста."));
                return result;
            }

            var context = DocumentTextHelper.AnalyzeDocument(pages);

            CheckPagesCount(result, pages);
            CheckRequiredSections(result, context);
            CheckSectionPositions(result, context);

            return result;
        }

        private static void CheckPagesCount(
            List<DocumentAutoCheckIssueModel> result,
            IReadOnlyList<DocumentPageTextModel> pages)
        {
            if (pages.Count < RecommendedMinPagesCount)
            {
                result.Add(CheckerIssue.Create(
                    "Объём документа",
                    $"Объём документа составляет {pages.Count} стр. Это меньше рекомендуемого объёма пояснительной записки. Проверьте полноту работы."));
            }
        }

        private static void CheckRequiredSections(
            List<DocumentAutoCheckIssueModel> result,
            DocumentAnalysisContext context)
        {
            if (!context.IntroductionPage.HasValue)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "В документе не найден обязательный раздел «Введение». Проверьте, что заголовок раздела оформлен отдельной строкой."));
            }

            if (!context.ConclusionPage.HasValue)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "В документе не найден обязательный раздел «Заключение». Проверьте, что заголовок раздела оформлен отдельной строкой."));
            }

            var bibliographyCandidatePage = FindBibliographyCandidatePage(context);

            if (!bibliographyCandidatePage.HasValue)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "В документе не найден раздел со списком использованных источников."));
            }
        }

        private static void CheckSectionPositions(
            List<DocumentAutoCheckIssueModel> result,
            DocumentAnalysisContext context)
        {
            if (context.ContentsPage.HasValue &&
                context.IntroductionPage.HasValue &&
                context.ContentsPage.Value > context.IntroductionPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "Раздел «Содержание» расположен после введения. Проверьте порядок разделов пояснительной записки.",
                    context.ContentsPage));
            }

            if (context.IntroductionPage.HasValue &&
                context.ConclusionPage.HasValue &&
                context.IntroductionPage.Value > context.ConclusionPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "Раздел «Введение» расположен после заключения. Проверьте порядок разделов пояснительной записки.",
                    context.IntroductionPage));
            }

            var bibliographyCandidatePage = FindBibliographyCandidatePage(context);

            if (bibliographyCandidatePage.HasValue &&
                context.IntroductionPage.HasValue &&
                bibliographyCandidatePage.Value < context.IntroductionPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "Список использованных источников расположен до введения. Проверьте порядок разделов пояснительной записки.",
                    bibliographyCandidatePage));
                return;
            }

            if (bibliographyCandidatePage.HasValue &&
                context.ConclusionPage.HasValue &&
                bibliographyCandidatePage.Value < context.ConclusionPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "Список использованных источников расположен до раздела «Заключение». Проверьте порядок разделов пояснительной записки.",
                    bibliographyCandidatePage));
                return;
            }

            if (bibliographyCandidatePage.HasValue &&
                context.ApplicationStartPage.HasValue &&
                bibliographyCandidatePage.Value > context.ApplicationStartPage.Value)
            {
                result.Add(CheckerIssue.Create(
                    "Структура документа",
                    "Список использованных источников расположен после приложений. Проверьте порядок разделов пояснительной записки.",
                    bibliographyCandidatePage));
            }
        }

        private static int? FindBibliographyCandidatePage(DocumentAnalysisContext context)
        {
            var minPage = context.ContentsEndPage.HasValue
                ? context.ContentsEndPage.Value + 1
                : context.ContentsPage.HasValue
                    ? context.ContentsPage.Value + 1
                    : 1;

            return DocumentTextHelper.FindBibliographyPage(context.Pages, minPage);
        }
    }
}