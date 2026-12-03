using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IMailProviderStorage
    {
        List<MailProviderViewModel> GetFullList();
        MailProviderViewModel? GetElement(int id);
    }
}
