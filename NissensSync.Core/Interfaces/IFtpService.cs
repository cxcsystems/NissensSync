using System;
namespace NissensSync.Core.Interfaces;

public interface IFtpService
{
    Task<Stream> DownloadFileAsync(CancellationToken ct = default);
}