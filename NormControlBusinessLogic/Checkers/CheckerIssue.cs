using NormControlBusinessLogic.AutoCheckModels;

namespace NormControlBusinessLogic.Checkers
{
    internal static class CheckerIssue
    {
        public static DocumentAutoCheckIssueModel Create(
            string category,
            string text,
            int? pageNumber = null)
        {
            return new DocumentAutoCheckIssueModel
            {
                Category = string.IsNullOrWhiteSpace(category) ? "Общее" : category.Trim(),
                Text = text?.Trim() ?? string.Empty,
                PageNumber = pageNumber
            };
        }
    }
}