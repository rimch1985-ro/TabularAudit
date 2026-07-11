using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Abstractions;

public interface IRuleLoader
{
    Task<RuleSet> LoadAsync(string rulesFilePath, CancellationToken cancellationToken = default);
}

public sealed record RuleSet(
    string SchemaVersion,
    string? Dataset,
    AuditSettings Settings,
    IReadOnlyList<AuditRule> Rules);
