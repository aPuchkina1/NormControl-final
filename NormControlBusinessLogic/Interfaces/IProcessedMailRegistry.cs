namespace NormControlBusinessLogic.Interfaces
{
    public interface IProcessedMailRegistry
    {
        bool IsProcessed(string key);
        void MarkProcessed(string key);
    }
}
