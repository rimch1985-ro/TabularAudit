using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Abstractions;

public interface IRuleEngine
{
    /// <summary>
    /// Validates rule configuration (e.g. <c>allowed_values</c>.values, <c>min</c>/<c>max</c>,
    /// <c>regex</c>.pattern, an invalid <c>settings.culture</c>) independently of any dataset, so
    /// callers can catch a misconfigured rules file — a <see cref="TabularAudit.Domain.Errors.TabularAuditException"/>
    /// — before opening the input file at all. <see cref="ExecuteAsync"/> also calls this
    /// internally, so calling it separately first is an optimization (avoids leaving a file
    /// handle open across a validation failure), not a correctness requirement.
    /// </summary>
    void ValidateRules(IReadOnlyList<AuditRule> rules, AuditSettings settings);

    Task<ValidationResult> ExecuteAsync(TabularDataset dataset, IReadOnlyList<AuditRule> rules, AuditSettings settings, CancellationToken cancellationToken = default);
}
