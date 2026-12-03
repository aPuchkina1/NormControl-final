using NormControlContracts.ViewModels;

namespace NormControlContracts.BusinessLogicContracts
{
    public interface IImportMailLogic
    {
        ImportMailResultViewModel ImportFromDefaultMailbox(int checkedByUserId);
    }
}
