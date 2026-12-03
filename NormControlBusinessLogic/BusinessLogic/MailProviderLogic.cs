using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class MailProviderLogic : IMailProviderLogic
    {
        private readonly IMailProviderStorage _storage;

        public MailProviderLogic(IMailProviderStorage storage)
        {
            _storage = storage;
        }

        public List<MailProviderViewModel> ReadList()
        {
            return _storage.GetFullList();
        }

        public MailProviderViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }
    }
}
