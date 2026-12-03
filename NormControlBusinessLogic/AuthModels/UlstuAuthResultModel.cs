namespace NormControlBusinessLogic.AuthModels
{
    public class UlstuAuthResultModel
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;

        public UlstuUserInfoModel? UserInfo { get; set; }
    }
}