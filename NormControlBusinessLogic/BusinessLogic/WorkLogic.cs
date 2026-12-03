using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class WorkLogic : IWorkLogic
    {
        private readonly IWorkStorage _storage;

        public WorkLogic(IWorkStorage storage)
        {
            _storage = storage;
        }

        public List<WorkViewModel> ReadList(WorkSearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public WorkViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public void SetStatus(int id, string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Status is required", nameof(status));

            var work = _storage.GetElement(id);
            if (work == null)
                throw new InvalidOperationException("Work not found");

            _storage.Update(new WorkBindingModel
            {
                Id = work.Id,
                StudentId = work.StudentId,
                Subject = work.Subject,
                Year = work.Year,
                Status = status.Trim()
            });
        }
    }
}
