using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>max</c> rule: a numeric value must be less than or equal to <c>rule.max</c>.
/// See <see cref="MinRule"/> for the shared parsing/error-handling rationale.
/// </summary>
public sealed class MaxRule : IValidationRule
{
    public const string Name = "max";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule, AuditSettings settings)
    {
        if (rule.Max is null)
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (max) on column '{rule.Column}' has no 'max' configured.");
        }

        CulturalParsing.ResolveCulture(settings.Culture);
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

        EnsureConfigured(rule, settings);

        var culture = CulturalParsing.ResolveCulture(settings.Culture);
        var value = EmptyValueChecker.NormalizedValue(rawValue, settings)!;

        if (!CulturalParsing.TryParseDecimal(value, culture, out var number))
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is not a valid number.");
            yield break;
        }

        if (number > rule.Max!.Value)
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is above the maximum allowed ({rule.Max}).");
        }
    }
}
