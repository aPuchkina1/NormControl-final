using Microsoft.Extensions.Options;
using NormControlBusinessLogic.Configs;
using NormControlBusinessLogic.Interfaces;
using NormControlBusinessLogic.MailModels;
using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class ImportMailLogic : IImportMailLogic
    {
        private readonly IMailImportService _mailImportService;
        private readonly IProcessedMailRegistry _processedMailRegistry;
        private readonly IStudentStorage _studentStorage;
        private readonly IWorkStorage _workStorage;
        private readonly IWorkVersionStorage _workVersionStorage;
        private readonly IAppMailSender _appMailSender;
        private readonly FileStorageOptions _fileOptions;

        private const string NewStatus = "Новая";

        public ImportMailLogic(
            IMailImportService mailImportService,
            IProcessedMailRegistry processedMailRegistry,
            IStudentStorage studentStorage,
            IWorkStorage workStorage,
            IWorkVersionStorage workVersionStorage,
            IAppMailSender appMailSender,
            IOptions<FileStorageOptions> fileOptions)
        {
            _mailImportService = mailImportService;
            _processedMailRegistry = processedMailRegistry;
            _studentStorage = studentStorage;
            _workStorage = workStorage;
            _workVersionStorage = workVersionStorage;
            _appMailSender = appMailSender;
            _fileOptions = fileOptions.Value;
        }

        public ImportMailResultViewModel ImportFromDefaultMailbox(int checkedByUserId)
        {
            if (checkedByUserId <= 0)
                throw new InvalidOperationException("Не удалось определить преподавателя для импорта работ.");

            var result = new ImportMailResultViewModel();
            var messages = _mailImportService.LoadMessages(checkedByUserId);

            foreach (var message in messages)
            {
                var messageKey = BuildMessageKey(message, checkedByUserId);

                if (_processedMailRegistry.IsProcessed(messageKey))
                {
                    result.Messages.Add(BuildResultMessage(
                        message,
                        "Письмо уже было обработано ранее и пропущено."));
                    continue;
                }

                var messageProcessedSuccessfully = false;

                try
                {
                    result.ProcessedMessagesCount++;

                    if (message.Attachments == null || message.Attachments.Count == 0)
                    {
                        result.SkippedMessagesCount++;
                        var reason = "В письме не найден PDF-файл.";
                        result.Messages.Add(BuildResultMessage(message, reason));
                        TrySendSkipReply(message, reason, result, checkedByUserId);

                        messageProcessedSuccessfully = true;
                        continue;
                    }

                    foreach (var attachment in message.Attachments)
                    {
                        try
                        {
                            var fullName = ExtractFullName(message);
                            if (string.IsNullOrWhiteSpace(fullName))
                            {
                                SkipFile(result, message, attachment.FileName, "Не найдено ФИО.", checkedByUserId);
                                continue;
                            }

                            var groupName = ExtractGroupName(message);
                            if (string.IsNullOrWhiteSpace(groupName))
                            {
                                SkipFile(result, message, attachment.FileName, "Не найдена группа.", checkedByUserId);
                                continue;
                            }

                            var workSubject = ExtractWorkSubject(message);
                            if (string.IsNullOrWhiteSpace(workSubject))
                            {
                                SkipFile(result, message, attachment.FileName, "Не найдена тема работы.", checkedByUserId);
                                continue;
                            }

                            var fileHash = ComputeHash(attachment.Content);
                            var existingVersion = _workVersionStorage.GetByFileHash(fileHash);
                            if (existingVersion != null)
                            {
                                SkipFile(result, message, attachment.FileName, "Такой PDF уже был загружен ранее.", checkedByUserId);
                                continue;
                            }

                            var normalizedFullName = NormalizeFullName(fullName);
                            var normalizedGroupName = NormalizeGroup(groupName);
                            var normalizedEmail = NormalizeEmail(message.FromEmail);

                            var studentId = GetOrCreateStudent(
                                normalizedFullName,
                                normalizedGroupName,
                                normalizedEmail);

                            var work = GetOrCreateWork(studentId, workSubject);
                            var savedFileName = SavePdfFile(attachment.FileName, attachment.Content);
                            var lastVersion = _workVersionStorage.GetLastVersion(work.Id);

                            _workVersionStorage.Insert(new WorkVersionBindingModel
                            {
                                WorkId = work.Id,
                                CheckedByUserId = checkedByUserId,
                                VersionNo = lastVersion != null ? lastVersion.VersionNo + 1 : 1,
                                PdfPath = savedFileName,
                                UploadedAt = message.Date == default ? DateTime.Now : message.Date,
                                FileHash = fileHash
                            });

                            if (!string.Equals(work.Status, NewStatus, StringComparison.OrdinalIgnoreCase))
                            {
                                _workStorage.Update(new WorkBindingModel
                                {
                                    Id = work.Id,
                                    StudentId = work.StudentId,
                                    Subject = work.Subject,
                                    Year = work.Year,
                                    Status = NewStatus
                                });

                                work.Status = NewStatus;
                            }

                            result.ImportedFilesCount++;
                            result.Messages.Add(BuildResultMessage(
                                message,
                                $"Файл успешно импортирован: {attachment.FileName}"));
                        }
                        catch (Exception ex)
                        {
                            result.SkippedFilesCount++;
                            var reason = $"Не удалось обработать файл \"{attachment.FileName}\": {ex.Message}";
                            result.Messages.Add(BuildResultMessage(message, reason));
                        }
                    }

                    messageProcessedSuccessfully = true;
                }
                finally
                {
                    if (messageProcessedSuccessfully)
                    {
                        try
                        {
                            _processedMailRegistry.MarkProcessed(messageKey);
                            result.Messages.Add(BuildResultMessage(
                                message,
                                "Письмо отмечено как обработанное в локальном реестре."));
                        }
                        catch (Exception ex)
                        {
                            result.Messages.Add(BuildResultMessage(
                                message,
                                $"Письмо обработано, но не удалось сохранить его в локальном реестре: {ex.Message}"));
                        }
                    }
                }
            }

            return result;
        }

        private void SkipFile(
            ImportMailResultViewModel result,
            ImportedMailMessageModel message,
            string fileName,
            string reason,
            int checkedByUserId)
        {
            result.SkippedFilesCount++;
            result.Messages.Add(BuildResultMessage(message, $"{reason} Файл: {fileName}"));
            TrySendSkipReply(message, reason, result, checkedByUserId);
        }

        private string BuildResultMessage(ImportedMailMessageModel message, string reason)
        {
            var from = string.IsNullOrWhiteSpace(message.FromEmail) ? "неизвестный отправитель" : message.FromEmail;
            var subject = string.IsNullOrWhiteSpace(message.Subject) ? "без темы" : message.Subject;
            return $"[{from}] {subject} — {reason}";
        }

        private static string BuildMessageKey(ImportedMailMessageModel message, int checkedByUserId)
        {
            if (!string.IsNullOrWhiteSpace(message.MessageId))
                return $"USER:{checkedByUserId}:MID:{message.MessageId.Trim()}";

            return string.Join("|", new[]
            {
                $"USER:{checkedByUserId}",
                "FALLBACK",
                message.FromEmail?.Trim().ToLowerInvariant() ?? string.Empty,
                message.Subject?.Trim().ToLowerInvariant() ?? string.Empty,
                message.Date.ToString("O")
            });
        }

        private int GetOrCreateStudent(string fullName, string groupName, string email)
        {
            var student = _studentStorage.GetElementByEmailAndGroup(email, groupName);

            if (student == null)
            {
                return _studentStorage.Insert(new StudentBindingModel
                {
                    FullName = fullName,
                    GroupName = groupName,
                    Email = email
                });
            }

            if (!string.Equals(student.FullName, fullName, StringComparison.Ordinal))
            {
                _studentStorage.Update(new StudentBindingModel
                {
                    Id = student.Id,
                    FullName = fullName,
                    GroupName = student.GroupName,
                    Email = student.Email
                });
            }

            return student.Id;
        }

        private WorkViewModel GetOrCreateWork(int studentId, string subject)
        {
            var existingWork = _workStorage.GetElementByStudentId(studentId);

            if (existingWork != null)
            {
                if (!string.Equals(existingWork.Subject, subject, StringComparison.Ordinal))
                {
                    _workStorage.Update(new WorkBindingModel
                    {
                        Id = existingWork.Id,
                        StudentId = existingWork.StudentId,
                        Subject = subject,
                        Year = existingWork.Year,
                        Status = NewStatus
                    });

                    existingWork.Subject = subject;
                    existingWork.Status = NewStatus;
                }

                return existingWork;
            }

            var workId = _workStorage.Insert(new WorkBindingModel
            {
                StudentId = studentId,
                Subject = subject,
                Year = DateTime.Now.Year,
                Status = NewStatus
            });

            var createdWork = _workStorage.GetElement(workId);
            if (createdWork == null)
                throw new InvalidOperationException("Не удалось создать работу.");

            return createdWork;
        }

        private string SavePdfFile(string originalFileName, byte[] content)
        {
            var pdfFolder = _fileOptions.PdfFolderPath;

            if (string.IsNullOrWhiteSpace(pdfFolder))
                throw new InvalidOperationException("Не настроен путь для сохранения PDF-файлов.");

            if (!Directory.Exists(pdfFolder))
                Directory.CreateDirectory(pdfFolder);

            var safeFileName = SanitizeFileName(originalFileName);
            var uniqueFileName = GetUniqueFileName(pdfFolder, safeFileName);
            var fullPath = Path.Combine(pdfFolder, uniqueFileName);

            File.WriteAllBytes(fullPath, content);

            return uniqueFileName;
        }

        private static string GetUniqueFileName(string folderPath, string fileName)
        {
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);

            var candidate = fileName;
            var counter = 2;

            while (File.Exists(Path.Combine(folderPath, candidate)))
            {
                candidate = $"{nameWithoutExtension}_{counter}{extension}";
                counter++;
            }

            return candidate;
        }

        private static string SanitizeFileName(string fileName)
        {
            var name = string.IsNullOrWhiteSpace(fileName) ? "document.pdf" : fileName.Trim();

            foreach (var invalidChar in Path.GetInvalidFileNameChars())
                name = name.Replace(invalidChar, '_');

            if (!name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                name += ".pdf";

            return name;
        }

        private static string ComputeHash(byte[] content)
        {
            using var sha256 = SHA256.Create();
            var hashBytes = sha256.ComputeHash(content);
            return Convert.ToHexString(hashBytes);
        }

        private static string ExtractFullName(ImportedMailMessageModel message)
        {
            return ExtractFieldValue(message.BodyText, "ФИО");
        }

        private static string ExtractGroupName(ImportedMailMessageModel message)
        {
            return ExtractFieldValue(message.BodyText, "Группа");
        }

        private static string ExtractWorkSubject(ImportedMailMessageModel message)
        {
            var bodySubject = ExtractFieldValue(message.BodyText, "Тема");
            if (!string.IsNullOrWhiteSpace(bodySubject))
                return bodySubject;

            return message.Subject?.Trim() ?? string.Empty;
        }

        private static string ExtractFieldValue(string? text, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var pattern = $@"{fieldName}\s*:\s*(.+)";
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);

            if (!match.Success)
                return string.Empty;

            return match.Groups[1].Value.Trim();
        }

        private static string NormalizeFullName(string fullName)
        {
            return Regex.Replace(fullName.Trim(), @"\s+", " ");
        }

        private static string NormalizeGroup(string groupName)
        {
            return Regex.Replace(groupName.Trim().ToUpper(), @"\s+", "");
        }

        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToLower();
        }

        private void TrySendSkipReply(
            ImportedMailMessageModel message,
            string reason,
            ImportMailResultViewModel result,
            int checkedByUserId)
        {
            if (string.IsNullOrWhiteSpace(message.FromEmail))
            {
                result.Messages.Add(BuildResultMessage(
                    message,
                    $"Автоответ не отправлен: не удалось определить адрес получателя. Причина для ответа: {reason}"));
                return;
            }

            try
            {
                SendSkipReply(message.FromEmail, message.Subject, reason, checkedByUserId);
                result.Messages.Add(BuildResultMessage(
                    message,
                    $"Автоответ успешно отправлен. Причина: {reason}"));
            }
            catch (Exception ex)
            {
                result.Messages.Add(BuildResultMessage(
                    message,
                    $"Не удалось отправить автоответ: {ex.Message}"));
            }
        }

        private void SendSkipReply(string toEmail, string originalSubject, string reason, int checkedByUserId)
        {
            var subject = string.IsNullOrWhiteSpace(originalSubject)
                ? "Re: Письмо в систему нормоконтроля"
                : "Re: " + originalSubject;

            var body = string.Join(Environment.NewLine, new[]
            {
                "Здравствуйте!",
                "",
                "Ваше письмо не было принято системой нормоконтроля.",
                "",
                $"Причина: {reason}",
                "",
                "Пожалуйста, исправьте указанную проблему и отправьте письмо повторно.",
                "",
                "Требования к письму:",
                "1. Должна быть прикреплена пояснительная записка ВКР в формате PDF",
                "2. Тело письма должно содержать следующие данные:",
                "   ФИО: <ФИО студента полностью>",
                "   Группа: <Группа студента (например, ПИбд-41)>",
                "   Тема: <Тема ВКР полностью без кавычек>",
                "",
                "С уважением,",
                "Система нормоконтроля"
            });

            _appMailSender.SendMessage(toEmail, subject, body, checkedByUserId);
        }
    }
}
