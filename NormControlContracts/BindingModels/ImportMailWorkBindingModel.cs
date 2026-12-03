namespace NormControlContracts.BindingModels
{
    public class ImportMailWorkBindingModel
    {
        public string StudentFullName { get; set; } = string.Empty;
        public string StudentGroup { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;
        public string PdfPath { get; set; } = string.Empty;
        public int Year { get; set; }
    }
}
