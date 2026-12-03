using NormControlBusinessLogic.Interfaces;
using NormControlBusinessLogic.MailModels;
using NormControlContracts.BusinessLogicContracts;

namespace NormControlBusinessLogic.Services
{
    public class MailSettingsProvider : IMailSettingsProvider
    {
        private readonly IMailAccountLogic _mailAccountLogic;
        private readonly IMailProviderLogic _mailProviderLogic;
        private readonly IUserLogic _userLogic;

        public MailSettingsProvider(
            IMailAccountLogic mailAccountLogic,
            IMailProviderLogic mailProviderLogic,
            IUserLogic userLogic)
        {
            _mailAccountLogic = mailAccountLogic;
            _mailProviderLogic = mailProviderLogic;
            _userLogic = userLogic;
        }

        public MailConnectionSettingsModel GetActiveSettings(int userId)
        {
            if (userId <= 0)
                throw new InvalidOperationException("Не удалось определить текущего пользователя.");

            var user = _userLogic.ReadElement(userId);
            if (user == null)
                throw new InvalidOperationException("Пользователь не найден.");

            if (!user.MailAccountId.HasValue)
                throw new InvalidOperationException("Для текущего пользователя не настроен почтовый ящик.");

            var account = _mailAccountLogic.ReadElement(user.MailAccountId.Value);
            if (account == null)
                throw new InvalidOperationException("Почтовый ящик текущего пользователя не найден.");

            if (!account.IsEnabled)
                throw new InvalidOperationException("Почтовый ящик текущего пользователя не подключен.");

            var fullAccount = _mailAccountLogic.ReadFullElement(account.Id);
            if (fullAccount == null)
                throw new InvalidOperationException("Не удалось загрузить данные почтового ящика текущего пользователя.");

            var provider = _mailProviderLogic.ReadElement(account.MailProviderId);
            if (provider == null)
                throw new InvalidOperationException("Не найден почтовый сервис для ящика текущего пользователя.");

            return new MailConnectionSettingsModel
            {
                EmailAddress = fullAccount.EmailAddress,
                Password = fullAccount.AppPasswordEnc,
                ImapHost = provider.ImapHost,
                ImapPort = provider.ImapPort,
                ImapSecurity = provider.ImapSecurity,
                SmtpHost = provider.SmtpHost,
                SmtpPort = provider.SmtpPort,
                SmtpSecurity = provider.SmtpSecurity
            };
        }
    }
}
