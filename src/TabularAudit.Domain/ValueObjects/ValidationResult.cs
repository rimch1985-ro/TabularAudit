using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;

namespace TabularAudit.Domain.ValueObjects;

public sealed record ValidationResult(IReadOnlyList<AuditFinding> Findings, int RowsAnalyzed = 0)
{
    public bool Passed => Findings.All(f => f.Severity != Severity.Error);
}
