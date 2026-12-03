using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface ITemplateLogic
    {
        List<TemplateViewModel> ReadList(TemplateSearchModel? model);
        TemplateViewModel? ReadElement(int id);

        void Create(TemplateBindingModel model);
        void Update(TemplateBindingModel model);
        void Delete(int id);
    }
}
