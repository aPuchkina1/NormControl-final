using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class TemplateCategoryLogic : ITemplateCategoryLogic
    {
        private readonly ITemplateCategoryStorage _storage;

        public TemplateCategoryLogic(ITemplateCategoryStorage storage)
        {
            _storage = storage;
        }

        public List<TemplateCategoryViewModel> ReadList(TemplateCategorySearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public TemplateCategoryViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public void Create(TemplateCategoryBindingModel model)
        {
            _storage.Insert(model);
        }

        public void Update(TemplateCategoryBindingModel model)
        {
            _storage.Update(model);
        }

        public void Delete(int id)
        {
            _storage.Delete(id);
        }
    }
}
