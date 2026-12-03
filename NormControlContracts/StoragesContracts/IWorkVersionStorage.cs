using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IWorkVersionStorage
    {
        List<WorkVersionViewModel> GetFullList();
        List<WorkVersionViewModel> GetFilteredList(WorkVersionSearchModel model);
        WorkVersionViewModel? GetElement(int id);
        WorkVersionViewModel? GetLastVersion(int workId);
        WorkVersionViewModel? GetByFileHash(string fileHash);

        int Insert(WorkVersionBindingModel model);
        void SetRemarksId(int workVersionId, int remarksId);
    }
}
