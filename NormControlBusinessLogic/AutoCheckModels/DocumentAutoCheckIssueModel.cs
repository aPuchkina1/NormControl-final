namespace NormControlBusinessLogic.AutoCheckModels
{
    public class DocumentAutoCheckIssueModel
    {
        public string Text { get; set; } = string.Empty;
        public int? PageNumber { get; set; }
        public string Category { get; set; } = string.Empty;
    }
}