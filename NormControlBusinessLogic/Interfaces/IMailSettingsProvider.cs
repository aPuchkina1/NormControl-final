using NormControlBusinessLogic.MailModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IMailSettingsProvider
    {
        MailConnectionSettingsModel GetActiveSettings(int userId);
    }
}
