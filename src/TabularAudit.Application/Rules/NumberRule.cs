using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>number</c> rule: the value must parse as a number (integer or decimal)
/// under <c>settings.culture</c>. Parsing is identical to <see cref="DecimalRule"/> — the two
/// exist as separate rule ids because the rules schema declares them separately, not because
/// their accepted values differ. Empty values are ignored; pair with <c>required</c> to make
/// them errors. The report always carries the original, unmodified cell value; this rule never
/// rewrites or normalizes it.
/// </summary>
public sealed class NumberRule : IValidationRule
{
    public const string Name = "number";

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
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is not a valid number.");
        }
    }
}
