using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface ITemplateCategoryStorage
    {
        List<TemplateCategoryViewModel> GetFullList();
        List<TemplateCategoryViewModel> GetFilteredList(TemplateCategorySearchModel model);
        TemplateCategoryViewModel? GetElement(int id);

        void Insert(TemplateCategoryBindingModel model);
        void Update(TemplateCategoryBindingModel model);
        void Delete(int id);
    }
}
