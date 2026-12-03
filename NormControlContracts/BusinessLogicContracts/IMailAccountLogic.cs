using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IMailAccountLogic
    {
        List<MailAccountViewModel> ReadList(MailAccountSearchModel? model);
        MailAccountViewModel? ReadElement(int id);
        MailAccountFullViewModel? ReadFullElement(int id);

        int Create(MailAccountBindingModel model);
        void Update(MailAccountBindingModel model);
        void Delete(int id);

        void Enable(int id);
        void Disable(int id);
    }
}
