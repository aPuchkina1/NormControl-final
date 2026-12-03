using Microsoft.AspNetCore.Mvc;
using NormControlBusinessLogic.Interfaces;
using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlWebApp.Models;
using NormControlBusinessLogic.AutoCheckModels;

namespace NormControlWebApp.Controllers
{
    public class DocumentsController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly IWorkLogic _workLogic;
        private readonly IWorkVersionLogic _workVersionLogic;
        private readonly IStudentLogic _studentLogic;
        private readonly ICommentLogic _commentLogic;
        private readonly ITemplateLogic _templateLogic;
        private readonly IRemarksLogic _remarksLogic;
        private readonly IAppMailSender _appMailSender;
        private readonly IMailAccountLogic _mailAccountLogic;
        private readonly IDocumentAutoCheckService _documentAutoCheckService;

        private const string NewStatus = "Новая";
        private const string InReviewStatus = "На проверке";
        private const string SentStatus = "Замечания отправлены";
        private const string DraftRemarksStatus = "Черновик";
        private const string FixedRemarksStatus = "Зафиксировано";
        private const string AcceptedStatus = "Принята";
        private const string AutoCheckPrefix = "[Автопроверка:";

        public DocumentsController(
            IWebHostEnvironment env,
            IWorkLogic workLogic,
            IWorkVersionLogic workVersionLogic,
            IStudentLogic studentLogic,
            ICommentLogic commentLogic,
            ITemplateLogic templateLogic,
            IRemarksLogic remarksLogic,
            IAppMailSender appMailSender,
            IMailAccountLogic mailAccountLogic,
            IDocumentAutoCheckService documentAutoCheckService)
        {
            _env = env;
            _workLogic = workLogic;
            _workVersionLogic = workVersionLogic;
            _studentLogic = studentLogic;
            _commentLogic = commentLogic;
            _templateLogic = templateLogic;
            _remarksLogic = remarksLogic;
            _appMailSender = appMailSender;
            _mailAccountLogic = mailAccountLogic;
            _documentAutoCheckService = documentAutoCheckService;
        }

        public IActionResult Index(int? workId, string? fileName = null, string? subject = null, string? fromEmail = null)
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return RedirectToAction("Login", "Account");

