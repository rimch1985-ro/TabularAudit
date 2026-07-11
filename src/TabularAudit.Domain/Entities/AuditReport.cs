namespace TabularAudit.Domain.Entities;

public sealed record AuditReport(
    string Tool,
    string Version,
    string SchemaVersion,
    DateTimeOffset GeneratedAt,
    AuditReportInput Input,
    AuditReportSummary Summary,
    IReadOnlyList<AuditFinding> Findings);

public sealed record AuditReportInput(
    string File,
    string RulesFile,
    string? Dataset,
    string Culture,
    bool Redacted);

public sealed record AuditReportSummary(
    string Result,
    int ExitCode,
    int RowsAnalyzed,
    int ColumnsAnalyzed,
    FindingCounts Findings);

public sealed record FindingCounts(int Error, int Warning, int Info)
{
    public int Total => Error + Warning + Info;
}
