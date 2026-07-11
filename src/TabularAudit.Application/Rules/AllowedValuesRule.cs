using System.Text.Json;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>allowed_values</c> rule. Catalog comparison is ordinal/case-sensitive for
/// this increment — no culture-aware normalization yet, and no explicit setting exists for it.
/// Empty values are ignored; pair with a <c>required</c> rule on the same column to make them
/// errors. A rule with no configured <c>values</c> catalog is a technical/execution error
/// (misconfigured rules file), not a data finding — it is validated eagerly by the rule engine
/// before any row is processed, and defensively here too in case this class is used directly.
/// </summary>
public sealed class AllowedValuesRule : IValidationRule
{
    public const string Name = "allowed_values";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule)
    {
        if (rule.Values is null || rule.Values.Count == 0)
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (allowed_values) on column '{rule.Column}' has no 'values' catalog configured.");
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
        var allowed = rule.Values!.Any(candidate => string.Equals(AsString(candidate), value, StringComparison.Ordinal));

        if (!allowed)
        {
            yield return new AuditFinding(
                rule.Id,
                rule.Severity,
                rule.Rule,
                rule.Column,
                row.RowNumber,
                rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is not in the allowed catalog.");
        }
    }

    private static string AsString(object value) => value switch
    {
        JsonElement { ValueKind: JsonValueKind.String } element => element.GetString() ?? string.Empty,
        JsonElement element => element.ToString(),
        _ => value.ToString() ?? string.Empty,
    };
}
