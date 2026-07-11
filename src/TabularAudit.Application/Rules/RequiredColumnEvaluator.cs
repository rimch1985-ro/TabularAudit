using TabularAudit.Domain.Entities;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Pure evaluator for the structural <c>required_column</c> rule. Unlike <see cref="IValidationRule"/>
/// strategies, this has no per-row data to look at — it only checks whether the named column exists
/// among the dataset's parsed columns — so it is a plain static helper rather than a per-row strategy.
/// Kept in Application (no I/O) so it stays unit-testable without an Infrastructure reference.
/// </summary>
public static class RequiredColumnEvaluator
{
    public const string RuleId = "required_column";

    public static AuditFinding? Evaluate(AuditRule rule, IReadOnlyList<ColumnDefinition> columns, bool caseSensitiveHeaders)
    {
        if (rule.Column is null)
        {
            return null;
        }

        var comparison = caseSensitiveHeaders ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var exists = columns.Any(c => string.Equals(c.Name, rule.Column, comparison));

        return exists
            ? null
            : new AuditFinding(rule.Id, rule.Severity, rule.Rule, rule.Column, null, null, $"Missing required column: {rule.Column}");
    }
}
