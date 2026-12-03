using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IStudentLogic
    {
        List<StudentViewModel> ReadList(StudentSearchModel? model);
        StudentViewModel? ReadElement(int id);
    }
}
