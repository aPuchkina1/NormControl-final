namespace NormControlBusinessLogic.Configs
{
    public class UlstuAuthOptions
    {
        public string AuthorityUrl { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string CallbackPath { get; set; } = string.Empty;
        public string LogoutCallbackPath { get; set; } = string.Empty;
    }
}