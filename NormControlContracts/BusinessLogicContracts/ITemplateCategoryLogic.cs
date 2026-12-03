using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface ITemplateCategoryLogic
    {
        List<TemplateCategoryViewModel> ReadList(TemplateCategorySearchModel? model);
        TemplateCategoryViewModel? ReadElement(int id);

        void Create(TemplateCategoryBindingModel model);
        void Update(TemplateCategoryBindingModel model);
        void Delete(int id);
    }
}
