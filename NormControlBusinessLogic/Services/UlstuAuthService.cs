using NormControlBusinessLogic.AuthModels;
using NormControlBusinessLogic.Interfaces;

namespace NormControlBusinessLogic.Services
{
    public class UlstuAuthService : IUlstuAuthService
    {
        public string BuildLoginUrl()
        {
            throw new NotImplementedException();
        }

        public UlstuAuthResultModel HandleCallback(string code, string? state)
        {
            throw new NotImplementedException();
        }

        public void Logout()
        {
            throw new NotImplementedException();
        }
    }
}