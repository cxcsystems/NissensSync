using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NissensSync.Core.Interfaces;
using NissensSync.Core.Models;
using NissensSync.Worker.Configuration;
using NissensSync.Worker.Services;

namespace NissensSync.Worker.Workers;

public class StockSyncWorker : BackgroundService
{
    private readonly IFtpService _ftp;
    private readonly ICsvParserService _parser;
    private readonly IStockMapperService _mapper;
    private readonly IRecambioFacilClient _rfClient;
    private readonly ISyncStateService _stateService;
    private readonly EmailNotificationService _emailService;
    private readonly NissensFtpConfig _ftpConfig;
    private readonly ILogger<StockSyncWorker> _logger;

    public StockSyncWorker(
        IFtpService ftp,
        ICsvParserService parser,
        IStockMapperService mapper,
        IRecambioFacilClient rfClient,
        ISyncStateService stateService,
        EmailNotificationService emailService,
        IOptions<NissensFtpConfig> ftpConfig,
        ILogger<StockSyncWorker> logger)
    {
        _ftp = ftp;
        _parser = parser;
        _mapper = mapper;
        _rfClient = rfClient;
        _stateService = stateService;
        _emailService = emailService;
        _ftpConfig = ftpConfig.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NissensSync iniciado. Sincronización diaria a las {Hour}:00 UTC",
            _ftpConfig.SyncHourUtc);

        await RunSyncAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = CalculateDelayUntilNextRun();
            _logger.LogInformation("Próxima sincronización en {Hours:F1} horas ({Time} UTC)",
                delay.TotalHours, DateTime.UtcNow.Add(delay).ToString("yyyy-MM-dd HH:mm"));

            await Task.Delay(delay, stoppingToken);

