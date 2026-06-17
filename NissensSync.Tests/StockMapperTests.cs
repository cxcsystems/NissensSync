using FluentAssertions;
using NissensSync.Core.Models;
using NissensSync.Worker.Services;

namespace NissensSync.Tests;

public class StockMapperTests
{
    private readonly StockMapperService _sut = new();

    [Fact]
    public void Map_SetsReferencia_FromPartNumber()
    {
        var record = MakeRecord("207000");
        _sut.Map(record).Referencia.Should().Be("207000");
    }

    [Fact]
    public void Map_SetsIdCliente_As133787()
    {
        _sut.Map(MakeRecord("207000")).Idcliente.Should().Be(133787);
    }

    [Fact]
    public void Map_SetsMarca_AsNissens()
    {
        _sut.Map(MakeRecord("207000")).Marca.Should().Be("NISSENS");
    }

    [Fact]
    public void Map_SetsReferencia2_FromFirstCrossRef()
    {
        var record = MakeRecord("207000", cross: "OEM1,OEM2,OEM3");
        _sut.Map(record).Referencia2.Should().Be("OEM1");
    }

    [Fact]
    public void Map_SetsReferencia3_FromSecondCrossRef()
    {
        var record = MakeRecord("207000", cross: "OEM1,OEM2,OEM3");
        _sut.Map(record).Referencia3.Should().Be("OEM2");
    }

    [Fact]
    public void Map_SetsCantidad_FromStock()
    {
        var record = MakeRecord("207000", stock: 5);
        _sut.Map(record).Cantidad.Should().Be(5);
    }

    [Fact]
    public void Map_SetsPrecio_EnCentimosConDescuento()
    {
        // Temperature sensor: 50% descuento → 17.60 * 0.50 = 8.80 → 880 céntimos
        var record = MakeRecord("207000", price: 17.60m);
        _sut.Map(record).Precio.Should().Be(880);
    }

    [Fact]
    public void MapAll_MapsAllRecords()
    {
        var records = Enumerable.Range(0, 50)
            .Select(i => MakeRecord($"20700{i}"))
            .ToList();

        _sut.MapAll(records).Should().HaveCount(50);
    }

    private static NissensRecord MakeRecord(string part, int stock = 1,
        decimal price = 17.60m, string cross = "OEM1,OEM2,OEM3") => new()
        {
            PartNumber = part,
            StockRaw = stock.ToString(),
            GrossPriceRaw = price.ToString("F2"),
            Description = "NISSAN INTERSTAR 2.5 DCI",
            ProductGroup = "Temperature sensor",
            Cross = cross,
        };
}