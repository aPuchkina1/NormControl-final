using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IRemarksStorage
    {
        List<RemarksViewModel> GetFullList();
        List<RemarksViewModel> GetFilteredList(RemarksSearchModel model);
        RemarksViewModel? GetElement(int id);

        int Insert(RemarksBindingModel model);
        void Update(RemarksBindingModel model);
        void Delete(int id);
        void DeleteRange(List<int> ids);
    }
}
