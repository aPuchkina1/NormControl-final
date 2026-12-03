using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IUserStorage
    {
        List<UserViewModel> GetFullList();
        List<UserViewModel> GetFilteredList(UserSearchModel model);
        UserViewModel? GetElement(int id);
        UserViewModel? GetElementByLogin(string login);
        int GetActiveUsersCountByRole(int roleId);

        void Insert(UserBindingModel model);
        void Update(UserBindingModel model);
        void Delete(int id);
    }
}
