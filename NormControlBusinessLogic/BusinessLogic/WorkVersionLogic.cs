using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class WorkVersionLogic : IWorkVersionLogic
    {
        private readonly IWorkVersionStorage _workVersionStorage;
        private readonly IRemarksStorage _remarksStorage;

        private const string DraftRemarksStatus = "Черновик";

        public WorkVersionLogic(IWorkVersionStorage workVersionStorage, IRemarksStorage remarksStorage)
        {
            _workVersionStorage = workVersionStorage;
            _remarksStorage = remarksStorage;
        }

        public List<WorkVersionViewModel> ReadList(WorkVersionSearchModel? model)
        {
            return model is null ? _workVersionStorage.GetFullList() : _workVersionStorage.GetFilteredList(model);
        }

        public WorkVersionViewModel? ReadElement(int id)
        {
            return _workVersionStorage.GetElement(id);
        }

        public int EnsureRemarks(int workVersionId)
        {
            var version = _workVersionStorage.GetElement(workVersionId);
            if (version is null)
                throw new InvalidOperationException("WorkVersion not found");

            if (version.RemarksId.HasValue)
                return version.RemarksId.Value;

            var remarksId = _remarksStorage.Insert(new RemarksBindingModel
            {
                Status = DraftRemarksStatus
            });

            _workVersionStorage.SetRemarksId(workVersionId, remarksId);

            return remarksId;
        }
    }
}
