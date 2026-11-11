namespace LmsPlatform.Application.Options;

public class EmailOptions
{
    public const string SectionName = "Email";

    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string FromName { get; set; } = null!;
    public string FromAddress { get; set; } = null!;
    public int MaxAttempts { get; set; } = 5;
    public int ChatEmailThrottleMinutes { get; set; } = 10;
}