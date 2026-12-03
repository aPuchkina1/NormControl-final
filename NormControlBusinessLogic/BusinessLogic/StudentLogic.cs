using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class StudentLogic : IStudentLogic
    {
        private readonly IStudentStorage _storage;

        public StudentLogic(IStudentStorage storage)
        {
            _storage = storage;
        }

        public List<StudentViewModel> ReadList(StudentSearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public StudentViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }
    }
}
