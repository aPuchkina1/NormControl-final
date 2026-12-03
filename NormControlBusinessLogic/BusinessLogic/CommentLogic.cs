using NormControlContracts.BindingModels;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlBusinessLogic.BusinessLogic
{
    public class CommentLogic : ICommentLogic
    {
        private readonly ICommentStorage _commentStorage;
        private readonly ITemplateStorage _templateStorage;

        public CommentLogic(ICommentStorage commentStorage, ITemplateStorage templateStorage)
        {
            _commentStorage = commentStorage;
            _templateStorage = templateStorage;
        }

        public List<CommentViewModel> ReadList(CommentSearchModel? model)
        {
            return model is null ? _commentStorage.GetFullList() : _commentStorage.GetFilteredList(model);
        }

        public CommentViewModel? ReadElement(int id)
        {
            return _commentStorage.GetElement(id);
        }

        public void Create(CommentBindingModel model)
        {
            _commentStorage.Insert(model);
        }

        public void Update(CommentBindingModel model)
        {
            _commentStorage.Update(model);
        }

        public void Delete(int id)
        {
            _commentStorage.Delete(id);
        }

        public void ApplyTemplate(ApplyTemplateToCommentBindingModel model)
        {
            var comment = _commentStorage.GetElement(model.CommentId);
            if (comment is null)
                throw new InvalidOperationException("Comment not found");

            if (model.TemplateId is null)
            {
                _commentStorage.Update(new CommentBindingModel
                {
                    Id = comment.Id,
                    Text = comment.Text,
                    PageNumber = comment.PageNumber == 0 ? null : comment.PageNumber,
                    RemarksId = comment.RemarksId,
                    TemplateId = null
                });
                return;
            }

            var template = _templateStorage.GetElement(model.TemplateId.Value);
            if (template is null)
                throw new InvalidOperationException("Template not found");

            _commentStorage.Update(new CommentBindingModel
            {
                Id = comment.Id,
                Text = template.Body,
                PageNumber = comment.PageNumber == 0 ? null : comment.PageNumber,
                RemarksId = comment.RemarksId,
                TemplateId = template.Id
            });
        }
    }
}
