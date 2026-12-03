using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IRoleStorage
    {
        List<RoleViewModel> GetFullList();
        RoleViewModel? GetElement(int id);
        RoleViewModel? GetElementByName(string name);
    }
}
