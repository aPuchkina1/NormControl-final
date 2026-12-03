namespace NormControlBusinessLogic.Checkers
{
    public class DocumentPageTextModel
    {
        public int PageNumber { get; set; }

        public int PageIndex
        {
            get => PageNumber;
            set => PageNumber = value;
        }

        public string Text { get; set; } = string.Empty;
    }
}