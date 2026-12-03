namespace NormControlBusinessLogic.AutoCheckModels
{
    public class DocumentAutoCheckResultModel
    {
        public int PagesCount { get; set; }
        public List<DocumentAutoCheckIssueModel> Issues { get; set; } = new();

        public bool HasIssues => Issues.Count > 0;
    }
}