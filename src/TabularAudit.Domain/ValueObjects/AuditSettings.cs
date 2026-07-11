namespace TabularAudit.Domain.ValueObjects;

public sealed record AuditSettings(
    string Culture,
    HeaderSettings Headers,
    ValueParsingSettings Values,
    CsvSettings Csv);

public sealed record HeaderSettings(bool Trim, bool CaseSensitive);

public sealed record ValueParsingSettings(bool Trim, IReadOnlyList<string> EmptyValues);

public sealed record CsvSettings(string Delimiter, string Encoding);
