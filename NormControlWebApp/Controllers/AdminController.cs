using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlWebApp.Models;
using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NormControlDatabaseImplement;

namespace NormControlWebApp.Controllers
{
    public class AdminController : Controller
    {
        private const string DefaultCategoryName = "Общие";
        private const string AdminRoleName = "Администратор";
        private const string AdminRoleKey = "Admin";
        private const string TeacherRoleName = "Преподаватель";
        private const string TeacherRoleKey = "Teacher";

        private readonly ITemplateLogic _templateLogic;
        private readonly ITemplateCategoryLogic _templateCategoryLogic;
        private readonly IUserLogic _userLogic;
        private readonly IRoleLogic _roleLogic;
        private readonly IWorkLogic _workLogic;
        private readonly IWorkVersionLogic _workVersionLogic;
        private readonly IStudentLogic _studentLogic;
        private readonly IWebHostEnvironment _env;
        private readonly NormControlDbContext _context;

        public AdminController(
            ITemplateLogic templateLogic,
            ITemplateCategoryLogic templateCategoryLogic,
            IUserLogic userLogic,
            IRoleLogic roleLogic,
            IWorkLogic workLogic,
            IWorkVersionLogic workVersionLogic,
            IStudentLogic studentLogic,
            IWebHostEnvironment env,
            NormControlDbContext context)
        {
            _templateLogic = templateLogic;
            _templateCategoryLogic = templateCategoryLogic;
            _userLogic = userLogic;
            _roleLogic = roleLogic;
            _workLogic = workLogic;
            _workVersionLogic = workVersionLogic;
            _studentLogic = studentLogic;
            _env = env;
            _context = context;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!IsCurrentUserAdmin())
            {
                context.Result = HttpContext.Session.GetString("UserId") == null
                    ? RedirectToAction("Login", "Account")
                    : RedirectToAction("AccessDenied", "Account");
                return;
            }

            base.OnActionExecuting(context);
        }

        public IActionResult Index(
             string? searchText = null,
             string? statusFilter = null,
             int? yearFilter = null,
             int? teacherIdFilter = null,
             string? sortOrder = null,
             int page = 1,
             int pageSize = 25)
        {
            return View(BuildAdminWorksPageModel(
                searchText,
                statusFilter,
                yearFilter,
                teacherIdFilter,
                sortOrder,
                page,
                pageSize));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExportSelectedWorks(List<int> selectedWorkIds)
        {
            try
            {
                if (selectedWorkIds == null || selectedWorkIds.Count == 0)
                {
                    TempData["Message"] = "Выберите хотя бы одну работу для выгрузки.";
                    return RedirectToAction(nameof(Index));
                }

                var selectedIds = selectedWorkIds.Distinct().ToHashSet();

                var works = BuildAdminWorksForExport(selectedIds);

                if (!works.Any())
                {
                    TempData["Message"] = "Выбранные работы не найдены.";
                    return RedirectToAction(nameof(Index));
                }

                using var archiveStream = new MemoryStream();
                var addedFilesCount = 0;
                var skippedFilesCount = 0;
                var usedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, true))
                {
                    foreach (var work in works)
                    {
                        var sourcePath = ResolveExistingPdfPath(work.PdfPath);

                        if (string.IsNullOrWhiteSpace(sourcePath))
                        {
                            skippedFilesCount++;
                            continue;
                        }

                        var entryName = BuildExportPdfFileName(work, usedFileNames);
                        var entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);

                        using var entryStream = entry.Open();
                        using var fileStream = System.IO.File.OpenRead(sourcePath);

                        fileStream.CopyTo(entryStream);
                        addedFilesCount++;
                    }
                }

                if (addedFilesCount == 0)
                {
                    TempData["Message"] = "Не удалось выгрузить работы: PDF-файлы выбранных работ не найдены.";
                    return RedirectToAction(nameof(Index));
                }

                archiveStream.Position = 0;

                if (skippedFilesCount > 0)
                    Response.Headers.Append("X-Skipped-Files-Count", skippedFilesCount.ToString());

