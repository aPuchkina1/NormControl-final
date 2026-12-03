namespace NormControlBusinessLogic.AuthModels
{
    public class LdapUserInfoModel
    {
        public string Login { get; set; } = string.Empty;
        public string DistinguishedName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }
}