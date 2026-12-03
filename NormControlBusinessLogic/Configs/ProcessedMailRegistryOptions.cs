namespace NormControlBusinessLogic.Configs
{
    public class ProcessedMailRegistryOptions
    {
        public string FilePath { get; set; } = "App_Data/processed-mails.json";
        public int MaxItems { get; set; } = 100;
    }
}
