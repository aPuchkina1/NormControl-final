using Microsoft.AspNetCore.Mvc;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlWebApp.Models;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using NormControlDatabaseImplement;

namespace NormControlWebApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly IWorkLogic _workLogic;
        private readonly IWorkVersionLogic _workVersionLogic;
        private readonly IStudentLogic _studentLogic;
        private readonly IImportMailLogic _importMailLogic;
        private readonly IMailAccountLogic _mailAccountLogic;
        private readonly NormControlDbContext _context;

        public HomeController(
            IWorkLogic workLogic,
            IWorkVersionLogic workVersionLogic,
            IStudentLogic studentLogic,
            IImportMailLogic importMailLogic,
            IMailAccountLogic mailAccountLogic,
            NormControlDbContext context)
        {
            _workLogic = workLogic;
            _workVersionLogic = workVersionLogic;
            _studentLogic = studentLogic;
            _importMailLogic = importMailLogic;
            _mailAccountLogic = mailAccountLogic;
            _context = context;
        }

        public IActionResult Index(
            string? searchText = null,
            string? statusFilter = null,
            int? yearFilter = null,
            string? groupFilter = null,
            string? sortOrder = null,
            int page = 1,
            int pageSize = 25)
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return RedirectToAction("Login", "Account");

            var activeMailAccount = GetCurrentUserMailAccount(currentUserId.Value);

            ViewBag.MailServiceAvailable = activeMailAccount != null && activeMailAccount.IsEnabled;
            ViewBag.MailServiceMessage = activeMailAccount != null && activeMailAccount.IsEnabled
                ? string.Empty
                : "Почтовый сервис не подключен. Для загрузки писем сначала настройте почтовый ящик в личном кабинете.";

            return View(BuildHomeWorksPageModel(
                currentUserId.Value,
                searchText,
                statusFilter,
                yearFilter,
                groupFilter,
                sortOrder,
                page,
                pageSize));
        }

        private HomeWorksPageViewModel BuildHomeWorksPageModel(
    int currentUserId,
    string? searchText,
    string? statusFilter,
    int? yearFilter,
    string? groupFilter,
    string? sortOrder,
    int page,
    int pageSize)
        {
            page = Math.Max(1, page);

            if (pageSize != 10 && pageSize != 25 && pageSize != 50 && pageSize != 100)
                pageSize = 25;

            var normalizedSearch = searchText?.Trim() ?? string.Empty;
            var normalizedStatus = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter.Trim();
            var normalizedGroup = string.IsNullOrWhiteSpace(groupFilter) ? "All" : groupFilter.Trim();
            var resolvedSortOrder = ResolveHomeSortOrder(sortOrder);
            var baseQuery = _context.Works
                .AsNoTracking()
            .Where(work => _context.WorkVersions.Any(version => version.WorkId == work.Id))
                .Where(work =>
                _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.CheckedByUserId)
                        .FirstOrDefault() == currentUserId);

            var statuses = baseQuery
                .Select(work => work.Status)
                .Where(status => status != string.Empty)
                .Distinct()
                .OrderBy(status => status)
                .ToList();

            var years = baseQuery
                .Select(work => work.Year)
                .Distinct()
                .OrderByDescending(year => year)
                .ToList();

            var groups = baseQuery
                .Select(work => work.Student != null ? work.Student.GroupName : string.Empty)
                .Where(group => group != string.Empty)
                .Distinct()
                .OrderBy(group => group)
                .ToList();

            var query = baseQuery;

            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                query = query.Where(work =>
                    work.Subject.Contains(normalizedSearch) ||
                    (work.Student != null && work.Student.FullName.Contains(normalizedSearch)) ||
                    (work.Student != null && work.Student.Email.Contains(normalizedSearch)) ||
                    (work.Student != null && work.Student.GroupName.Contains(normalizedSearch)));
            }

            if (!string.Equals(normalizedStatus, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(work => work.Status == normalizedStatus);
            }

            if (yearFilter.HasValue)
            {
                query = query.Where(work => work.Year == yearFilter.Value);
            }

            if (!string.Equals(normalizedGroup, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(work => work.Student != null && work.Student.GroupName == normalizedGroup);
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

                "student_asc" => query
                    .OrderBy(work => work.Student != null ? work.Student.FullName : string.Empty)
                    .ThenByDescending(work =>
                    _context.WorkVersions
                            .Where(version => version.WorkId == work.Id)
                            .OrderByDescending(version => version.VersionNo)
                            .ThenByDescending(version => version.UploadedAt)
                            .Select(version => version.UploadedAt)
                            .FirstOrDefault()),

                "student_desc" => query
                    .OrderByDescending(work => work.Student != null ? work.Student.FullName : string.Empty)
                    .ThenByDescending(work =>
                    _context.WorkVersions
                            .Where(version => version.WorkId == work.Id)
                            .OrderByDescending(version => version.VersionNo)
                            .ThenByDescending(version => version.UploadedAt)
                            .Select(version => version.UploadedAt)
                            .FirstOrDefault()),

                "group_asc" => query
                    .OrderBy(work => work.Student != null ? work.Student.GroupName : string.Empty)
                    .ThenBy(work => work.Student != null ? work.Student.FullName : string.Empty),

                "subject_asc" => query
                    .OrderBy(work => work.Subject)
                    .ThenBy(work => work.Student != null ? work.Student.FullName : string.Empty),

                "year_desc" => query
                    .OrderByDescending(work => work.Year)
                    .ThenBy(work => work.Student != null ? work.Student.FullName : string.Empty),

                "year_asc" => query
                    .OrderBy(work => work.Year)
                    .ThenBy(work => work.Student != null ? work.Student.FullName : string.Empty),

                "status_asc" => query
                    .OrderBy(work => work.Status)
                    .ThenBy(work => work.Student != null ? work.Student.FullName : string.Empty),

                "version_desc" => query
                    .OrderByDescending(work =>
                    _context.WorkVersions
                            .Where(version => version.WorkId == work.Id)
                            .OrderByDescending(version => version.VersionNo)
                            .ThenByDescending(version => version.UploadedAt)
                            .Select(version => version.VersionNo)
                            .FirstOrDefault()),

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
                .Select(work => new HomeWorkItemViewModel
                {
                    WorkId = work.Id,
                    StudentId = work.StudentId,
                    StudentFullName = work.Student != null ? work.Student.FullName : string.Empty,
                    StudentEmail = work.Student != null ? work.Student.Email : string.Empty,
                    GroupName = work.Student != null ? work.Student.GroupName : string.Empty,
                    Subject = work.Subject,
                    Year = work.Year,
                    Status = work.Status,

                    VersionNo = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.VersionNo)
                        .FirstOrDefault(),

                    LastChangedAt = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.UploadedAt)
                        .FirstOrDefault(),

                    LatestPdfPath = _context.WorkVersions
                        .Where(version => version.WorkId == work.Id)
                        .OrderByDescending(version => version.VersionNo)
                        .ThenByDescending(version => version.UploadedAt)
                        .Select(version => version.PdfPath)
                        .FirstOrDefault() ?? string.Empty
                })
                .ToList();

            return new HomeWorksPageViewModel
            {
                Works = works,
                SearchText = normalizedSearch,
                StatusFilter = normalizedStatus,
                YearFilter = yearFilter,
                GroupFilter = normalizedGroup,
                SortOrder = resolvedSortOrder,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                Statuses = statuses,
                Years = years,
                Groups = groups
            };
        }

        private static string ResolveHomeSortOrder(string? sortOrder)
        {
            var value = string.IsNullOrWhiteSpace(sortOrder)
                ? "date_desc"
                : sortOrder.Trim();

            var allowedValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "date_desc",
        "date_asc",
        "student_asc",
        "student_desc",
        "group_asc",
        "subject_asc",
        "year_desc",
        "year_asc",
        "status_asc",
        "version_desc"
    };

            return allowedValues.Contains(value)
                ? value
                : "date_desc";
        }

        [HttpGet]
        public IActionResult ImportFromMail()
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return RedirectToAction("Login", "Account");

            try
            {
                var activeMailAccount = GetCurrentUserMailAccount(currentUserId.Value);
                if (activeMailAccount == null || !activeMailAccount.IsEnabled)
                    throw new InvalidOperationException("Почтовый сервис не подключен. Для загрузки писем сначала настройте почтовый ящик в личном кабинете.");

                var importResult = _importMailLogic.ImportFromDefaultMailbox(currentUserId.Value);

                TempData["Message"] =
                     $"Писем обработано: {importResult.ProcessedMessagesCount}. " +
                    $"Файлов импортировано: {importResult.ImportedFilesCount}. " +
                    $"Писем пропущено: {importResult.SkippedMessagesCount}. " +
                    $"Файлов пропущено: {importResult.SkippedFilesCount}.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка импорта: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        private NormControlContracts.ViewModels.MailAccountViewModel? GetCurrentUserMailAccount(int userId)
        {
            return _mailAccountLogic.ReadList(new MailAccountSearchModel
            {
                UserId = userId
            }).FirstOrDefault();
        }

        private int? GetCurrentUserId()
        {
            var value = HttpContext.Session.GetString("UserId");
            return int.TryParse(value, out var userId) ? userId : null;
        }

        private bool IsCurrentUserAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");

            return string.Equals(role, "Администратор", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
        }
    }
}
