using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class TemplateLogic : ITemplateLogic
    {
        private readonly ITemplateStorage _storage;

        public TemplateLogic(ITemplateStorage storage)
        {
            _storage = storage;
        }

        public List<TemplateViewModel> ReadList(TemplateSearchModel? model)
        {
            return model is null ? _storage.GetFullList() : _storage.GetFilteredList(model);
        }

        public TemplateViewModel? ReadElement(int id)
        {
            return _storage.GetElement(id);
        }

        public void Create(TemplateBindingModel model)
        {
            _storage.Insert(model);
        }

        public void Update(TemplateBindingModel model)
        {
            _storage.Update(model);
        }

        public void Delete(int id)
        {
            _storage.Delete(id);
        }
    }
}
