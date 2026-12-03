using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface ITemplateStorage
    {
        List<TemplateViewModel> GetFullList();
        List<TemplateViewModel> GetFilteredList(TemplateSearchModel model);
        TemplateViewModel? GetElement(int id);

        void Insert(TemplateBindingModel model);
        void Update(TemplateBindingModel model);
        void Delete(int id);
    }
}
