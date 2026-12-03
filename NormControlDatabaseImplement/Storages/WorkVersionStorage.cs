using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class WorkVersionStorage : IWorkVersionStorage
    {
        private readonly NormControlDbContext _context;

        public WorkVersionStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<WorkVersionViewModel> GetFullList()
        {
            return _context.WorkVersions
                .AsNoTracking()
                .OrderByDescending(x => x.UploadedAt)
                .Select(x => new WorkVersionViewModel
                {
                    Id = x.Id,
                    WorkId = x.WorkId,
                    VersionNo = x.VersionNo,
                    PdfPath = x.PdfPath,
                    CheckedByUserId = x.CheckedByUserId,
                    UploadedAt = x.UploadedAt,
                    CheckedAt = x.CheckedAt,
                    RemarksId = x.RemarksId,
                    FileHash = x.FileHash
                })
                .ToList();
        }

        public List<WorkVersionViewModel> GetFilteredList(WorkVersionSearchModel model)
        {
            var query = _context.WorkVersions.AsNoTracking().AsQueryable();

            if (model.WorkId.HasValue)
                query = query.Where(x => x.WorkId == model.WorkId.Value);

            if (!string.IsNullOrEmpty(model.PdfPath))
                query = query.Where(x => x.PdfPath == model.PdfPath);

            if (model.VersionNo.HasValue)
                query = query.Where(x => x.VersionNo == model.VersionNo.Value);

            if (model.CheckedByUserId.HasValue)
                query = query.Where(x => x.CheckedByUserId == model.CheckedByUserId.Value);

            if (model.HasRemarks.HasValue)
                query = model.HasRemarks.Value
                    ? query.Where(x => x.RemarksId != null)
                    : query.Where(x => x.RemarksId == null);

            return query
                .OrderByDescending(x => x.UploadedAt)
                .Select(x => new WorkVersionViewModel
                {
                    Id = x.Id,
                    WorkId = x.WorkId,
                    VersionNo = x.VersionNo,
                    PdfPath = x.PdfPath,
                    CheckedByUserId = x.CheckedByUserId,
                    UploadedAt = x.UploadedAt,
                    CheckedAt = x.CheckedAt,
                    RemarksId = x.RemarksId,
                    FileHash = x.FileHash
                })
                .ToList();
        }

        public WorkVersionViewModel? GetElement(int id)
        {
            return _context.WorkVersions
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new WorkVersionViewModel
                {
                    Id = x.Id,
                    WorkId = x.WorkId,
                    VersionNo = x.VersionNo,
                    PdfPath = x.PdfPath,
                    CheckedByUserId = x.CheckedByUserId,
                    UploadedAt = x.UploadedAt,
                    CheckedAt = x.CheckedAt,
                    RemarksId = x.RemarksId,
                    FileHash = x.FileHash
                })
                .FirstOrDefault();
        }

        public WorkVersionViewModel? GetLastVersion(int workId)
        {
            return _context.WorkVersions
                .AsNoTracking()
                .Where(x => x.WorkId == workId)
                .OrderByDescending(x => x.VersionNo)
                .ThenByDescending(x => x.UploadedAt)
                .Select(x => new WorkVersionViewModel
                {
                    Id = x.Id,
                    WorkId = x.WorkId,
                    VersionNo = x.VersionNo,
                    PdfPath = x.PdfPath,
                    CheckedByUserId = x.CheckedByUserId,
                    UploadedAt = x.UploadedAt,
                    CheckedAt = x.CheckedAt,
                    RemarksId = x.RemarksId,
                    FileHash = x.FileHash
                })
                .FirstOrDefault();
        }

        public WorkVersionViewModel? GetByFileHash(string fileHash)
        {
            if (string.IsNullOrWhiteSpace(fileHash))
                return null;

            var normalizedHash = fileHash.Trim();

            return _context.WorkVersions
                .AsNoTracking()
                .Where(x => x.FileHash == normalizedHash)
                .Select(x => new WorkVersionViewModel
                {
                    Id = x.Id,
                    WorkId = x.WorkId,
                    VersionNo = x.VersionNo,
                    PdfPath = x.PdfPath,
                    CheckedByUserId = x.CheckedByUserId,
                    UploadedAt = x.UploadedAt,
                    CheckedAt = x.CheckedAt,
                    RemarksId = x.RemarksId,
                    FileHash = x.FileHash
                })
                .FirstOrDefault();
        }

        public int Insert(WorkVersionBindingModel model)
        {
            if (model.WorkId <= 0)
                throw new ArgumentException("WorkId is required", nameof(model));

            if (model.VersionNo <= 0)
                throw new ArgumentException("VersionNo is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.PdfPath))
                throw new ArgumentException("PdfPath is required", nameof(model));

            var entity = new Models.WorkVersion
            {
                WorkId = model.WorkId,
                CheckedByUserId = model.CheckedByUserId,
                RemarksId = model.RemarksId,
                VersionNo = model.VersionNo,
                PdfPath = model.PdfPath.Trim(),
                UploadedAt = model.UploadedAt,
                CheckedAt = model.CheckedAt,
                FileHash = string.IsNullOrWhiteSpace(model.FileHash) ? null : model.FileHash.Trim()
            };

            _context.WorkVersions.Add(entity);
            _context.SaveChanges();

            return entity.Id;
        }

        public void SetRemarksId(int workVersionId, int remarksId)
        {
            var entity = _context.WorkVersions.FirstOrDefault(x => x.Id == workVersionId);
            if (entity is null)
                throw new InvalidOperationException("WorkVersion not found");

            entity.RemarksId = remarksId;
            _context.SaveChanges();
        }
    }
}
