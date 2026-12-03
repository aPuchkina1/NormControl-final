using NormControlBusinessLogic.MailModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IMailConnectionTester
    {
        MailConnectionCheckResult CheckConnection(
            string email,
            string password,
            string imapHost,
            int imapPort,
            string imapSecurity,
            string smtpHost,
            int smtpPort,
            string smtpSecurity);
    }
}
