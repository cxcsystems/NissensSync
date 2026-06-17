namespace NissensSync.Worker.Configuration;

public class NissensFtpConfig
{
    public const string Section = "Ftp";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 21;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int SyncHourUtc { get; set; } = 5;
}