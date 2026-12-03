using Microsoft.Extensions.Options;
using NormControlBusinessLogic.AuthModels;
using NormControlBusinessLogic.Configs;
using NormControlBusinessLogic.Interfaces;
using Novell.Directory.Ldap;
using System.Text;

namespace NormControlBusinessLogic.Services
{
    public class LdapAuthService : ILdapAuthService
    {
        private readonly LdapAuthOptions _options;

        public LdapAuthService(IOptions<LdapAuthOptions> options)
        {
            _options = options.Value;
        }

        public LdapAuthResultModel Authenticate(string login, string password)
        {
            return AuthenticateAsync(login, password).GetAwaiter().GetResult();
        }

        private async Task<LdapAuthResultModel> AuthenticateAsync(string login, string password)
        {
            var normalizedLogin = NormalizeLogin(login);

            if (string.IsNullOrWhiteSpace(normalizedLogin))
                return Fail("Введите логин.");

            if (string.IsNullOrWhiteSpace(password))
                return Fail("Введите пароль.");

            if (string.IsNullOrWhiteSpace(_options.Host) ||
                string.IsNullOrWhiteSpace(_options.ServiceDn) ||
                string.IsNullOrWhiteSpace(_options.ServicePassword) ||
                string.IsNullOrWhiteSpace(_options.BaseDn))
            {
                return Fail("LDAP не настроен в конфигурации приложения.");
            }

            try
            {
                using var serviceConnection = await CreateConnectionAsync();

                await serviceConnection.BindAsync(
                    _options.ServiceDn,
                    _options.ServicePassword);

                var userEntry = await FindUserAsync(serviceConnection, normalizedLogin);

                if (userEntry == null)
                    return Fail("Пользователь не найден в LDAP.");

                var userDn = userEntry.Dn;

                if (string.IsNullOrWhiteSpace(userDn))
                    return Fail("LDAP не вернул DN пользователя.");

                using var userConnection = await CreateConnectionAsync();

                await userConnection.BindAsync(userDn, password);

                var ldapLogin = GetAttributeValue(userEntry, _options.LoginAttribute);
                var ldapEmail = GetAttributeValue(userEntry, _options.MailAttribute);
                var ldapFullName = GetAttributeValue(userEntry, _options.FullNameAttribute);

                return new LdapAuthResultModel
                {
                    IsSuccess = true,
                    Message = "LDAP-аутентификация выполнена успешно.",
                    UserInfo = new LdapUserInfoModel
                    {
                        Login = string.IsNullOrWhiteSpace(ldapLogin)
                            ? normalizedLogin
                            : ldapLogin.Trim(),
                        DistinguishedName = userDn,
                        Email = ldapEmail,
                        FullName = ldapFullName
                    }
                };
            }
            catch (LdapException ex) when (IsInvalidCredentials(ex))
            {
                return Fail("Неверный логин или пароль.");
            }
            catch (LdapException ex)
            {
                return Fail($"Ошибка LDAP: {ex.Message}");
            }
            catch (Exception ex)
            {
                return Fail($"Ошибка подключения к LDAP: {ex.Message}");
            }
        }

        private async Task<LdapConnection> CreateConnectionAsync()
        {
            var connection = new LdapConnection
            {
                SecureSocketLayer = _options.UseSsl
            };

            await connection.ConnectAsync(_options.Host, _options.Port);

            return connection;
        }

        private async Task<LdapEntry?> FindUserAsync(LdapConnection connection, string login)
        {
            var escapedLogin = EscapeLdapFilterValue(login);
            var filter = string.Format(_options.UserSearchFilter, escapedLogin);

            var attributes = new[]
            {
                _options.LoginAttribute,
                _options.MailAttribute,
                _options.FullNameAttribute
            }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

            var searchResults = await connection.SearchAsync(
                _options.BaseDn,
                LdapConnection.ScopeSub,
                filter,
                attributes,
                false);

            var entries = new List<LdapEntry>();

            await foreach (var entry in searchResults)
            {
                entries.Add(entry);
            }

            if (entries.Count == 0)
                return null;

            if (entries.Count > 1)
                throw new InvalidOperationException("В LDAP найдено несколько пользователей с таким логином.");

            return entries[0];
        }

        private static string NormalizeLogin(string login)
        {
            if (string.IsNullOrWhiteSpace(login))
                return string.Empty;

            var value = login.Trim();

            if (value.Contains('@'))
                value = value.Split('@')[0];

            return value;
        }

        private static string GetAttributeValue(LdapEntry entry, string attributeName)
        {
            if (string.IsNullOrWhiteSpace(attributeName))
                return string.Empty;

            try
            {
                var stringValue = entry.GetStringValueOrDefault(attributeName);

                if (!string.IsNullOrWhiteSpace(stringValue))
                    return stringValue;
            }
            catch
            {
            }

            try
            {
                var bytes = entry.GetBytesValueOrDefault(attributeName);
                return bytes == null ? string.Empty : Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string EscapeLdapFilterValue(string value)
        {
            var result = new StringBuilder();

            foreach (var ch in value)
            {
                result.Append(ch switch
                {
                    '\\' => "\\5c",
                    '*' => "\\2a",
                    '(' => "\\28",
                    ')' => "\\29",
                    '\0' => "\\00",
                    _ => ch.ToString()
                });
            }

            return result.ToString();
        }

        private static bool IsInvalidCredentials(LdapException ex)
        {
            return ex.ResultCode == LdapException.InvalidCredentials ||
                   ex.Message.Contains("invalid credentials", StringComparison.OrdinalIgnoreCase);
        }

        private static LdapAuthResultModel Fail(string message)
        {
            return new LdapAuthResultModel
            {
                IsSuccess = false,
                Message = message
            };
        }
    }
}