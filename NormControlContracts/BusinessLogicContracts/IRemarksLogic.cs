using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IRemarksLogic
    {
        List<RemarksViewModel> ReadList(RemarksSearchModel? model);
        RemarksViewModel? ReadElement(int id);

        int Create(RemarksBindingModel model);
        void Update(RemarksBindingModel model);
        void Delete(int id);
        void DeleteRange(List<int> ids);

        void SetStatus(int id, string status);
    }
}
