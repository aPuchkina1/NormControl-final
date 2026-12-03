using NormControlBusinessLogic.AuthModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IUlstuAuthService
    {
        string BuildLoginUrl();
        UlstuAuthResultModel HandleCallback(string code, string? state);
        void Logout();
    }
}
