using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;

namespace NormControlBusinessLogic.Checkers
{
    public static class PdfDocumentTextReader
    {
        public static List<DocumentPageTextModel> ReadPages(string filePath)
        {
            var result = new List<DocumentPageTextModel>();

            using var reader = new PdfReader(filePath);
            using var pdfDocument = new PdfDocument(reader);

            for (var pageIndex = 1; pageIndex <= pdfDocument.GetNumberOfPages(); pageIndex++)
            {
                var text = PdfTextExtractor.GetTextFromPage(
                    pdfDocument.GetPage(pageIndex),
                    new SimpleTextExtractionStrategy());

                result.Add(new DocumentPageTextModel
                {
                    PageIndex = pageIndex,
                    Text = text ?? string.Empty
                });
            }

            return result;
        }
    }
}