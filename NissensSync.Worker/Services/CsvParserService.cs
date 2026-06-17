using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Logging;
using NissensSync.Core.Interfaces;
using NissensSync.Core.Models;

namespace NissensSync.Worker.Services;

public class CsvParserService : ICsvParserService
{
    private readonly ILogger<CsvParserService> _logger;

    public CsvParserService(ILogger<CsvParserService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<NissensRecord> Parse(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.Unicode, detectEncodingFromByteOrderMarks: true);

        var config = new CsvConfiguration(new CultureInfo("es-ES"))
        {
            Delimiter = ";",
            HasHeaderRecord = true,
            BadDataFound = context =>
                _logger.LogWarning("Fila inválida en línea {Row}: {Data}",
                    context.Context?.Parser?.Row, context.RawRecord),
            MissingFieldFound = null,
        };

        using var csv = new CsvReader(reader, config);
        csv.Context.RegisterClassMap<NissensRecordMap>();

        var records = csv.GetRecords<NissensRecord>().ToList();
        _logger.LogInformation("CSV parseado: {Count} registros", records.Count);
        return records.AsReadOnly();
    }
}

public sealed class NissensRecordMap : ClassMap<NissensRecord>
{
    public NissensRecordMap()
    {
        Map(m => m.PartNumber).Name("Part number");
        Map(m => m.StockRaw).Name("Stock");
        Map(m => m.ProductGroup).Name("Product group");
        Map(m => m.Description).Name("Description");
        Map(m => m.GrossPriceRaw).Name("Gross price");
        Map(m => m.Cross).Name("Cross");
    }
}