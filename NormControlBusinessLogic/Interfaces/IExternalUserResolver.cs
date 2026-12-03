using NormControlContracts.ViewModels;
using NormControlBusinessLogic.AuthModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IExternalUserResolver
    {
        UserViewModel? ResolveUser(UlstuUserInfoModel externalUser);
        bool HasAccess(UlstuUserInfoModel externalUser);
    }
}
