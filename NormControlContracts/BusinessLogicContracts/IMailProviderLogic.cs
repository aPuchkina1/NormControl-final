using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IMailProviderLogic
    {
        List<MailProviderViewModel> ReadList();
        MailProviderViewModel? ReadElement(int id);
    }
}
