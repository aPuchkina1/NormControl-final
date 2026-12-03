using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface IStudentStorage
    {
        List<StudentViewModel> GetFullList();
        List<StudentViewModel> GetFilteredList(StudentSearchModel model);
        StudentViewModel? GetElement(int id);
        StudentViewModel? GetElementByEmailAndGroup(string email, string groupName);

        int Insert(StudentBindingModel model);
        void Update(StudentBindingModel model);
    }
}
