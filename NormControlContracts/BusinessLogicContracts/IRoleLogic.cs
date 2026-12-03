using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IRoleLogic
    {
        List<RoleViewModel> ReadList();
        RoleViewModel? ReadElement(int id);
        RoleViewModel? ReadElementByName(string name);
    }
}