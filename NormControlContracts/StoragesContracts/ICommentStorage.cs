using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.ViewModels;

namespace NormControlContracts.StoragesContracts
{
    public interface ICommentStorage
    {
        List<CommentViewModel> GetFullList();
        List<CommentViewModel> GetFilteredList(CommentSearchModel model);
        CommentViewModel? GetElement(int id);

        void Insert(CommentBindingModel model);
        void Update(CommentBindingModel model);
        void Delete(int id);
    }
}