                var archiveName = $"NormControl_Works_{DateTime.Now:yyyyMMdd_HHmmss}.zip";

                return File(archiveStream.ToArray(), "application/zip", archiveName);
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка выгрузки работ: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public IActionResult Templates()
        {
            EnsureDefaultCategory();
            return View(BuildTemplatesPageModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCategory(AdminTemplateCategoryEditViewModel model)
        {
            try
            {
                var categoryName = model.Name?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(categoryName))
                    throw new InvalidOperationException("Введите название категории.");

                _templateCategoryLogic.Create(new TemplateCategoryBindingModel
                {
                    Name = categoryName
                });

                TempData["Message"] = "Категория успешно добавлена.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка добавления категории: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateCategory(int id, string name)
        {
            try
            {
                if (id <= 0)
                    throw new InvalidOperationException("Не удалось определить категорию для редактирования.");

                var category = _templateCategoryLogic.ReadElement(id);
                if (category == null)
                    throw new InvalidOperationException("Категория не найдена.");

                var categoryName = name?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(categoryName))
                    throw new InvalidOperationException("Введите название категории.");

                if (IsDefaultCategory(category.Name))
                {
                    if (!string.Equals(categoryName, DefaultCategoryName, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Категорию «Общие» нельзя переименовать.");
                }

                _templateCategoryLogic.Update(new TemplateCategoryBindingModel
                {
                    Id = id,
                    Name = categoryName
                });

                TempData["Message"] = "Категория успешно изменена.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка редактирования категории: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteCategory(int id)
        {
            try
            {
                var category = _templateCategoryLogic.ReadElement(id);
                if (category == null)
                    throw new InvalidOperationException("Категория не найдена.");

                if (IsDefaultCategory(category.Name))
                    throw new InvalidOperationException("Категорию «Общие» нельзя удалить.");

                _templateCategoryLogic.Delete(id);

                TempData["Message"] = $"Категория «{category.Name}» удалена.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка удаления категории: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateTemplate(AdminTemplateEditViewModel model, bool isActive = false)
        {
            try
            {
                EnsureDefaultCategory();

                var title = model.Title?.Trim() ?? string.Empty;
                var body = model.Body?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(title))
                    throw new InvalidOperationException("Введите название шаблона.");

                if (string.IsNullOrWhiteSpace(body))
                    throw new InvalidOperationException("Введите текст шаблона.");

                var categoryId = model.TemplateCategoryId ?? GetDefaultCategoryId();

                _templateLogic.Create(new TemplateBindingModel
                {
                    Title = title,
                    Body = body,
                    TemplateCategoryId = categoryId,
                    IsActive = isActive
                });

                TempData["Message"] = "Шаблон успешно добавлен.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка добавления шаблона: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateTemplate(AdminTemplateEditViewModel model, bool isActive = false)
        {
            try
            {
                EnsureDefaultCategory();

                if (!model.Id.HasValue || model.Id.Value <= 0)
                    throw new InvalidOperationException("Не удалось определить шаблон для редактирования.");

                var existingTemplate = _templateLogic.ReadElement(model.Id.Value);
                if (existingTemplate == null)
                    throw new InvalidOperationException("Шаблон не найден.");

                var title = model.Title?.Trim() ?? string.Empty;
                var body = model.Body?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(title))
                    throw new InvalidOperationException("Введите название шаблона.");

                if (string.IsNullOrWhiteSpace(body))
                    throw new InvalidOperationException("Введите текст шаблона.");

                var categoryId = model.TemplateCategoryId ?? GetDefaultCategoryId();

                _templateLogic.Update(new TemplateBindingModel
                {
                    Id = model.Id,
                    Title = title,
                    Body = body,
                    TemplateCategoryId = categoryId,
                    IsActive = isActive
                });

                TempData["Message"] = "Шаблон успешно изменён.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка редактирования шаблона: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteTemplate(int id)
        {
            try
            {
                var template = _templateLogic.ReadElement(id);
                if (template == null)
                    throw new InvalidOperationException("Шаблон не найден.");

                _templateLogic.Delete(id);

                TempData["Message"] = $"Шаблон «{template.Title}» удалён.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка удаления шаблона: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MoveTemplateToCategory(int templateId, int targetCategoryId)
        {
            try
            {
                if (templateId <= 0)
                    throw new InvalidOperationException("Не удалось определить шаблон для переноса.");

                if (targetCategoryId <= 0)
                    throw new InvalidOperationException("Не удалось определить целевую категорию.");

                var template = _templateLogic.ReadElement(templateId);
                if (template == null)
                    throw new InvalidOperationException("Шаблон не найден.");

                var targetCategory = _templateCategoryLogic.ReadElement(targetCategoryId);
                if (targetCategory == null)
                    throw new InvalidOperationException("Целевая категория не найдена.");

                if (template.TemplateCategoryId == targetCategoryId)
                    return RedirectToAction(nameof(Templates));

                _templateLogic.Update(new TemplateBindingModel
                {
                    Id = template.Id,
                    Title = template.Title,
                    Body = template.Body,
                    TemplateCategoryId = targetCategoryId,
                    IsActive = template.IsActive
                });

                TempData["Message"] = $"Шаблон «{template.Title}» перенесён в категорию «{targetCategory.Name}».";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка переноса шаблона: {ex.Message}";
            }

            return RedirectToAction(nameof(Templates));
        }

        [HttpGet]
        public IActionResult Users(int? id = null, string? searchText = null, string? statusFilter = null, string? roleFilter = null, string? sortOrder = null)
        {
            var pageModel = BuildUsersPageModel(id, null, searchText, statusFilter, roleFilter, sortOrder);
            ViewBag.Message = TempData["Message"] as string;
            return View(pageModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SaveUser(AdminUsersPageViewModel model)
        {
            try
            {
                var form = model.Form;

                if (!ModelState.IsValid)
                {
                    ViewBag.Message = "Ошибка сохранения пользователя: заполните обязательные поля.";
                    return View("Users", BuildUsersPageModel(form.Id, form));
                }

                var roleId = ResolveUserRoleId(form.RoleId);
                var normalizedLogin = NormalizeLogin(form.Login);

                if (string.IsNullOrWhiteSpace(normalizedLogin))
                    throw new InvalidOperationException("Введите логин пользователя.");

                var userWithSameLogin = _userLogic.ReadElementByLogin(normalizedLogin);
                if (userWithSameLogin != null && userWithSameLogin.Id != form.Id)
                    throw new InvalidOperationException($"Пользователь с логином «{normalizedLogin}» уже существует.");

                if (form.Id.HasValue)
                {
                    var existingUser = _userLogic.ReadElement(form.Id.Value);
                    if (existingUser == null)
                        throw new InvalidOperationException("Пользователь не найден.");

                    _userLogic.Update(new UserBindingModel
                    {
                        Id = form.Id,
                        FullName = form.FullName.Trim(),
                        Login = normalizedLogin,
                        RoleId = roleId,
                        MailAccountId = existingUser.MailAccountId,
                        IsActive = form.IsActive
                    });

                    TempData["Message"] = "Данные пользователя сохранены.";
                    return RedirectToAction(nameof(Users), new { id = form.Id.Value });
                }

                _userLogic.Create(new UserBindingModel
                {
                    FullName = form.FullName.Trim(),
                    Login = normalizedLogin,
                    RoleId = roleId,
                    MailAccountId = null,
                    IsActive = form.IsActive
                });

                TempData["Message"] = "Пользователь успешно добавлен.";
                return RedirectToAction(nameof(Users));
            }
            catch (Exception ex)
            {
                var form = model.Form;
                ViewBag.Message = $"Ошибка сохранения пользователя: {ex.Message}";
                return View("Users", BuildUsersPageModel(form.Id, form));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteUser(int id)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                if (currentUserId.HasValue && currentUserId.Value == id)
                    throw new InvalidOperationException("Нельзя удалить свою учетную запись.");

                var user = _userLogic.ReadElement(id);
                if (user == null)
                    throw new InvalidOperationException("Пользователь не найден.");

                if (IsAdminRoleName(user.RoleName))
                    throw new InvalidOperationException("Администраторов нельзя удалять. Сначала измените роль пользователя на преподавателя.");

                _userLogic.Delete(id);
                TempData["Message"] = "Пользователь удален.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка удаления пользователя: {ex.Message}";
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EnableUser(int id)
        {
            try
            {
                _userLogic.Enable(id);
                TempData["Message"] = "Преподаватель активирован.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка активации преподавателя: {ex.Message}";
            }

            return RedirectToAction(nameof(Users), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DisableUser(int id)
        {
            try
            {
                var user = _userLogic.ReadElement(id);
                if (user == null)
                    throw new InvalidOperationException("Пользователь не найден.");

                if (IsAdminRoleName(user.RoleName))
                    throw new InvalidOperationException("Нельзя отключить доступ у администратора.");

                _userLogic.Disable(id);
                TempData["Message"] = "Пользователь деактивирован.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка деактивации пользователя: {ex.Message}";
            }

            return RedirectToAction(nameof(Users), new { id });
        }

        private AdminTemplatesPageViewModel BuildTemplatesPageModel()
        {
            var categories = _templateCategoryLogic.ReadList(null)
                .OrderBy(x => x.Name)
                .ToList();

            var templates = _templateLogic.ReadList(null)
                .OrderBy(x => x.Title)
                .ToList();

            var selectedTemplate = templates.FirstOrDefault();
            var defaultCategory = categories.FirstOrDefault(x => IsDefaultCategory(x.Name)) ?? categories.FirstOrDefault();

            return new AdminTemplatesPageViewModel
            {
                Categories = categories,
                Templates = templates,
                CategoryForm = new AdminTemplateCategoryEditViewModel(),
                TemplateForm = new AdminTemplateEditViewModel
                {
                    TemplateCategoryId = defaultCategory?.Id,
                    IsActive = true,
                    Categories = categories
                },
                SelectedTemplateId = selectedTemplate?.Id,
                SelectedTemplateTitle = selectedTemplate?.Title ?? string.Empty,
                SelectedTemplateBody = selectedTemplate?.Body ?? string.Empty,
                SelectedTemplateCategoryName = selectedTemplate?.TemplateCategoryName ?? string.Empty,
                SelectedTemplateIsActive = selectedTemplate?.IsActive ?? false
            };
        }

        private void EnsureDefaultCategory()
        {
            var categories = _templateCategoryLogic.ReadList(null);
            if (categories.Any(x => IsDefaultCategory(x.Name)))
                return;

            _templateCategoryLogic.Create(new TemplateCategoryBindingModel
            {
                Name = DefaultCategoryName
            });
        }

        private int GetDefaultCategoryId()
        {
            var categories = _templateCategoryLogic.ReadList(null);
            var category = categories.FirstOrDefault(x => IsDefaultCategory(x.Name))
                ?? categories.FirstOrDefault();

            if (category == null)
                throw new InvalidOperationException("Не удалось определить категорию для шаблона.");

            return category.Id;
        }

        private List<AdminWorkItemViewModel> BuildAdminWorksForExport(HashSet<int> selectedWorkIds)
        {
            var works = _context.Works
                .AsNoTracking()
                .Where(work => selectedWorkIds.Contains(work.Id))
                .Where(work => _context.WorkVersions.Any(version => version.WorkId == work.Id))
                .Select(work => new AdminWorkItemViewModel
                {
                    WorkId = work.Id,
                    StudentId = work.StudentId,
                    StudentFullName = work.Student != null ? work.Student.FullName : string.Empty,
                    GroupName = work.Student != null ? work.Student.GroupName : string.Empty,
                    StudentEmail = work.Student != null ? work.Student.Email : string.Empty,
                    Subject = work.Subject,
                    Year = work.Year,
                    Status = work.Status,

                    WorkVersionId = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.Id)
                        .FirstOrDefault(),

                    VersionNo = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.VersionNo)
                        .FirstOrDefault(),

                    PdfPath = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.PdfPath)
                        .FirstOrDefault() ?? string.Empty,

                    CheckedByUserId = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.CheckedByUserId)
                        .FirstOrDefault(),

                    TeacherFullName = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.CheckedByUser != null ? version.CheckedByUser.FullName : "Не назначен")
                        .FirstOrDefault() ?? "Не назначен",

                    UploadedAt = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.UploadedAt)
                        .FirstOrDefault()
                })
                .ToList();

            foreach (var work in works)
            {
                work.IsPdfAvailable = ResolveExistingPdfPath(work.PdfPath) != null;
            }

            return works;
        }

        private AdminUsersPageViewModel BuildUsersPageModel(
            int? selectedUserId = null,
            UserEditViewModel? form = null,
            string? searchText = null,
            string? statusFilter = null,
            string? roleFilter = null,
            string? sortOrder = null)
        {
            var users = _userLogic.ReadList(null);

            var normalizedSearch = searchText?.Trim() ?? string.Empty;
            var resolvedStatusFilter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
            var resolvedRoleFilter = string.IsNullOrWhiteSpace(roleFilter) ? "All" : roleFilter;

            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                users = users
                    .Where(x =>
                        x.FullName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                        x.Login.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            if (resolvedStatusFilter == "Active")
            {
                users = users.Where(x => x.IsActive).ToList();
            }
            else if (resolvedStatusFilter == "Inactive")
            {
                users = users.Where(x => !x.IsActive).ToList();
            }

            if (resolvedRoleFilter == "Admin")
            {
                users = users
                    .Where(x => IsAdminRoleName(x.RoleName))
                    .ToList();
            }
            else if (resolvedRoleFilter == "Teacher")
            {
                users = users
                    .Where(x => IsTeacherRoleName(x.RoleName))
                    .ToList();
            }

            switch (sortOrder)
            {
                case "name_desc":
                    users = users.OrderByDescending(x => x.FullName).ToList();
                    break;

                case "name_asc":
                    users = users.OrderBy(x => x.FullName).ToList();
                    break;

                default:
                    users = users
                        .OrderByDescending(x => IsAdminRoleName(x.RoleName))
                        .ThenBy(x => x.FullName)
                        .ToList();
                    break;
            }

            var selectedUser = selectedUserId.HasValue
                ? users.FirstOrDefault(x => x.Id == selectedUserId.Value)
                : users.FirstOrDefault();

            var resolvedForm = form ?? new UserEditViewModel();

            var roles = _roleLogic.ReadList()
                .OrderByDescending(x => IsAdminRoleName(x.Name))
                .ThenBy(x => x.Name)
                .ToList();

            if (resolvedForm.RoleId == null)
                resolvedForm.RoleId = GetTeacherRoleId();

            return new AdminUsersPageViewModel
            {
                Users = users,
                Roles = roles,
                Form = resolvedForm,
                SelectedUserId = selectedUser?.Id,
                SearchText = normalizedSearch,
                StatusFilter = resolvedStatusFilter,
                RoleFilter = resolvedRoleFilter,
                SortOrder = sortOrder
            };
        }

        private int GetTeacherRoleId()
        {
            var role = _roleLogic.ReadList()
                .FirstOrDefault(x => IsTeacherRoleName(x.Name));

            if (role == null)
                throw new InvalidOperationException("Роль преподавателя не найдена в системе.");

            return role.Id;
        }

        private int ResolveUserRoleId(int? roleId)
        {
            if (!roleId.HasValue || roleId.Value <= 0)
                return GetTeacherRoleId();

            var role = _roleLogic.ReadElement(roleId.Value);
            if (role == null)
                throw new InvalidOperationException("Выбранная роль не найдена в системе.");

            if (!IsAdminRoleName(role.Name) && !IsTeacherRoleName(role.Name))
                throw new InvalidOperationException("Можно назначать только роли администратора и преподавателя.");

            return role.Id;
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

        private static bool IsAdminRoleName(string? roleName)
        {
            return string.Equals(roleName, "Администратор", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTeacherRoleName(string? roleName)
        {
            return string.Equals(roleName, TeacherRoleName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(roleName, TeacherRoleKey, StringComparison.OrdinalIgnoreCase);
        }

        private bool IsCurrentUserAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");

            return string.Equals(role, "Администратор", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
        }

        private int? GetCurrentUserId()
        {
            var value = HttpContext.Session.GetString("UserId");
            return int.TryParse(value, out var userId) ? userId : null;
        }

        private static bool IsDefaultCategory(string? categoryName)
        {
            return string.Equals(categoryName?.Trim(), DefaultCategoryName, StringComparison.OrdinalIgnoreCase);
        }

        private AdminWorksPageViewModel BuildAdminWorksPageModel(
     string? searchText = null,
     string? statusFilter = null,
     int? yearFilter = null,
     int? teacherIdFilter = null,
     string? sortOrder = null,
     int page = 1,
     int pageSize = 25)
        {
            var normalizedSearch = searchText?.Trim() ?? string.Empty;
            var resolvedStatusFilter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
            var resolvedSortOrder = string.IsNullOrWhiteSpace(sortOrder) ? "date_desc" : sortOrder;

            page = page <= 0 ? 1 : page;
            pageSize = pageSize <= 0 ? 25 : pageSize;
            pageSize = pageSize > 100 ? 100 : pageSize;

            var query = _context.Works
                .AsNoTracking()
                .Where(work => _context.WorkVersions.Any(version => version.WorkId == work.Id));

            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                query = query.Where(work =>
                    work.Subject.Contains(normalizedSearch) ||
                    work.Student!.FullName.Contains(normalizedSearch) ||
                    work.Student.GroupName.Contains(normalizedSearch) ||
                    work.Student.Email.Contains(normalizedSearch));
            }

            if (!string.Equals(resolvedStatusFilter, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(work => work.Status == resolvedStatusFilter);
            }

            if (yearFilter.HasValue)
            {
                query = query.Where(work => work.Year == yearFilter.Value);
            }

            if (teacherIdFilter.HasValue)
            {
                query = query.Where(work =>
                    _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.CheckedByUserId)
                        .FirstOrDefault() == teacherIdFilter.Value);
            }

            query = resolvedSortOrder switch
            {
                "date_asc" => query.OrderBy(work =>
                    _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.UploadedAt)
                        .FirstOrDefault()),

                "student_asc" => query.OrderBy(work => work.Student!.FullName),

                "student_desc" => query.OrderByDescending(work => work.Student!.FullName),

                "year_asc" => query
                    .OrderBy(work => work.Year)
                    .ThenBy(work => work.Student!.FullName),

                "year_desc" => query
                    .OrderByDescending(work => work.Year)
                    .ThenBy(work => work.Student!.FullName),

                "status_asc" => query
                    .OrderBy(work => work.Status)
                    .ThenBy(work => work.Student!.FullName),

                "teacher_asc" => query
                    .OrderBy(work =>
                        _context.WorkVersions
                            .Where(version => version.WorkId == work.Id)
                            .OrderByDescending(version => version.VersionNo)
                            .ThenByDescending(version => version.UploadedAt)
                            .Select(version => version.CheckedByUser != null ? version.CheckedByUser.FullName : string.Empty)
                            .FirstOrDefault())
                    .ThenBy(work => work.Student!.FullName),

                _ => query.OrderByDescending(work =>
                    _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.UploadedAt)
                        .FirstOrDefault())
            };

            var totalCount = query.Count();
            var totalPages = totalCount == 0
                ? 1
                : (int)Math.Ceiling(totalCount / (double)pageSize);

            if (page > totalPages)
                page = totalPages;

            var works = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(work => new AdminWorkItemViewModel
                {
                    WorkId = work.Id,
                    StudentId = work.StudentId,
                    StudentFullName = work.Student != null ? work.Student.FullName : string.Empty,
                    GroupName = work.Student != null ? work.Student.GroupName : string.Empty,
                    StudentEmail = work.Student != null ? work.Student.Email : string.Empty,
                    Subject = work.Subject,
                    Year = work.Year,
                    Status = work.Status,

                    WorkVersionId = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.Id)
                        .FirstOrDefault(),

                    VersionNo = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.VersionNo)
                        .FirstOrDefault(),

                    PdfPath = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.PdfPath)
                        .FirstOrDefault() ?? string.Empty,

                    CheckedByUserId = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.CheckedByUserId)
                        .FirstOrDefault(),

                    TeacherFullName = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.CheckedByUser != null ? version.CheckedByUser.FullName : "Не назначен")
                        .FirstOrDefault() ?? "Не назначен",

                    UploadedAt = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.UploadedAt)
                        .FirstOrDefault()
                })
                .ToList();

            foreach (var work in works)
            {
                work.IsPdfAvailable = ResolveExistingPdfPath(work.PdfPath) != null;
            }

            return new AdminWorksPageViewModel
            {
                Works = works,

                SearchText = normalizedSearch,
                StatusFilter = resolvedStatusFilter,
                YearFilter = yearFilter,
                TeacherIdFilter = teacherIdFilter,
                SortOrder = resolvedSortOrder,

                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,

                Statuses = _context.Works
                    .AsNoTracking()
                    .Select(work => work.Status)
                    .Where(status => status != string.Empty)
                    .Distinct()
                    .OrderBy(status => status)
                    .ToList(),

                Years = _context.Works
                    .AsNoTracking()
                    .Select(work => work.Year)
                    .Distinct()
                    .OrderByDescending(year => year)
                    .ToList(),

                Teachers = _context.Users
                    .AsNoTracking()
                    .Where(user => _context.WorkVersions.Any(version => version.CheckedByUserId == user.Id))
                    .OrderBy(user => user.FullName)
                    .Select(user => new NormControlContracts.ViewModels.UserViewModel
                    {
                        Id = user.Id,
                        FullName = user.FullName,
                        Login = user.Login,
                        IsActive = user.IsActive,
                        RoleId = user.RoleId,
                        RoleName = user.Role != null ? user.Role.Name : string.Empty,
                        MailAccountId = user.MailAccountId,
                        CreatedAt = user.CreatedAt
                    })
                    .ToList()
            };
        }

        private string GetPdfsFolderPath()
        {
            return Path.Combine(_env.ContentRootPath, "App_Data", "pdfs");
        }

        private string GetWorksFolderPath()
        {
            return Path.Combine(_env.ContentRootPath, "App_Data", "works");
        }

        private string? ResolveExistingPdfPath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return null;

            var worksPath = Path.Combine(GetWorksFolderPath(), fileName);
            if (System.IO.File.Exists(worksPath))
                return worksPath;

            var pdfsPath = Path.Combine(GetPdfsFolderPath(), fileName);
            if (System.IO.File.Exists(pdfsPath))
                return pdfsPath;

            return null;
        }

        private static string BuildExportPdfFileName(AdminWorkItemViewModel work, HashSet<string> usedFileNames)
        {
            var baseName = string.Join("-",
                SanitizeFileNamePart(work.StudentFullName),
                SanitizeFileNamePart(work.GroupName),
                SanitizeFileNamePart(work.Subject),
                work.Year.ToString(),
                $"v{work.VersionNo}");

            if (string.IsNullOrWhiteSpace(baseName.Replace("-", string.Empty)))
                baseName = $"work-{work.WorkId}-{work.Year}-v{work.VersionNo}";

            var fileName = $"{baseName}.pdf";
            var counter = 2;

            while (usedFileNames.Contains(fileName))
            {
                fileName = $"{baseName}-{counter}.pdf";
                counter++;
            }

            usedFileNames.Add(fileName);
            return fileName;
        }

        private static string SanitizeFileNamePart(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "Не указано";

            var result = value.Trim();
            result = Regex.Replace(result, @"[\\/:*?""<>|]+", "_");
            result = Regex.Replace(result, @"\s+", " ");
            result = result.Trim('.', ' ');

            return string.IsNullOrWhiteSpace(result) ? "Не указано" : result;
        }
    }
}