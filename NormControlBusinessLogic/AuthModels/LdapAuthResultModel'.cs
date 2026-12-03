namespace NormControlBusinessLogic.AuthModels
{
    public class LdapAuthResultModel
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public LdapUserInfoModel? UserInfo { get; set; }
    }
}
