using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>decimal</c> rule: the value must parse as a decimal number under
/// <c>settings.culture</c>. Whole numbers (<c>"10"</c>) are accepted — every integer is a valid
/// decimal in numeric-type terms, so this rule does not require a fractional part. See
/// <see cref="NumberRule"/>, which shares the same parsing. Empty values are ignored.
/// </summary>
public sealed class DecimalRule : IValidationRule
{
    public const string Name = "decimal";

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

        if (!CulturalParsing.TryParseDecimal(value, culture, out _))
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is not a valid decimal value.");
        }
    }
}