            if (workId.HasValue)
            {
                if (!CanCurrentUserAccessWork(workId.Value))
                    return RedirectToAction("AccessDenied", "Account");

                EnsureInReviewStatus(workId.Value);

                var model = BuildPageModel(workId.Value);
                if (model == null)
                    return NotFound("Работа не найдена.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(fileName))
                return BadRequest("Не указана работа.");

            var modelFallback = new DocumentsPageViewModel
            {
                WorkId = 0,
                WorkVersionId = 0,
                VersionNo = 0,
                StudentId = 0,
                RemarksId = 0,
                StudentFullName = string.Empty,
                StudentEmail = fromEmail ?? string.Empty,
                Subject = subject ?? "Пояснительная записка",
                Year = DateTime.Now.Year,
                Status = string.Empty,
                PdfPath = fileName,
                UploadedAt = DateTime.Now,
                IsEditingBlocked = false,
                EditingBlockedMessage = string.Empty,
                Comments = new List<DocumentsCommentEditItemViewModel>(),
                Templates = new List<NormControlContracts.ViewModels.TemplateViewModel>(),
                History = new List<DocumentsHistoryItemViewModel>(),
                ReplyText = string.Empty,
                IsMailServiceAvailable = GetCurrentUserMailAccount(currentUserId.Value)?.IsEnabled == true,
                MailServiceUnavailableMessage = string.Empty
            };

            return View(modelFallback);
        }

        [HttpPost]
        public IActionResult SaveComments(DocumentsSaveViewModel model)
        {
            try
            {
                if (!CanCurrentUserAccessWork(model.WorkId))
                    throw new InvalidOperationException("Нет доступа к выбранной работе.");

                if (IsEditingBlockedForWork(model.WorkId))
                    throw new InvalidOperationException("Нельзя изменять замечания после их отправки студенту.");

                SyncComments(model);
                TempData["Message"] = "Замечания сохранены.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка сохранения замечаний: {ex.Message}";
            }

            return RedirectToAction(nameof(Index), new { workId = model.WorkId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AutoCheck(int workId, int workVersionId, int remarksId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                if (!currentUserId.HasValue)
                    throw new InvalidOperationException("Не удалось определить текущего пользователя.");

                if (!CanCurrentUserAccessWork(workId))
                    throw new InvalidOperationException("Нет доступа к выбранной работе.");

                if (IsEditingBlockedForWork(workId))
                    throw new InvalidOperationException("Автопроверка недоступна: работа уже отправлена студенту или принята.");

                var work = _workLogic.ReadElement(workId);
                if (work == null)
                    throw new InvalidOperationException("Работа не найдена.");

                var version = _workVersionLogic.ReadElement(workVersionId);
                if (version == null)
                    throw new InvalidOperationException("Версия работы не найдена.");

                if (version.WorkId != workId)
                    throw new InvalidOperationException("Выбранная версия не относится к указанной работе.");

                var filePath = ResolveExistingPdfPath(version.PdfPath);
                if (string.IsNullOrWhiteSpace(filePath))
                    throw new InvalidOperationException("PDF-файл версии не найден.");

                var actualRemarksId = remarksId > 0
                    ? remarksId
                    : _workVersionLogic.EnsureRemarks(workVersionId);

                DeleteOldAutoCheckComments(actualRemarksId);

                var checkResult = _documentAutoCheckService.Check(filePath);

                foreach (var issue in checkResult.Issues)
                {
                    _commentLogic.Create(new CommentBindingModel
                    {
                        Text = BuildAutoCheckCommentText(issue),
                        PageNumber = issue.PageNumber,
                        RemarksId = actualRemarksId,
                        TemplateId = null
                    });
                }

                _remarksLogic.SetStatus(actualRemarksId, DraftRemarksStatus);
                EnsureInReviewStatus(workId);

                TempData["Message"] = checkResult.HasIssues
                    ? $"Автопроверка завершена. Добавлено замечаний: {checkResult.Issues.Count}."
                    : "Автопроверка завершена. Формальные нарушения не обнаружены.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка автопроверки: {ex.Message}";
            }

            return RedirectToAction(nameof(Index), new { workId });
        }

        [HttpPost]
        public IActionResult SendReply(DocumentsSaveViewModel model)
        {
            var currentUserId = GetCurrentUserId();

            try
            {
                if (!currentUserId.HasValue)
                    throw new InvalidOperationException("Не удалось определить текущего пользователя.");

                if (!CanCurrentUserAccessWork(model.WorkId))
                    throw new InvalidOperationException("Нет доступа к выбранной работе.");

                if (IsEditingBlockedForWork(model.WorkId))
                    throw new InvalidOperationException("Замечания по этой работе уже отправлены студенту.");

                var activeMailAccount = GetCurrentUserMailAccount(currentUserId.Value);
                if (activeMailAccount == null || !activeMailAccount.IsEnabled)
                    throw new InvalidOperationException("Почтовый сервис не подключен. Отправка замечаний недоступна.");

                SyncComments(model);

                var work = _workLogic.ReadElement(model.WorkId);
                if (work == null)
                    throw new InvalidOperationException("Работа не найдена.");

                var student = _studentLogic.ReadElement(work.StudentId);
                var fromEmail = student?.Email ?? string.Empty;

                if (string.IsNullOrWhiteSpace(fromEmail))
                    throw new InvalidOperationException("Не удалось определить адрес студента.");

                var body = BuildReplyText(model.RemarksId, model.ReplyText);
                _appMailSender.SendMessage(fromEmail, "Re: " + work.Subject, body, currentUserId.Value);

                _remarksLogic.SetStatus(model.RemarksId, FixedRemarksStatus);
                _workLogic.SetStatus(model.WorkId, SentStatus);

                TempData["Message"] = $"Ответ отправлен на адрес {fromEmail}.";
            }
            catch (Exception ex)
            {
                var userMessage = "Не удалось отправить письмо.<br><br>" +
                                    "Возможные причины:<br>" +
                                    "• Неверный пароль приложения почты<br>" +
                                    "• Истёк или был отозван пароль приложения<br>" +
                                    "• Проблемы с интернет-соединением<br>" +
                                    "• Блокировка антивирусом или фаерволом<br>" +
                                    "• Ошибка защищённого соединения (SSL/TLS)<br><br>" +
                                    "Рекомендуется:<br>" +
                                    "• Пересоздать пароль приложения почты<br>" +
                                    "• Проверить подключение к интернету<br>" +
                                    "• Попробовать снова через несколько минут";

                TempData["Message"] = userMessage + $"<br><br>Ошибка отправки ответа: {ex.Message}";
            }

            return RedirectToAction(nameof(Index), new { workId = model.WorkId });
        }

        public IActionResult ViewPdf(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName) || fileName.Contains('\\'))
                return BadRequest("Некорректное имя файла.");

            if (!GetCurrentUserId().HasValue)
                return Unauthorized();

            var versions = _workVersionLogic.ReadList(new WorkVersionSearchModel { PdfPath = fileName });
            if (!versions.Any(version => CanCurrentUserAccessWork(version.WorkId)))
                return NotFound("Файл не найден.");

            var filePath = ResolveExistingPdfPath(fileName);
            if (string.IsNullOrWhiteSpace(filePath))
                return NotFound("Файл не найден.");

            return File(System.IO.File.OpenRead(filePath), "application/pdf");
        }

        [HttpPost]
        public IActionResult AcceptWork(DocumentsSaveViewModel model)
        {
            var currentUserId = GetCurrentUserId();

            try
            {
                if (!currentUserId.HasValue)
                    throw new InvalidOperationException("Не удалось определить текущего пользователя.");

                if (!CanCurrentUserAccessWork(model.WorkId))
                    throw new InvalidOperationException("Нет доступа к выбранной работе.");

                var work = _workLogic.ReadElement(model.WorkId);
                if (work == null)
                    throw new InvalidOperationException("Работа не найдена.");

                if (string.Equals(work.Status, AcceptedStatus, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Работа уже принята.");

                var student = _studentLogic.ReadElement(work.StudentId);
                var toEmail = student?.Email ?? string.Empty;

                var versions = _workVersionLogic.ReadList(new WorkVersionSearchModel
                {
                    WorkId = work.Id
                })
                .OrderByDescending(x => x.VersionNo)
                .ThenByDescending(x => x.UploadedAt)
                .ToList();

                var currentVersion = versions.FirstOrDefault(x => x.Id == model.WorkVersionId) ?? versions.FirstOrDefault();
                if (currentVersion == null || string.IsNullOrWhiteSpace(currentVersion.PdfPath))
                    throw new InvalidOperationException("Не найдена текущая версия работы.");

                MoveVersionToWorks(currentVersion.PdfPath);

                foreach (var oldVersion in versions.Where(x => x.Id != currentVersion.Id && !string.IsNullOrWhiteSpace(x.PdfPath)))
                {
                    DeleteVersionFile(oldVersion.PdfPath);
                }

                DeleteRemarksForAcceptedWork(versions);

                _workLogic.SetStatus(work.Id, AcceptedStatus);

                var resultMessage = "Работа принята. Старые замечания и комментарии удалены.";

                var activeMailAccount = GetCurrentUserMailAccount(currentUserId.Value);

                if (activeMailAccount == null || !activeMailAccount.IsEnabled)
                {
                    resultMessage += " Подтверждение студенту не отправлено: почтовый сервис не подключен.";
                }
                else if (string.IsNullOrWhiteSpace(toEmail))
                {
                    resultMessage += " Подтверждение студенту не отправлено: не удалось определить адрес студента.";
                }
                else
                {
                    try
                    {
                        var body = BuildAcceptReplyText(work.Subject);
                        _appMailSender.SendMessage(toEmail, "Re: " + work.Subject, body, currentUserId.Value);
                        resultMessage += $" Подтверждение отправлено на адрес {toEmail}.";
                    }
                    catch (Exception ex)
                    {
                        resultMessage += $" Подтверждение студенту не отправлено: {ex.Message}";
                    }
                }

                TempData["Message"] = resultMessage;
            }
            catch (Exception ex)
            {
                TempData["Message"] = $"Ошибка принятия работы: {ex.Message}";
            }

            return RedirectToAction(nameof(Index), new { workId = model.WorkId });
        }

        private string GetPdfsFolderPath()
        {
            return Path.Combine(_env.ContentRootPath, "App_Data", "pdfs");
        }

        private string GetWorksFolderPath()
        {
            return Path.Combine(_env.ContentRootPath, "App_Data", "works");
        }

        private string? ResolveExistingPdfPath(string fileName)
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

        private void MoveVersionToWorks(string fileName)
        {
            var sourcePath = ResolveExistingPdfPath(fileName);
            if (string.IsNullOrWhiteSpace(sourcePath))
                throw new InvalidOperationException($"Файл версии не найден: {fileName}");

            var worksFolder = GetWorksFolderPath();
            Directory.CreateDirectory(worksFolder);

            var targetPath = Path.Combine(worksFolder, fileName);

            if (string.Equals(sourcePath, targetPath, StringComparison.OrdinalIgnoreCase))
                return;

            if (System.IO.File.Exists(targetPath))
                System.IO.File.Delete(targetPath);

            System.IO.File.Move(sourcePath, targetPath);
        }

        private void DeleteVersionFile(string fileName)
        {
            var fullPath = ResolveExistingPdfPath(fileName);
            if (!string.IsNullOrWhiteSpace(fullPath) && System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }

        private void DeleteRemarksForAcceptedWork(List<NormControlContracts.ViewModels.WorkVersionViewModel> versions)
        {
            var remarksIds = versions
                .Where(x => x.RemarksId.HasValue)
                .Select(x => x.RemarksId!.Value)
                .Distinct()
                .ToList();

            if (!remarksIds.Any())
                return;

            _remarksLogic.DeleteRange(remarksIds);
        }

        private static string BuildAcceptReplyText(string subject)
        {
            return string.Join(Environment.NewLine, new[]
            {
                "Здравствуйте!",
                "",
                $"Ваша работа \"{subject}\" принята.",
                "Замечаний по текущей версии нет.",
                "",
                "С уважением,",
                "Нормоконтроль"
            });
        }

        private DocumentsPageViewModel? BuildPageModel(int workId)
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return null;

            var work = _workLogic.ReadElement(workId);
            if (work == null)
                return null;

            var versions = _workVersionLogic.ReadList(new WorkVersionSearchModel
            {
                WorkId = work.Id
            })
            .OrderByDescending(x => x.VersionNo)
            .ThenByDescending(x => x.UploadedAt)
            .ToList();

            var lastVersion = versions.FirstOrDefault();

            if (lastVersion == null || string.IsNullOrWhiteSpace(lastVersion.PdfPath))
                return null;

            var student = _studentLogic.ReadElement(work.StudentId);
            var isAcceptedWork = string.Equals(work.Status, AcceptedStatus, StringComparison.OrdinalIgnoreCase);
            var remarksId = isAcceptedWork
                ? lastVersion.RemarksId ?? 0
                : _workVersionLogic.EnsureRemarks(lastVersion.Id);

            var comments = remarksId > 0
                ? _commentLogic.ReadList(new CommentSearchModel
                {
                    RemarksId = remarksId
                })
                .OrderBy(x => x.Id)
                .Select(x => new DocumentsCommentEditItemViewModel
                {
                    Id = x.Id,
                    RemarksId = x.RemarksId,
                    TemplateId = x.TemplateId,
                    TemplateTitle = x.TemplateTitle,
                    Text = x.Text,
                    PageNumber = x.PageNumber > 0 ? x.PageNumber : null
                })
                .ToList()
                : new List<DocumentsCommentEditItemViewModel>();

            var templates = _templateLogic.ReadList(new TemplateSearchModel
            {
                IsActive = true
            })
            .OrderBy(x => x.Title)
            .ToList();

            var history = BuildHistory(versions);

            var isSent = string.Equals(work.Status, SentStatus, StringComparison.OrdinalIgnoreCase);
            var isAccepted = isAcceptedWork;
            var isEditingBlocked = isSent || isAccepted;

            var editingBlockedMessage = isAccepted
                ? "Работа уже принята. Редактирование текущей версии недоступно."
                : isSent
                    ? "Замечания по этой работе уже были отправлены студенту. Редактирование текущей версии недоступно."
                    : string.Empty;

            var activeMailAccount = GetCurrentUserMailAccount(currentUserId.Value);
            var isMailServiceAvailable = activeMailAccount != null && activeMailAccount.IsEnabled;
            var mailServiceUnavailableMessage = isMailServiceAvailable
                ? string.Empty
                : "Почтовый сервис не подключен. Отправка замечаний студенту недоступна, пока не будет настроен и успешно подключен почтовый ящик.";

            return new DocumentsPageViewModel
            {
                WorkId = work.Id,
                WorkVersionId = lastVersion.Id,
                VersionNo = lastVersion.VersionNo,
                StudentId = work.StudentId,
                RemarksId = remarksId,
                StudentFullName = work.StudentFullName,
                StudentEmail = student?.Email ?? string.Empty,
                Subject = work.Subject,
                Year = work.Year,
                Status = work.Status,
                PdfPath = lastVersion.PdfPath,
                UploadedAt = lastVersion.UploadedAt,
                IsEditingBlocked = isEditingBlocked,
                EditingBlockedMessage = editingBlockedMessage,
                Comments = comments,
                Templates = templates,
                History = history,
                ReplyText = string.Empty,
                IsMailServiceAvailable = isMailServiceAvailable,
                MailServiceUnavailableMessage = mailServiceUnavailableMessage
            };
        }

        private List<DocumentsHistoryItemViewModel> BuildHistory(List<NormControlContracts.ViewModels.WorkVersionViewModel> versions)
        {
            return versions
                .OrderBy(x => x.VersionNo)
                .ThenBy(x => x.UploadedAt)
                .Select(version =>
                {
                    if (!version.RemarksId.HasValue)
                        return null;

                    var remarks = _remarksLogic.ReadElement(version.RemarksId.Value);
                    if (remarks == null)
                        return null;

                    if (!string.Equals(remarks.Status, FixedRemarksStatus, StringComparison.OrdinalIgnoreCase))
                        return null;

                    var historyComments = (remarks.Comments ?? new List<NormControlContracts.ViewModels.CommentViewModel>())
                        .Where(x => !string.IsNullOrWhiteSpace(x.Text))
                        .OrderBy(x => x.Id)
                        .Select(x => new DocumentsHistoryCommentItemViewModel
                        {
                            Id = x.Id,
                            Text = x.Text,
                            PageNumber = x.PageNumber > 0 ? x.PageNumber : null,
                            TemplateId = x.TemplateId,
                            TemplateTitle = x.TemplateTitle
                        })
                        .ToList();

                    if (!historyComments.Any())
                        return null;

                    return new DocumentsHistoryItemViewModel
                    {
                        WorkVersionId = version.Id,
                        VersionNo = version.VersionNo,
                        PdfPath = version.PdfPath,
                        RemarksId = remarks.Id,
                        RemarksStatus = remarks.Status,
                        UploadedAt = version.UploadedAt,
                        RemarksCreatedAt = remarks.CreatedAt,
                        Comments = historyComments,
                        IsPdfAvailable = ResolveExistingPdfPath(version.PdfPath) != null,
                    };
                })
                .Where(x => x != null)
                .Cast<DocumentsHistoryItemViewModel>()
                .ToList();
        }

        private void EnsureInReviewStatus(int workId)
        {
            var work = _workLogic.ReadElement(workId);
            if (work == null)
                throw new InvalidOperationException("Работа не найдена.");

            if (string.Equals(work.Status, NewStatus, StringComparison.OrdinalIgnoreCase))
                _workLogic.SetStatus(workId, InReviewStatus);
        }

        private bool IsEditingBlockedForWork(int workId)
        {
            var work = _workLogic.ReadElement(workId);
            if (work == null)
                throw new InvalidOperationException("Работа не найдена.");

            return string.Equals(work.Status, SentStatus, StringComparison.OrdinalIgnoreCase)
                || string.Equals(work.Status, AcceptedStatus, StringComparison.OrdinalIgnoreCase);
        }

        private string BuildReplyText(int remarksId, string? teacherMessage)
        {
            var comments = _commentLogic.ReadList(new CommentSearchModel
            {
                RemarksId = remarksId
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.Text))
            .OrderBy(x => x.Id)
            .ToList();

            var lines = new List<string>
            {
                "Здравствуйте!",
                ""
            };

            if (comments.Any())
            {
                lines.Add("По вашей пояснительной записке были выявлены следующие замечания:");
                lines.Add("");

                for (int i = 0; i < comments.Count; i++)
                {
                    var commentText = comments[i].Text.Trim();

                    if (comments[i].PageNumber > 0)
                        lines.Add($"{i + 1}. Стр. {comments[i].PageNumber}: {commentText}");
                    else
                        lines.Add($"{i + 1}. {commentText}");
                }

                lines.Add("");
            }

            if (!string.IsNullOrWhiteSpace(teacherMessage))
            {
                lines.Add("Дополнительное сообщение преподавателя:");
                lines.Add("");
                lines.Add(teacherMessage.Trim());
                lines.Add("");
            }

            if (!comments.Any() && string.IsNullOrWhiteSpace(teacherMessage))
                lines.Add("Ответ по вашей пояснительной записке.");

            lines.Add("С уважением,");
            lines.Add("Нормоконтроль");

            return string.Join(Environment.NewLine, lines);
        }

        private void SyncComments(DocumentsSaveViewModel model)
        {
            var remarksId = _workVersionLogic.EnsureRemarks(model.WorkVersionId);
            _remarksLogic.SetStatus(remarksId, DraftRemarksStatus);

            var existingComments = _commentLogic.ReadList(new CommentSearchModel
            {
                RemarksId = remarksId
            });

            var incomingComments = model.Comments ?? new List<DocumentsCommentEditItemViewModel>();

            var preparedComments = incomingComments
                .Where(x => !string.IsNullOrWhiteSpace(x.Text))
                .Select(x => new DocumentsCommentEditItemViewModel
                {
                    Id = x.Id,
                    RemarksId = remarksId,
                    TemplateId = x.TemplateId,
                    TemplateTitle = x.TemplateTitle,
                    Text = x.Text.Trim(),
                    PageNumber = x.PageNumber
                })
                .ToList();

            var incomingIds = preparedComments
                .Where(x => x.Id.HasValue && x.Id.Value > 0)
                .Select(x => x.Id.Value)
                .ToHashSet();

            foreach (var existing in existingComments)
            {
                if (!incomingIds.Contains(existing.Id))
                    _commentLogic.Delete(existing.Id);
            }

            foreach (var item in preparedComments)
            {
                if (item.Id.HasValue && item.Id.Value > 0)
                {
                    _commentLogic.Update(new CommentBindingModel
                    {
                        Id = item.Id,
                        Text = item.Text,
                        PageNumber = item.PageNumber,
                        RemarksId = remarksId,
                        TemplateId = item.TemplateId
                    });
                }
                else
                {
                    _commentLogic.Create(new CommentBindingModel
                    {
                        Text = item.Text,
                        PageNumber = item.PageNumber,
                        RemarksId = remarksId,
                        TemplateId = item.TemplateId
                    });
                }
            }
        }

        private void DeleteOldAutoCheckComments(int remarksId)
        {
            var oldComments = _commentLogic.ReadList(new CommentSearchModel
            {
                RemarksId = remarksId
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.Text) &&
                        x.Text.StartsWith(AutoCheckPrefix, StringComparison.OrdinalIgnoreCase))
            .ToList();

            foreach (var comment in oldComments)
            {
                _commentLogic.Delete(comment.Id);
            }
        }

        private static string BuildAutoCheckCommentText(DocumentAutoCheckIssueModel issue)
        {
            var text = issue.Text?.Trim() ?? string.Empty;

            if (text.StartsWith(AutoCheckPrefix, StringComparison.OrdinalIgnoreCase))
                return text;

            var category = string.IsNullOrWhiteSpace(issue.Category)
                ? "Общее"
                : issue.Category.Trim();

            return $"[Автопроверка: {category}] {text}";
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

        private bool CanCurrentUserAccessWork(int workId)
        {
            if (IsCurrentUserAdmin())
                return true;

            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
                return false;

            return _workVersionLogic.ReadList(new WorkVersionSearchModel
            {
                WorkId = workId
            }).Any(x => x.CheckedByUserId == currentUserId.Value);
        }
    }
}
