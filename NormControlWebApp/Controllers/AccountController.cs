using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using NormControlBusinessLogic.Interfaces;
using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlWebApp.Models;

namespace NormControlWebApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly IMailAccountLogic _mailAccountLogic;
        private readonly IMailProviderLogic _mailProviderLogic;
        private readonly IMailConnectionTester _mailConnectionTester;
        private readonly ILdapAuthService _ldapAuthService;
        private readonly IUserLogic _userLogic;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public AccountController(
            IMailAccountLogic mailAccountLogic,
            IMailProviderLogic mailProviderLogic,
            IMailConnectionTester mailConnectionTester,
            ILdapAuthService ldapAuthService,
            IUserLogic userLogic,
            IConfiguration configuration, IWebHostEnvironment environment)
        {
            _mailAccountLogic = mailAccountLogic;
            _mailProviderLogic = mailProviderLogic;
            _mailConnectionTester = mailConnectionTester;
            _ldapAuthService = ldapAuthService;
            _userLogic = userLogic;
            _configuration = configuration;
            _environment = environment;
        }

        public IActionResult Index()
        {
            if (!GetCurrentUserId().HasValue)
                return RedirectToAction(nameof(Login));

            return View();
        }

        public IActionResult Login()
        {
            return View();
        }

        public IActionResult LoginUlstu()
        {
            TempData["Message"] = "Вход через портал ULSTU пока не настроен. Используйте обычный вход.";
            return RedirectToAction(nameof(Login));
        }

        public IActionResult UlstuCallback(string code, string? state)
        {
            TempData["Message"] = "Вход через портал ULSTU пока не настроен. Используйте обычный вход.";
            return RedirectToAction(nameof(Login));
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string login, string password)
        {
            try
            {
                var useDevelopmentLogin = _environment.IsDevelopment()
                    && _configuration.GetValue<bool>("Auth:UseDevelopmentLogin");

                string resolvedLogin;

                if (useDevelopmentLogin)
                {
                    resolvedLogin = NormalizeLogin(login);
                    var demoLogin = _configuration["Auth:DevelopmentLogin"];
                    var demoPassword = _configuration["Auth:DevelopmentPassword"];

                    if (string.IsNullOrWhiteSpace(demoLogin) || string.IsNullOrWhiteSpace(demoPassword)
                        || !string.Equals(resolvedLogin, demoLogin, StringComparison.OrdinalIgnoreCase)
                        || !CryptographicOperations.FixedTimeEquals(
                            Encoding.UTF8.GetBytes(password ?? string.Empty), Encoding.UTF8.GetBytes(demoPassword)))
                    {
                        ViewBag.ErrorMessage = "Неверный логин или пароль.";
                        ViewBag.Login = login;
                        return View();
                    }
                }
                else
                {
                    var authResult = _ldapAuthService.Authenticate(login, password);

                    if (!authResult.IsSuccess || authResult.UserInfo == null)
                    {
                        ViewBag.ErrorMessage = GetUserFriendlyLoginError(authResult.Message);
                        ViewBag.Login = login;
                        return View();
                    }

                    resolvedLogin = NormalizeLogin(authResult.UserInfo.Login);
                }

                var user = _userLogic.ReadElementByLogin(resolvedLogin);
                if (user == null)
                {
                    ViewBag.ErrorMessage = useDevelopmentLogin
                        ? "Для этого пользователя доступ ещё не открыт."
                        : "Для этого пользователя доступ ещё не открыт. Обратитесь к администратору.";

                    ViewBag.Login = login;
                    return View();
                }

                if (!user.IsActive)
                {
                    ViewBag.ErrorMessage = "Доступ для этого пользователя отключён. Обратитесь к администратору.";
                    ViewBag.Login = login;
                    return View();
                }

                HttpContext.Session.SetString("UserId", user.Id.ToString());
                HttpContext.Session.SetString("UserLogin", user.Login);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserRole", NormalizeRoleName(user.RoleName));

                return RedirectToAction("Index", "Home");
            }
            catch
            {
                ViewBag.ErrorMessage = "Не удалось выполнить вход. Попробуйте ещё раз или обратитесь к администратору.";
                ViewBag.Login = login;
                return View();
            }
        }

        private static string GetUserFriendlyLoginError(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return "Не удалось выполнить вход. Проверьте логин и пароль.";

            if (message.Contains("Неверный логин или пароль", StringComparison.OrdinalIgnoreCase))
                return "Неверный логин или пароль.";

            if (message.Contains("Введите логин", StringComparison.OrdinalIgnoreCase))
                return "Введите логин.";

            if (message.Contains("Введите пароль", StringComparison.OrdinalIgnoreCase))
                return "Введите пароль.";

            if (message.Contains("Пользователь не найден", StringComparison.OrdinalIgnoreCase))
                return "Пользователь с таким логином не найден.";

            if (message.Contains("LDAP не настроен", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("Ошибка LDAP", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("Ошибка подключения", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("не вернул DN", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("найдено несколько пользователей", StringComparison.OrdinalIgnoreCase))
            {
                return "Вход временно недоступен. Попробуйте позже или обратитесь к администратору.";
            }

            return "Не удалось выполнить вход. Проверьте логин и пароль.";
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public IActionResult MailSettings()
        {
            var currentUser = GetCurrentUser();
            if (currentUser == null)
                return RedirectToAction(nameof(Login));

            var providers = _mailProviderLogic.ReadList()
                .OrderBy(x => x.Name)
                .ToList();

            var currentAccount = currentUser.MailAccountId.HasValue
                ? _mailAccountLogic.ReadElement(currentUser.MailAccountId.Value)
                : null;

            var model = new MailSettingsViewModel
            {
                Id = currentAccount?.Id,
                MailProviderId = currentAccount?.MailProviderId,
                EmailAddress = currentAccount?.EmailAddress ?? string.Empty,
                AppPassword = string.Empty,
                IsEnabled = currentAccount?.IsEnabled ?? true,
                Providers = providers
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MailSettings(MailSettingsViewModel model)
        {
            var currentUser = GetCurrentUser();
            if (currentUser == null)
                return RedirectToAction(nameof(Login));

            try
            {
                model.Providers = _mailProviderLogic.ReadList()
                    .OrderBy(x => x.Name)
                    .ToList();

                if (!ModelState.IsValid)
                    return View(model);

                var provider = _mailProviderLogic.ReadElement(model.MailProviderId!.Value);
                if (provider == null)
                    throw new InvalidOperationException("Почтовый сервис не найден.");

                var normalizedEmail = NormalizeEmail(model.EmailAddress);
                if (string.IsNullOrWhiteSpace(normalizedEmail))
                    throw new InvalidOperationException("Введите адрес почтового ящика.");

                DeleteUnusedMailAccountIfExists(normalizedEmail, currentUser.Id);

                var existingAccount = currentUser.MailAccountId.HasValue
                    ? _mailAccountLogic.ReadFullElement(currentUser.MailAccountId.Value)
                    : null;

                var accountWithSameEmail = FindMailAccountByEmail(normalizedEmail);
                if (accountWithSameEmail != null &&
                    (!existingAccount?.Id.Equals(accountWithSameEmail.Id) ?? true))
                {
                    var owner = FindMailAccountOwner(accountWithSameEmail.Id);

                    if (owner != null && owner.Id != currentUser.Id)
                        throw new InvalidOperationException("Этот почтовый ящик уже привязан к другому пользователю.");

                    existingAccount = _mailAccountLogic.ReadFullElement(accountWithSameEmail.Id);
                }

                var normalizedPassword = NormalizePassword(model.AppPassword);
                var passwordForConnection = !string.IsNullOrWhiteSpace(normalizedPassword)
                    ? normalizedPassword
                    : existingAccount?.AppPasswordEnc ?? string.Empty;

                if (string.IsNullOrWhiteSpace(passwordForConnection))
                    throw new InvalidOperationException("Введите пароль от почтового ящика.");

                var checkResult = _mailConnectionTester.CheckConnection(
                    normalizedEmail,
                    passwordForConnection,
                    provider.ImapHost,
                    provider.ImapPort,
                    provider.ImapSecurity,
                    provider.SmtpHost,
                    provider.SmtpPort,
                    provider.SmtpSecurity);

                var isEnabled = checkResult.IsSuccess;
                var message = checkResult.IsSuccess
                    ? "Настройки почтового ящика сохранены. Подключение к почте успешно проверено."
                    : $"Настройки сохранены, но подключение к почте не прошло проверку: {checkResult.Message}";

                int mailAccountId;

                if (existingAccount == null)
                {
                    mailAccountId = _mailAccountLogic.Create(new MailAccountBindingModel
                    {
                        EmailAddress = normalizedEmail,
                        AppPasswordEnc = passwordForConnection,
                        IsEnabled = isEnabled,
                        MailProviderId = model.MailProviderId.Value
                    });
                }
                else
                {
                    mailAccountId = existingAccount.Id;

                    _mailAccountLogic.Update(new MailAccountBindingModel
                    {
                        Id = existingAccount.Id,
                        EmailAddress = normalizedEmail,
                        AppPasswordEnc = normalizedPassword,
                        IsEnabled = isEnabled,
                        MailProviderId = model.MailProviderId.Value
                    });
                }

                _userLogic.Update(new UserBindingModel
                {
                    Id = currentUser.Id,
                    FullName = currentUser.FullName,
                    Login = currentUser.Login,
                    RoleId = currentUser.RoleId,
                    MailAccountId = mailAccountId,
                    IsActive = currentUser.IsActive
                });

                TempData["Message"] = message;
                return RedirectToAction(nameof(MailSettings));
            }
            catch (Exception ex)
            {
                model.Providers = _mailProviderLogic.ReadList()
                    .OrderBy(x => x.Name)
                    .ToList();

                TempData["Message"] = $"Ошибка сохранения настроек: {GetUserFriendlyMailSettingsError(ex)}";
                return View(model);
            }
        }

        private int? GetCurrentUserId()
        {
            var value = HttpContext.Session.GetString("UserId");
            return int.TryParse(value, out var userId) ? userId : null;
        }

        private NormControlContracts.ViewModels.UserViewModel? GetCurrentUser()
        {
            var currentUserId = GetCurrentUserId();
            return currentUserId.HasValue ? _userLogic.ReadElement(currentUserId.Value) : null;
        }

        private static string NormalizeLogin(string? login)
        {
            if (string.IsNullOrWhiteSpace(login))
                return string.Empty;

            var value = login.Trim();

            if (value.Contains('@'))
                value = value.Split('@')[0];

            return value;
        }

        private static string NormalizePassword(string? password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return string.Empty;

            return new string(password.Where(x => !char.IsWhiteSpace(x)).ToArray());
        }

        private static string NormalizeRoleName(string roleName)
        {
            if (string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(roleName, "Администратор", StringComparison.OrdinalIgnoreCase))
            {
                return "Администратор";
            }

            if (string.Equals(roleName, "Teacher", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(roleName, "Преподаватель", StringComparison.OrdinalIgnoreCase))
            {
                return "Преподаватель";
            }

            return string.IsNullOrWhiteSpace(roleName) ? "Пользователь" : roleName;
        }

        private void DeleteUnusedMailAccountIfExists(string emailAddress, int currentUserId)
        {
            var account = FindMailAccountByEmail(emailAddress);
            if (account == null)
                return;

            var owner = FindMailAccountOwner(account.Id);

            if (owner == null)
            {
                _mailAccountLogic.Delete(account.Id);
                return;
            }

            if (owner.Id != currentUserId)
                throw new InvalidOperationException("Этот почтовый ящик уже привязан к другому пользователю.");
        }

        private NormControlContracts.ViewModels.MailAccountViewModel? FindMailAccountByEmail(string emailAddress)
        {
            var normalizedEmail = NormalizeEmail(emailAddress);

            return _mailAccountLogic.ReadList(new NormControlContracts.SearchModels.MailAccountSearchModel
            {
                EmailAddress = normalizedEmail
            })
            .FirstOrDefault(x => string.Equals(
                NormalizeEmail(x.EmailAddress),
                normalizedEmail,
                StringComparison.OrdinalIgnoreCase));
        }

        private NormControlContracts.ViewModels.UserViewModel? FindMailAccountOwner(int mailAccountId)
        {
            return _userLogic.ReadList(null)
                .FirstOrDefault(x => x.MailAccountId == mailAccountId);
        }

        private static string NormalizeEmail(string? email)
        {
            return string.IsNullOrWhiteSpace(email)
                ? string.Empty
                : email.Trim().ToLowerInvariant();
        }

        private static string GetUserFriendlyMailSettingsError(Exception ex)
        {
            var message = ex.InnerException?.Message ?? ex.Message;

            if (message.Contains("IX_MailAccounts_EmailAddress", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("EmailAddress", StringComparison.OrdinalIgnoreCase) && message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("Cannot insert duplicate key", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
            {
                return "Такой почтовый ящик уже есть в системе. Если он не используется другим пользователем, система удалит старую отвязанную запись при повторном сохранении.";
            }

            if (message.Contains("MailProvider", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
            {
                return "Выбранный почтовый сервис не найден или был удалён. Выберите почтовый сервис заново.";
            }

            if (message.Contains("AppPasswordEnc", StringComparison.OrdinalIgnoreCase))
                return "Введите пароль приложения для почтового ящика.";

            if (message.Contains("EmailAddress", StringComparison.OrdinalIgnoreCase))
                return "Проверьте адрес почтового ящика.";

            return string.IsNullOrWhiteSpace(message)
                ? "Не удалось сохранить настройки почтового ящика."
                : message;
        }
    }
}
