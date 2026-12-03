using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class RoleLogic : IRoleLogic
    {
        private readonly IRoleStorage _storage;

        public RoleLogic(IRoleStorage storage)
        {
            _storage = storage;
        }

        public List<RoleViewModel> ReadList()
        {
            return _storage.GetFullList();
        }

        public RoleViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public RoleViewModel? ReadElementByName(string name)
        {
            return _storage.GetElementByName(name);
        }
    }
}