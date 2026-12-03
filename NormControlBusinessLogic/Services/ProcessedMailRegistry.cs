using Microsoft.Extensions.Options;
using NormControlBusinessLogic.Configs;
using NormControlBusinessLogic.Interfaces;
using NormControlBusinessLogic.MailModels;
using System.Text.Json;

namespace NormControlBusinessLogic.Services
{
    public class ProcessedMailRegistry : IProcessedMailRegistry
    {
        private static readonly object Locker = new();

        private readonly ProcessedMailRegistryOptions _options;

        public ProcessedMailRegistry(IOptions<ProcessedMailRegistryOptions> options)
        {
            _options = options.Value;
        }

        public bool IsProcessed(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return false;

            lock (Locker)
            {
                var items = ReadAll();
                return items.Any(x => string.Equals(x.Key, key, StringComparison.Ordinal));
            }
        }

        public void MarkProcessed(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException("Нельзя сохранить пустой ключ письма.");

            lock (Locker)
            {
                var items = ReadAll();

                if (!items.Any(x => string.Equals(x.Key, key, StringComparison.Ordinal)))
                {
                    items.Add(new ProcessedMailRecordModel
                    {
                        Key = key,
                        ProcessedAt = DateTime.Now
                    });
                }

                var maxItems = _options.MaxItems > 0 ? _options.MaxItems : 100;

                items = items
                    .OrderByDescending(x => x.ProcessedAt)
                    .Take(maxItems)
                    .OrderBy(x => x.ProcessedAt)
                    .ToList();

                WriteAll(items);
            }
        }

        private List<ProcessedMailRecordModel> ReadAll()
        {
            var path = GetFullPath();

            if (!File.Exists(path))
                return new List<ProcessedMailRecordModel>();

            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
                return new List<ProcessedMailRecordModel>();

            var items = JsonSerializer.Deserialize<List<ProcessedMailRecordModel>>(json);
            return items ?? new List<ProcessedMailRecordModel>();
        }

        private void WriteAll(List<ProcessedMailRecordModel> items)
        {
            var path = GetFullPath();
            var directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(items, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(path, json);
        }

        private string GetFullPath()
        {
            var path = _options.FilePath;

            if (string.IsNullOrWhiteSpace(path))
                path = "App_Data/processed-mails.json";

            if (Path.IsPathRooted(path))
                return path;

            return Path.Combine(AppContext.BaseDirectory, path);
        }
    }
}
