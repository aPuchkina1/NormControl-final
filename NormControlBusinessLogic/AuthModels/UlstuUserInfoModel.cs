namespace NormControlBusinessLogic.AuthModels
{
    public class UlstuUserInfoModel
    {
        public string Login { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;

        public string? ExternalId { get; set; }
        public string? Department { get; set; }
    }
}