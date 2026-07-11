using TabularAudit.Domain.Enums;

namespace TabularAudit.Domain.Entities;

public sealed record AuditRule(
    string Id,
    string Rule,
    Severity Severity = Severity.Error,
    string? Column = null,
    IReadOnlyList<string>? Columns = null,
    IReadOnlyList<object>? Values = null,
    string? Format = null,
    decimal? Min = null,
    decimal? Max = null,
    int? MinLength = null,
    int? MaxLength = null,
    string? Pattern = null);
