using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>required</c> rule: a column's value must not be empty, where "empty" is
/// defined by <see cref="EmptyValueChecker"/> (trim + configured, case-insensitive empty-value
/// strings). If the target column does not exist in the dataset at all, this rule stays silent —
/// pair it with a <c>required_column</c> rule on the same column to get an explicit
/// missing-column error; that keeps a single missing column from producing duplicate findings.
/// </summary>
public sealed class RequiredRule : IValidationRule
{
    public string RuleId => "required";

    public IEnumerable<AuditFinding> Evaluate(AuditRule rule, IReadOnlyList<ColumnDefinition> columns, TabularRow row, AuditSettings settings)
    {
        if (rule.Column is null || !row.Values.TryGetValue(rule.Column, out var rawValue))
        {
            yield break;
        }

        if (EmptyValueChecker.IsEmpty(rawValue, settings))
        {
            yield return new AuditFinding(
                rule.Id,
                rule.Severity,
                rule.Rule,
                rule.Column,
                row.RowNumber,
                rawValue,
                $"Missing required value in column '{rule.Column}' at row {row.RowNumber}.");
        }
    }
}
