using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IWorkStorage
    {
        List<WorkViewModel> GetFullList();
        List<WorkViewModel> GetFilteredList(WorkSearchModel model);
        WorkViewModel? GetElement(int id);
        WorkViewModel? GetElementByStudentId(int studentId);

        int Insert(WorkBindingModel model);
        void Update(WorkBindingModel model);
    }
}
