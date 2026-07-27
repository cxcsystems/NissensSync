using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NissensSync.Core.Interfaces;
using NissensSync.Core.Models;
using NissensSync.Worker.Configuration;

namespace NissensSync.Worker.Services;

public class RecambioFacilClient : IRecambioFacilClient
{
    private readonly HttpClient _http;
    private readonly RecambioFacilConfig _config;
    private readonly ILogger<RecambioFacilClient> _logger;
    private const int IdCliente = 133787;
    private const string NombreMarcaNissens = "NISSENS";

    private int _idMarcaNissens = 145;

    public RecambioFacilClient(
        HttpClient http,
        IOptions<RecambioFacilConfig> config,
        ILogger<RecambioFacilClient> logger)
    {
        _http = http;
        _config = config.Value;
        _logger = logger;
    }

    public async Task<string> GetMarcasAsync(CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/IAM/marcas?idcliente={IdCliente}", ct);
        return await response.Content.ReadAsStringAsync(ct);
    }

    public async Task<bool> ExistsAsync(string partNumber, CancellationToken ct = default)
    {
        var response = await _http.GetAsync(
            $"/IAM/{partNumber}?idcliente={IdCliente}", ct);

        if (response.StatusCode == HttpStatusCode.OK)
            return true;

        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        var body = await response.Content.ReadAsStringAsync(ct);
        _logger.LogWarning("GET /IAM/{PartNumber} devolvió HTTP {Code}: {Body}",
            partNumber, (int)response.StatusCode, body);
        return false;
    }

    public async Task<bool> UpdateItemAsync(RfStockItem item, CancellationToken ct = default)
    {
        var response = await _http.PutAsJsonAsync(
            $"/IAM?idcliente={IdCliente}", item, ct);

        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);
        _logger.LogError("PUT /IAM {Ref}: HTTP {Code} — {Body}",
            item.Referencia, (int)response.StatusCode, body);
        return false;
    }

    public async Task<bool> InsertItemAsync(RfStockItem item, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync(
            $"/IAM?idcliente={IdCliente}", item, ct);

        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);

        // Si ya existe, intentar actualizar via PUT
        if (response.StatusCode == HttpStatusCode.BadRequest &&
            body.Contains("ya esta insertada", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("POST /IAM {Ref}: ya existe, intentando PUT", item.Referencia);
            return await UpdateItemAsync(item, ct);
        }

        _logger.LogError("POST /IAM {Ref}: HTTP {Code} — {Body}",
            item.Referencia, (int)response.StatusCode, body);
        return false;
    }

    public async Task<bool> DeleteItemAsync(string partNumber, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync(
            $"/IAM/{partNumber}?idcliente={IdCliente}", ct);

        if (response.IsSuccessStatusCode)
            return true;

        // Si ya no existe en RF, consideramos la baja como éxito (objetivo cumplido)
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogInformation("DELETE /IAM/{PartNumber}: ya no existía en RF (404)", partNumber);
            return true;
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        _logger.LogError("DELETE /IAM/{PartNumber}: HTTP {Code} — {Body}",
            partNumber, (int)response.StatusCode, body);
        return false;
    }

    public async Task<RfApiResponse> UploadStockAsync(
        IEnumerable<RfStockItem> items,
        CancellationToken ct = default)
    {
        var allItems = items.ToList();
        var totalSent = 0;
        var totalErrors = new List<string>();

        _idMarcaNissens = await ResolverIdMarcaAsync(ct);

        foreach (var item in allItems)
            item.IdMarca = _idMarcaNissens;

        _logger.LogInformation("Procesando {Total} artículos con IdMarca={IdMarca}",
            allItems.Count, _idMarcaNissens);

        foreach (var (item, idx) in allItems.Select((i, n) => (i, n + 1)))
        {
            try
            {
                var exists = await ExistsAsync(item.Referencia, ct);
                var ok = exists
                    ? await UpdateItemAsync(item, ct)
                    : await InsertItemAsync(item, ct);

                if (ok)
                {
                    totalSent++;
                    if (idx % 100 == 0)
                        _logger.LogInformation("Progreso: {Sent}/{Total}", idx, allItems.Count);
                }
                else
                {
                    totalErrors.Add($"Art. {item.Referencia}: fallo en {(exists ? "PUT" : "POST")}");

                    if (idx == 1)
                    {
                        _logger.LogError("Primer artículo fallido, abortando subida.");
                        break;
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

        return new RfApiResponse
        {
            Success = !totalErrors.Any(),
            ItemsProcessed = totalSent,
            Errors = totalErrors,
            Message = totalErrors.Any()
                ? $"Completado con {totalErrors.Count} errores"
                : "Sync completado correctamente",
        };
    }

    public async Task<int> ResolverIdMarcaAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await _http.GetAsync($"/IAM/marcas?idcliente={IdCliente}", ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("No se pudo obtener marcas (HTTP {Code}), usando IdMarca por defecto: {Id}",
                    (int)response.StatusCode, _idMarcaNissens);
                return _idMarcaNissens;
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            var marcas = JsonSerializer.Deserialize<List<MarcaDto>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var nissens = marcas?.FirstOrDefault(m =>
                m.Nombre.Equals(NombreMarcaNissens, StringComparison.OrdinalIgnoreCase));

            if (nissens is null)
            {
                _logger.LogWarning("Marca '{Marca}' no encontrada en RF, usando IdMarca por defecto: {Id}",
                    NombreMarcaNissens, _idMarcaNissens);
                return _idMarcaNissens;
            }

            _logger.LogInformation("Marca '{Marca}' encontrada con código: {Id}",
                NombreMarcaNissens, nissens.Codigo);
            return nissens.Codigo;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al obtener marcas, usando IdMarca por defecto: {Id}", _idMarcaNissens);
            return _idMarcaNissens;
        }
    }

    private class MarcaDto
    {
        public int Codigo { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
}