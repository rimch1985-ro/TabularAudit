using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Abstractions;

public interface IFileReader
{
    bool CanRead(string filePath);

    Task<TabularDataset> ReadAsync(string filePath, AuditSettings settings, string? sheetName, CancellationToken cancellationToken = default);
}

public sealed record TabularDataset(IReadOnlyList<ColumnDefinition> Columns, IAsyncEnumerable<TabularRow> Rows);
