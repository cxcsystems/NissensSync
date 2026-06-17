using NissensSync.Core.Interfaces;
using NissensSync.Core.Models;

namespace NissensSync.Worker.Services;

public class StockMapperService : IStockMapperService
{
    private const int IdCliente = 133787;
    private static readonly string FechaHoy = DateTime.Now.ToString("yyyy-MM-dd");

    private static readonly Dictionary<string, decimal> DescuentosPorFamilia = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Radiator"] = 0.50m,
        ["Condenser"] = 0.50m,
        ["Compressor"] = 0.50m,
        ["Intercooler"] = 0.50m,
        ["Oil cooler"] = 0.50m,
        ["Fan"] = 0.50m,
        ["Turbo"] = 0.375m,
        ["Heater"] = 0.50m,
        ["Blower"] = 0.50m,
        ["Oil feed pipe"] = 0.50m,
        ["Expansion tank"] = 0.50m,
        ["Receiver dryer"] = 0.50m,
        ["Ignition coil"] = 0.50m,
        ["EGR valve"] = 0.50m,
        ["Expansion valve"] = 0.50m,
        ["Fan clutch"] = 0.50m,
        ["Evaporator"] = 0.50m,
        ["EGR cooler"] = 0.50m,
        ["Throttle body"] = 0.50m,
        ["AC hose"] = 0.50m,
        ["Water pump"] = 0.50m,
        ["Pressure sensor"] = 0.50m,
        ["Temperature sensor"] = 0.50m,
    };

    public RfStockItem Map(NissensRecord record)
    {
        var crossRefs = record.CrossReferences.ToList();

        var familia = record.ProductGroup.Trim();
        var descuento = DescuentosPorFamilia.TryGetValue(familia, out var pct) ? pct : 0m;
        var precioFinal = Math.Round(record.GrossPrice * (1 - descuento), 2);
        var precioCentimos = (int)(precioFinal * 100);

        return new RfStockItem
        {
            Codigo = int.TryParse(record.PartNumber.Trim(), out var cod) ? cod : 0,
            Referencia = record.PartNumber.Trim(),
            Referencia2 = crossRefs.ElementAtOrDefault(0) ?? string.Empty,
            Referencia3 = crossRefs.ElementAtOrDefault(1) ?? string.Empty,
            Idcliente = IdCliente,
            Marca = "NISSENS",
            IdMarca = 0,
            Descripcion = record.Description.Trim(),
            Cantidad = record.Stock,
            Precio = precioCentimos,
            Familia = familia,
            ImporteCasco = 0,
            Fechabase = FechaHoy,
            Precioom = 0,
            Fechaultimaentrada = FechaHoy,
            Fechaultimasalida = FechaHoy,
            Fechaultimomovimiento = FechaHoy,
            UbicacionEstanteria = string.Empty,
            //Preciopvp = precioFinal,
            Preciopue = 0,
            Almacen = string.Empty,
            Peso = 0,
            Largo = 0,
            Ancho = 0,
            Alto = 0,
        };
    }

    public IReadOnlyList<RfStockItem> MapAll(IEnumerable<NissensRecord> records) =>
        records.Select(Map).ToList().AsReadOnly();
}