using NormControlBusinessLogic.AuthModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface ILdapAuthService
    {
        LdapAuthResultModel Authenticate(string login, string password);
    }
}