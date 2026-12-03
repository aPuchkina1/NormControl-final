namespace NormControlContracts.BindingModels
{
    public class WorkBindingModel
    {
        public int? Id { get; set; }

        public int StudentId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
