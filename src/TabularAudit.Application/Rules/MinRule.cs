using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>min</c> rule: a numeric value must be greater than or equal to <c>rule.min</c>.
/// Numbers are parsed using <c>settings.culture</c> via <see cref="CulturalParsing"/> — the exact
/// decimal/thousands separators follow .NET's real <see cref="System.Globalization.CultureInfo"/>
/// data for that culture name (e.g. under .NET's <c>es-NI</c>, <c>1,250.50</c> parses as one
/// thousand two hundred fifty point fifty; do not assume a culture's separators from its name).
/// A value that isn't a valid number for that culture produces a data finding, not a technical
/// error — the file is malformed, not the rule. A rule with no configured <c>min</c>, or an
/// invalid <c>settings.culture</c>, is a technical/execution error (exit code 2), checked eagerly
/// before any row is read. Empty values are ignored; pair with <c>required</c> to make them errors.
/// </summary>
public sealed class MinRule : IValidationRule
{
    public const string Name = "min";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule, AuditSettings settings)
    {
        if (rule.Min is null)
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (min) on column '{rule.Column}' has no 'min' configured.");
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

        if (number < rule.Min!.Value)
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is below the minimum allowed ({rule.Min}).");
        }
    }
}
