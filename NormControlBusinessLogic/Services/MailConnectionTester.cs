using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;
using NormControlBusinessLogic.Interfaces;
using NormControlBusinessLogic.MailModels;
using System.Net.Sockets;

namespace NormControlBusinessLogic.Services
{
    public class MailConnectionTester : IMailConnectionTester
    {
        public MailConnectionCheckResult CheckConnection(
            string email,
            string password,
            string imapHost,
            int imapPort,
            string imapSecurity,
            string smtpHost,
            int smtpPort,
            string smtpSecurity)
        {
            try
            {
                using var imapClient = new ImapClient();
                imapClient.CheckCertificateRevocation = false;
                imapClient.Connect(imapHost, imapPort, GetSecureSocketOptions(imapSecurity));
                imapClient.Authenticate(email, password);
                imapClient.Disconnect(true);

                return new MailConnectionCheckResult
                {
                    IsSuccess = true,
                    Message = "Подключение к почте успешно выполнено."
                };
            }
            catch (MailKit.Security.AuthenticationException)
            {
                return Fail(
                    "Не удалось выполнить вход в почту. Проверьте адрес электронной почты и пароль. " +
                    "Для Gmail, Яндекс.Почты и Mail.ru обычно требуется пароль приложения."
                );
            }
            catch (ServiceNotAuthenticatedException)
            {
                return Fail(
                    "Почтовый сервер отклонил вход. Проверьте адрес почты и пароль. " +
                    "Если используется Gmail, Яндекс.Почта или Mail.ru, убедитесь, что введен именно пароль приложения."
                );
            }
            catch (CommandException)
            {
                return Fail(
                    "Почтовый сервер отклонил команду входа. Проверьте правильность настроек подключения и учетных данных."
                );
            }
            catch (SocketException)
            {
                return Fail(
                    "Не удалось установить соединение с почтовым сервером. Проверьте интернет-подключение, доступность почтового сервиса и правильность его настроек."
                );
            }
            catch (SslHandshakeException)
            {
                return Fail(
                    "Ошибка защищенного соединения SSL/TLS. Проверьте настройки безопасности почтового сервиса, доступность сервера и попробуйте повторить позже."
                );
            }
            catch (TimeoutException)
            {
                return Fail(
                    "Превышено время ожидания ответа от почтового сервера. Проверьте интернет-соединение и попробуйте снова."
                );
            }
            catch (ServiceNotConnectedException)
            {
                return Fail(
                    "Не удалось подключиться к почтовому серверу. Проверьте адрес сервера, порт и тип защиты соединения."
                );
            }
            catch (Exception ex)
            {
                var message = ex.Message ?? string.Empty;

                if (message.Contains("authentication failed", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("invalid credentials", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("login failed", StringComparison.OrdinalIgnoreCase))
                {
                    return Fail(
                        "Неверный логин или пароль. Проверьте введенные данные. Для Gmail, Яндекс.Почты и Mail.ru используйте пароль приложения."
                    );
                }

                if (message.Contains("secure connection", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("ssl", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("tls", StringComparison.OrdinalIgnoreCase))
                {
                    return Fail(
                        "Ошибка SSL/TLS при подключении к почте. Проверьте настройки безопасности соединения и попробуйте позже."
                    );
                }

                if (message.Contains("unavailable", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("temporarily", StringComparison.OrdinalIgnoreCase))
                {
                    return Fail(
                        "Почтовый сервис временно недоступен. Попробуйте повторить подключение позже."
                    );
                }

                return Fail($"Не удалось проверить подключение к почте: {ex.Message}");
            }
        }

        private static MailConnectionCheckResult Fail(string message)
        {
            return new MailConnectionCheckResult
            {
                IsSuccess = false,
                Message = message
            };
        }

        private static SecureSocketOptions GetSecureSocketOptions(string? security)
        {
            return security?.Trim().ToLower() switch
            {
                "ssl" => SecureSocketOptions.SslOnConnect,
                "sslonconnect" => SecureSocketOptions.SslOnConnect,
                "starttls" => SecureSocketOptions.StartTls,
                "starttlswhenavailable" => SecureSocketOptions.StartTlsWhenAvailable,
                "auto" => SecureSocketOptions.Auto,
                _ => SecureSocketOptions.SslOnConnect
            };
        }
    }
}