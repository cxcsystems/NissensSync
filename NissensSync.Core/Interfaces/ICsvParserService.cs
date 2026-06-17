using NissensSync.Core.Models;

namespace NissensSync.Core.Interfaces;

public interface ICsvParserService
{
    IReadOnlyList<NissensRecord> Parse(Stream stream);
}