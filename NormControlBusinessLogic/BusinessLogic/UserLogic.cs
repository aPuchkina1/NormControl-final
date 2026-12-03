using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class UserLogic : IUserLogic
    {
        private readonly IUserStorage _storage;
        private readonly IRoleStorage _roleStorage;

        public UserLogic(IUserStorage storage, IRoleStorage roleStorage)
        {
            _storage = storage;
            _roleStorage = roleStorage;
        }

        public List<UserViewModel> ReadList(UserSearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public UserViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public UserViewModel? ReadElementByLogin(string login)
        {
            return _storage.GetElementByLogin(NormalizeLogin(login));
        }

        public void Create(UserBindingModel model)
        {
            ValidateRole(model.RoleId);

            var normalizedLogin = NormalizeLogin(model.Login);
            if (string.IsNullOrWhiteSpace(normalizedLogin))
                throw new InvalidOperationException("Введите логин пользователя.");

            var existingUser = _storage.GetElementByLogin(normalizedLogin);
            if (existingUser != null)
                throw new InvalidOperationException($"Пользователь с логином «{normalizedLogin}» уже существует.");

            model.Login = normalizedLogin;
            _storage.Insert(model);
        }

        public void Update(UserBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            ValidateRole(model.RoleId);

            var normalizedLogin = NormalizeLogin(model.Login);
            if (string.IsNullOrWhiteSpace(normalizedLogin))
                throw new InvalidOperationException("Введите логин пользователя.");

            var existingUser = _storage.GetElement(model.Id.Value);
            if (existingUser is null)
                throw new InvalidOperationException("User not found");

            var userWithSameLogin = _storage.GetElementByLogin(normalizedLogin);
            if (userWithSameLogin != null && userWithSameLogin.Id != model.Id.Value)
                throw new InvalidOperationException($"Пользователь с логином «{normalizedLogin}» уже существует.");

            if (IsLastActiveAdmin(existingUser.Id) &&
                (!model.IsActive || !IsAdminRole(model.RoleId)))
            {
                throw new InvalidOperationException("Нельзя изменить роль или деактивировать последнего активного администратора.");
            }

            model.Login = normalizedLogin;
            _storage.Update(model);
        }

        public void Delete(int id)
        {
            var user = _storage.GetElement(id);
            if (user is null)
                throw new InvalidOperationException("User not found");

            if (IsAdminRoleName(user.RoleName))
                throw new InvalidOperationException("Администраторов нельзя удалять. Сначала измените роль пользователя на преподавателя.");

            _storage.Delete(id);
        }

        public void Enable(int id)
        {
            SetActive(id, true);
        }

        public void Disable(int id)
        {
            var user = _storage.GetElement(id);
            if (user is null)
                throw new InvalidOperationException("User not found");

            if (IsAdminRoleName(user.RoleName))
                throw new InvalidOperationException("Нельзя отключить доступ у администратора.");

            SetActive(id, false);
        }

        public bool IsLastActiveAdmin(int userId)
        {
            var user = _storage.GetElement(userId);
            if (user is null)
                throw new InvalidOperationException("User not found");

            if (!user.IsActive || !IsAdminRoleName(user.RoleName))
                return false;

            var activeAdminsCount = _storage.GetFullList()
                .Count(x => x.IsActive && IsAdminRoleName(x.RoleName));

            return activeAdminsCount <= 1;
        }

        private void SetActive(int id, bool isActive)
        {
            var user = _storage.GetElement(id);
            if (user is null)
                throw new InvalidOperationException("User not found");

            if (!isActive && IsLastActiveAdmin(id))
                throw new InvalidOperationException("Нельзя деактивировать последнего активного администратора.");

            _storage.Update(new UserBindingModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Login = user.Login,
                RoleId = user.RoleId,
                MailAccountId = user.MailAccountId,
                IsActive = isActive
            });
        }

        private void ValidateRole(int roleId)
        {
            var role = _roleStorage.GetElement(roleId);
            if (role is null)
                throw new InvalidOperationException("Role not found");
        }

        private bool IsAdminRole(int roleId)
        {
            var role = _roleStorage.GetElement(roleId);
            if (role is null)
                throw new InvalidOperationException("Role not found");

            return IsAdminRoleName(role.Name);
        }

        private static bool IsAdminRoleName(string? roleName)
        {
            return string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(roleName, "Администратор", StringComparison.OrdinalIgnoreCase);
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
    }
}