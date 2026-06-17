using Microsoft.Extensions.Logging.Abstractions;
using NissensSync.Worker.Services;

namespace NissensSync.Worker;

public static class LocalTestRunner
{
    public static void RunLocalCsvTest(string csvFilePath)
    {
        Console.WriteLine($"Leyendo fichero: {csvFilePath}");

        if (!File.Exists(csvFilePath))
        {
            Console.WriteLine("ERROR: No se encuentra el fichero.");
            return;
        }

        var parser = new CsvParserService(NullLogger<CsvParserService>.Instance);
        var mapper = new StockMapperService();

        using var stream = File.OpenRead(csvFilePath);
        var records = parser.Parse(stream);

        Console.WriteLine($"Total registros parseados: {records.Count}");
        Console.WriteLine($"Con stock > 0: {records.Count(r => r.Stock > 0)}");
        Console.WriteLine($"Sin stock: {records.Count(r => r.Stock == 0)}");
        Console.WriteLine();
        Console.WriteLine("=== Primeros 5 registros ===");

        foreach (var r in records.Take(5))
            Console.WriteLine($"  Part: {r.PartNumber} | Stock: {r.Stock} | Precio: {r.GrossPrice}");

        Console.WriteLine();
        Console.WriteLine("=== Mapeados a formato RF IAM (primeros 3) ===");

        var rfItems = mapper.MapAll(records.Take(3).ToList());
        foreach (var item in rfItems)
        {
            Console.WriteLine($"  Ref: {item.Referencia} | Ref2: {item.Referencia2} | Ref3: {item.Referencia3}");
            Console.WriteLine($"  IdCliente: {item.Idcliente} | Marca: {item.Marca}");
            Console.WriteLine($"  Cantidad: {item.Cantidad} | Precio: {item.Precio} | Familia: {item.Familia}");
            Console.WriteLine();
        }
    }
}