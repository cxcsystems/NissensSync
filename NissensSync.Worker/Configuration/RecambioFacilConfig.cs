namespace NissensSync.Worker.Configuration;

public class RecambioFacilConfig
{
    public const string Section = "RecambioFacil";

    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int BatchSize { get; set; } = 100;
    public int DelayBetweenBatchesMs { get; set; } = 500;
}