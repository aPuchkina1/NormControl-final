using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class RemarksLogic : IRemarksLogic
    {
        private readonly IRemarksStorage _storage;

        public RemarksLogic(IRemarksStorage storage)
        {
            _storage = storage;
        }

        public List<RemarksViewModel> ReadList(RemarksSearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public RemarksViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public int Create(RemarksBindingModel model)
        {
            return _storage.Insert(model);
        }

        public void Update(RemarksBindingModel model)
        {
            _storage.Update(model);
        }

        public void Delete(int id)
        {
            _storage.Delete(id);
        }

        public void DeleteRange(List<int> ids)
        {
            _storage.DeleteRange(ids);
        }

        public void SetStatus(int id, string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Status is required", nameof(status));

            var remarks = _storage.GetElement(id);
            if (remarks == null)
                throw new InvalidOperationException("Remarks not found");

            _storage.Update(new RemarksBindingModel
            {
                Id = remarks.Id,
                Status = status.Trim()
            });
        }
    }
}
