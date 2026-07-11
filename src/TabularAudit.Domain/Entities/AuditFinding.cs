using TabularAudit.Domain.Enums;

namespace TabularAudit.Domain.Entities;

public sealed record AuditFinding(
    string Id,
    Severity Severity,
    string RuleId,
    string? Column,
    int? Row,
    string? Value,
    string Message);
