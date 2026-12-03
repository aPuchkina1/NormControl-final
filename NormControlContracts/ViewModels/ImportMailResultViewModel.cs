namespace NormControlContracts.ViewModels
{
    public class ImportMailResultViewModel
    {
        public int ProcessedMessagesCount { get; set; }
        public int ImportedFilesCount { get; set; }
        public int SkippedMessagesCount { get; set; }
        public int SkippedFilesCount { get; set; }

        public List<string> Messages { get; set; } = new();
    }
}