            if (!stoppingToken.IsCancellationRequested)
                await RunSyncAsync(stoppingToken);
        }
    }

    private async Task RunSyncAsync(CancellationToken ct)
    {
        _logger.LogInformation("====== INICIO SYNC {Time} ======", DateTime.UtcNow.ToString("s"));
        var state = new SyncState { ExecutedAt = DateTime.UtcNow };
        var totalSent = 0;
        var totalDeleted = 0;

        try
        {
            // 1. Descargar fichero del FTP
            await using var stream = await _ftp.DownloadFileAsync(ct);

            // 2. Comprobar si el fichero ha cambiado
            var changed = await _stateService.HasFileChangedAsync(stream, ct);
            if (!changed)
            {
                _logger.LogInformation("Fichero sin cambios. Sync omitido.");
                state.Success = true;
                state.FileHash = "unchanged";
                state.ItemsSynced = 0;
                await _stateService.SaveResultAsync(state, ct);
                return;
            }

            // 3. Parsear CSV
            var records = _parser.Parse(stream);
            _logger.LogInformation("Registros parseados: {Count}", records.Count);

            // 4. Filtrar registros válidos
            var validRecords = records
                .Where(r => !string.IsNullOrWhiteSpace(r.PartNumber))
                .ToList();

            // 5. Cargar hashes locales (SQLite)
            var localHashes = await _stateService.GetAllHashesAsync(ct);
            _logger.LogInformation("Hashes locales cargados: {Count}", localHashes.Count);

            // 6. Detectar artículos que han cambiado o son nuevos
            var toProcess = validRecords
                .Where(r =>
                {
                    var newHash = SyncStateService.ComputeItemHash(r.PartNumber, r.Stock, r.GrossPrice);
                    return !localHashes.TryGetValue(r.PartNumber, out var oldHash) || oldHash != newHash;
                })
                //.Take(200) // PRUEBA: quitar en producción
                .ToList();

            _logger.LogInformation("Artículos a procesar: {Count} de {Total}",
                toProcess.Count, validRecords.Count);

            if (toProcess.Count == 0)
            {
                _logger.LogInformation("Sin cambios en artículos individuales. Sync omitido.");
                state.Success = true;
                state.FileHash = ComputeQuickHash(records);
                state.ItemsSynced = 0;
                await _stateService.SaveResultAsync(state, ct);
                return;
            }

            // 7. Mapear solo los artículos que han cambiado
            var rfItems = _mapper.MapAll(toProcess);

            // 8. Resolver IdMarca una sola vez antes del bucle
            var idMarca = await _rfClient.ResolverIdMarcaAsync(ct);
            foreach (var item in rfItems)
                item.IdMarca = idMarca;

            _logger.LogInformation("IdMarca resuelto: {IdMarca}", idMarca);

            // 9. Sincronizar con RecambioFácil y actualizar hashes/tabla local
            var totalErrors = new List<string>();

            foreach (var (record, item) in toProcess.Zip(rfItems))
            {
                try
                {
                    if (record.Stock <= 0)
                    {
                        var deleted = await _rfClient.DeleteItemAsync(item.Referencia, ct);

                        if (deleted)
                        {
                            await _stateService.RemoveItemAsync(record.PartNumber, ct);
                            totalDeleted++;

                            if ((totalSent + totalDeleted) % 100 == 0)
                                _logger.LogInformation("Progreso: {Sent} sync / {Deleted} bajas de {Total}",
                                    totalSent, totalDeleted, toProcess.Count);
                        }
                        else
                        {
                            totalErrors.Add($"Art. {item.Referencia}: fallo en DELETE (stock=0)");
                        }
                    }
                    else
                    {
                        var exists = await _rfClient.ExistsAsync(item.Referencia, ct);
                        var ok = exists
                            ? await _rfClient.UpdateItemAsync(item, ct)
                            : await _rfClient.InsertItemAsync(item, ct);

                        if (ok)
                        {
                            totalSent++;
                            var newHash = SyncStateService.ComputeItemHash(
                                record.PartNumber, record.Stock, record.GrossPrice);
                            await _stateService.UpsertItemAsync(record.PartNumber, newHash, ct);

                            if ((totalSent + totalDeleted) % 100 == 0)
                                _logger.LogInformation("Progreso: {Sent} sync / {Deleted} bajas de {Total}",
                                    totalSent, totalDeleted, toProcess.Count);
                        }
                        else
                        {
                            totalErrors.Add($"Art. {item.Referencia}: fallo en {(exists ? "PUT" : "POST")}");
                        }
                    }

                    await Task.Delay(100, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Excepción en artículo {Ref}", item.Referencia);
                    totalErrors.Add($"Art. {item.Referencia}: {ex.Message}");
                }
            }

            state.Success = !totalErrors.Any();
            state.ItemsSynced = totalSent + totalDeleted;
            state.FileHash = ComputeQuickHash(records);
            state.ErrorMessage = totalErrors.Any()
                ? string.Join(" | ", totalErrors.Take(5))
                : null;

            if (state.Success)
                _logger.LogInformation("Sync completado: {Items} altas/modificaciones, {Deleted} bajas por stock=0",
                    totalSent, totalDeleted);
            else
                _logger.LogWarning("Sync con errores: {Count} errores", totalErrors.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error crítico en sync");
            state.Success = false;
            state.ErrorMessage = ex.Message;
        }
        finally
        {
            await _stateService.SaveResultAsync(state, ct);
            await _emailService.SendSyncSummaryAsync(state, totalSent, totalDeleted, ct);
            _logger.LogInformation("====== FIN SYNC ======");
        }
    }

    private TimeSpan CalculateDelayUntilNextRun()
    {
        var now = DateTime.UtcNow;
        var nextRun = now.Date.AddHours(_ftpConfig.SyncHourUtc);

        if (nextRun <= now)
            nextRun = nextRun.AddDays(1);

        return nextRun - now;
    }

    private static string ComputeQuickHash(IReadOnlyList<NissensRecord> records) =>
        Convert.ToHexString(
            System.Security.Cryptography.MD5.HashData(
                System.Text.Encoding.UTF8.GetBytes(
                    string.Join("|", records.Select(r => $"{r.PartNumber}:{r.Stock}")))));
}