using NormControlBusinessLogic.MailModels;

namespace NormControlBusinessLogic.Interfaces
{
    public interface IMailImportService
    {
        List<ImportedMailMessageModel> LoadMessages(int userId);
    }
}
