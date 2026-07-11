using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>min_length</c> rule: text length must be at least <c>rule.minLength</c>
/// characters (after <c>values.trim</c>, per <see cref="EmptyValueChecker"/>). A rule with no
/// configured <c>minLength</c> is a technical/execution error (exit code 2), checked eagerly.
/// Empty values are ignored; pair with <c>required</c> to make them errors.
/// </summary>
public sealed class MinLengthRule : IValidationRule
{
    public const string Name = "min_length";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule)
    {
        if (rule.MinLength is null)
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (min_length) on column '{rule.Column}' has no 'minLength' configured.");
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
        if (value.Length < rule.MinLength!.Value)
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is shorter than the minimum length ({rule.MinLength}).");
        }
    }
}
