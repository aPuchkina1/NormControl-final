namespace NormControlBusinessLogic.Interfaces
{
    public interface ITableOfContentsChecker : IDocumentChecker
    {
    }

    public interface IBibliographyChecker : IDocumentChecker
    {
    }

    public interface IDocumentStructureChecker : IDocumentChecker
    {
    }

    public interface ITableAndFigureNumberingChecker : IDocumentChecker
    {
    }

    public interface ILogicalSequenceChecker : IDocumentChecker
    {
    }

    public interface IPageNumberingChecker : IDocumentChecker
    {
    }
}