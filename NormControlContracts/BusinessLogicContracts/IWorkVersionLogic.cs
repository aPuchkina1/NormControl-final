using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IWorkVersionLogic
    {
        List<WorkVersionViewModel> ReadList(WorkVersionSearchModel? model);
        WorkVersionViewModel? ReadElement(int id);
        int EnsureRemarks(int workVersionId);
    }
}
