using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IUserLogic
    {
        List<UserViewModel> ReadList(UserSearchModel? model);
        UserViewModel? ReadElement(int id);
        UserViewModel? ReadElementByLogin(string login);

        void Create(UserBindingModel model);
        void Update(UserBindingModel model);
        void Delete(int id);

        void Enable(int id);
        void Disable(int id);
        bool IsLastActiveAdmin(int userId);
    }
}
