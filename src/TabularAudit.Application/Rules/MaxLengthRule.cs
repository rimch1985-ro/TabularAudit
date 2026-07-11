using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>max_length</c> rule: text length must be at most <c>rule.maxLength</c>
/// characters. See <see cref="MinLengthRule"/> for the shared rationale.
/// </summary>
public sealed class MaxLengthRule : IValidationRule
{
    public const string Name = "max_length";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule)
    {
        if (rule.MaxLength is null)
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (max_length) on column '{rule.Column}' has no 'maxLength' configured.");
        }
    }

    public IEnumerable<AuditFinding> Evaluate(AuditRule rule, IReadOnlyList<ColumnDefinition> columns, TabularRow row, AuditSettings settings)
    {
        if (rule.Column is null || !row.Values.TryGetValue(rule.Column, out var rawValue))
        {
            yield break;
        }

        if (EmptyValueChecker.IsEmpty(rawValue, settings))
        {
            yield break;
        }

        EnsureConfigured(rule);

        var value = EmptyValueChecker.NormalizedValue(rawValue, settings)!;
        if (value.Length > rule.MaxLength!.Value)
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is longer than the maximum length ({rule.MaxLength}).");
        }
    }
}
