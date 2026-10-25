namespace LmsPlatform.Application.Options;

public class StorageOptions
{
    public const string SectionName = "Storage";

    public string PublicRoot { get; set; } = "wwwroot/uploads";
    public string PrivateRoot { get; set; } = "App_Data/private";
}