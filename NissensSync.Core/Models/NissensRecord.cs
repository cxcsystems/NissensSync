namespace NissensSync.Core.Models;

public class NissensRecord
{
    public string PartNumber { get; set; } = string.Empty;
    public string StockRaw { get; set; } = string.Empty;
    public string ProductGroup { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string GrossPriceRaw { get; set; } = string.Empty;
    public string Cross { get; set; } = string.Empty;

    public int Stock => int.TryParse(StockRaw, out var s) ? s : 0;

    public decimal GrossPrice => decimal.TryParse(
        GrossPriceRaw,
        System.Globalization.NumberStyles.Any,
        new System.Globalization.CultureInfo("es-ES"),
        out var p) ? p : 0m;

    public IReadOnlyList<string> CrossReferences =>
        Cross.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .ToList()
             .AsReadOnly();
}