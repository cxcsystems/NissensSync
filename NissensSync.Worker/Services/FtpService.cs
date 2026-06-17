using FluentFTP;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NissensSync.Core.Interfaces;
using NissensSync.Worker.Configuration;

namespace NissensSync.Worker.Services;

public class FtpService : IFtpService
{
    private readonly NissensFtpConfig _config;
    private readonly ILogger<FtpService> _logger;

    public FtpService(IOptions<NissensFtpConfig> config, ILogger<FtpService> logger)
    {
        _config = config.Value;
        _logger = logger;
    }

    public async Task<Stream> DownloadFileAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Conectando al FTP {Host} para descargar {File}",
            _config.Host, _config.FilePath);

        var client = new AsyncFtpClient(_config.Host, _config.User, _config.Password, _config.Port);

        await client.Connect(ct);
        _logger.LogInformation("Conexión FTP establecida");

        var memoryStream = new MemoryStream();
        await client.DownloadStream(memoryStream, _config.FilePath, token: ct);

        await client.Disconnect(ct);

        _logger.LogInformation("Fichero descargado: {Bytes} bytes", memoryStream.Length);
        memoryStream.Position = 0;
        return memoryStream;
    }
}