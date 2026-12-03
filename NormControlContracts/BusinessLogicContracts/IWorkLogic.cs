using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IWorkLogic
    {
        List<WorkViewModel> ReadList(WorkSearchModel? model);
        WorkViewModel? ReadElement(int id);
        void SetStatus(int id, string status);
    }
}
