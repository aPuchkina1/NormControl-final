using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class MailAccountLogic : IMailAccountLogic
    {
        private readonly IMailAccountStorage _storage;

        public MailAccountLogic(IMailAccountStorage storage)
        {
            _storage = storage;
        }

        public List<MailAccountViewModel> ReadList(MailAccountSearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public MailAccountViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public MailAccountFullViewModel? ReadFullElement(int id)
        {
            return _storage.GetFullElement(id);
        }

        public int Create(MailAccountBindingModel model)
        {
            return _storage.Insert(model);
        }

        public void Update(MailAccountBindingModel model)
        {
            _storage.Update(model);
        }

        public void Delete(int id)
        {
            _storage.Delete(id);
        }

        public void Enable(int id)
        {
            SetEnabled(id, true);
        }

        public void Disable(int id)
        {
            SetEnabled(id, false);
        }

        private void SetEnabled(int id, bool isEnabled)
        {
            var acc = _storage.GetElement(id);
            if (acc is null)
                throw new InvalidOperationException("MailAccount not found");

            _storage.Update(new MailAccountBindingModel
            {
                Id = acc.Id,
                EmailAddress = acc.EmailAddress,
                AppPasswordEnc = string.Empty,
                IsEnabled = isEnabled,
                MailProviderId = acc.MailProviderId
            });
        }
    }
}
