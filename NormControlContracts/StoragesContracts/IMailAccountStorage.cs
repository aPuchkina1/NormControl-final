using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IMailAccountStorage
    {
        List<MailAccountViewModel> GetFullList();
        List<MailAccountViewModel> GetFilteredList(MailAccountSearchModel model);
        MailAccountViewModel? GetElement(int id);
        MailAccountFullViewModel? GetFullElement(int id);

        int Insert(MailAccountBindingModel model);
        void Update(MailAccountBindingModel model);
        void Delete(int id);
    }
}
