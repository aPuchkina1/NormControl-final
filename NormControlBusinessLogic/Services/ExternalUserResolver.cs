using NormControlBusinessLogic.AuthModels;
using NormControlBusinessLogic.Interfaces;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.Services
{
    public class ExternalUserResolver : IExternalUserResolver
    {
        private readonly IUserLogic _userLogic;

        public ExternalUserResolver(IUserLogic userLogic)
        {
            _userLogic = userLogic;
        }

        public UserViewModel? ResolveUser(UlstuUserInfoModel externalUser)
        {
            throw new NotImplementedException();
        }

        public bool HasAccess(UlstuUserInfoModel externalUser)
        {
            throw new NotImplementedException();
        }
    }
}