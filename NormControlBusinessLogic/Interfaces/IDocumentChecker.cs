using NormControlBusinessLogic.AutoCheckModels;
using NormControlBusinessLogic.Checkers;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IDocumentChecker
    {
        List<DocumentAutoCheckIssueModel> CheckDocument(IReadOnlyList<DocumentPageTextModel> pages);
    }
}