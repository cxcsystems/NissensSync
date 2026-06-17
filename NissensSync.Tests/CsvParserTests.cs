using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NissensSync.Worker.Services;

namespace NissensSync.Tests;

public class CsvParserTests
{
    private readonly CsvParserService _sut = new(NullLogger<CsvParserService>.Instance);

    [Fact]
    public void Parse_ValidCsv_ReturnsCorrectCount()
    {
        var csv = BuildCsv(
            ("207000", "0", "Temperature sensor", "NISSAN INTERSTAR 2.5 DCI", "17,60", "OEM1,OEM2"),
            ("207001", "5", "Temperature sensor", "RENAULT LAGUNA 2.0", "24,23", "OEM3")
        );

        var result = _sut.Parse(csv);

        result.Should().HaveCount(2);
    }

    [Fact]
    public void Parse_CorrectlyMapsFields()
    {
        var csv = BuildCsv(
            ("207000", "3", "Temperature sensor", "NISSAN INTERSTAR 2.5 DCI", "17,60", "OEM1,OEM2,OEM3")
        );

        var record = _sut.Parse(csv).Single();

        record.PartNumber.Should().Be("207000");
        record.Stock.Should().Be(3);
        record.GrossPrice.Should().Be(17.60m);
        record.CrossReferences.Should().HaveCount(3);
        record.CrossReferences.Should().Contain("OEM1");
    }

    [Fact]
    public void Parse_ZeroStock_StillIncludesRecord()
    {
        var csv = BuildCsv(("207002", "0", "Sensor", "DESC", "8,91", ""));

        var result = _sut.Parse(csv);

        result.Single().Stock.Should().Be(0);
    }

    private static Stream BuildCsv(
        params (string part, string stock, string group, string desc, string price, string cross)[] rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Part number;Stock;Product group;Description;Gross price;Cross");
        foreach (var (part, stock, group, desc, price, cross) in rows)
            sb.AppendLine($"{part};{stock};{group};{desc};{price};{cross}");

        return new MemoryStream(Encoding.Unicode.GetBytes(sb.ToString()));
    }
}