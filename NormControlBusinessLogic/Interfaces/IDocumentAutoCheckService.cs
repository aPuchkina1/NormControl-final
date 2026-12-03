using NormControlBusinessLogic.AutoCheckModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IDocumentAutoCheckService
    {
        DocumentAutoCheckResultModel Check(string pdfPath);
    }
}