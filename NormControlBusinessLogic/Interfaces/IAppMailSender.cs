namespace NormControlBusinessLogic.Interfaces
{
    public interface IAppMailSender
    {
        void SendMessage(string toEmail, string subject, string body, int userId);
    }
}
