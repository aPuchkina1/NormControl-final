namespace NormControlBusinessLogic.Configs
{
    public class LdapAuthOptions
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 389;
        public bool UseSsl { get; set; } = false;

        public string ServiceDn { get; set; } = string.Empty;
        public string ServicePassword { get; set; } = string.Empty;

        public string BaseDn { get; set; } = string.Empty;

        public string UserSearchFilter { get; set; } = "(uid={0})";

        public string LoginAttribute { get; set; } = "uid";
        public string MailAttribute { get; set; } = "mail";
        public string FullNameAttribute { get; set; } = "cn";

        public int TimeoutSeconds { get; set; } = 10;
    }
}