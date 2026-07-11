namespace TabularAudit.Domain.Entities;

public sealed record TabularRow(int RowNumber, IReadOnlyDictionary<string, string?> Values);
