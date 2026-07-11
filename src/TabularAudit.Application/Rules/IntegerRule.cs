using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>integer</c> rule: the value must parse as a whole number under
/// <c>settings.culture</c>, thousands separators allowed. A value containing the culture's
/// decimal separator is always rejected — including <c>"10.0"</c>, even though it is
/// mathematically whole — rather than trying to detect "zero fractional part". This keeps the
/// rule simple and predictable: presence of a decimal separator means "not an integer", full
/// stop. Use <c>decimal</c> or <c>number</c> if a fractional representation of a whole number
/// should be accepted. Empty values are ignored.
/// </summary>
public sealed class IntegerRule : IValidationRule
{
    public const string Name = "integer";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditSettings settings) => CulturalParsing.ResolveCulture(settings.Culture);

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

        EnsureConfigured(settings);
        var culture = CulturalParsing.ResolveCulture(settings.Culture);
        var value = EmptyValueChecker.NormalizedValue(rawValue, settings)!;

        if (!CulturalParsing.TryParseInteger(value, culture, out _))
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is not a valid integer.");
        }
    }
}
