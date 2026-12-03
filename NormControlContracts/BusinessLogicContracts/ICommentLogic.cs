using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface ICommentLogic
    {
        List<CommentViewModel> ReadList(CommentSearchModel? model);
        CommentViewModel? ReadElement(int id);

        void Create(CommentBindingModel model);
        void Update(CommentBindingModel model);
        void Delete(int id);

        void ApplyTemplate(ApplyTemplateToCommentBindingModel model);
    }
}
