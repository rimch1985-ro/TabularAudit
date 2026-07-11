using System.Globalization;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>date</c> rule. An explicit <c>format</c> always wins and is parsed with
/// <see cref="DateTime.TryParseExact(string, string, IFormatProvider, DateTimeStyles, out DateTime)"/>
/// against <see cref="CultureInfo.InvariantCulture"/> (a format string like <c>yyyy-MM-dd</c> is
/// unambiguous regardless of culture). Without a <c>format</c>, the value is parsed against
/// <c>settings.culture</c> — an invalid culture is a technical/config error (H-06's sibling for
/// this rule), checked eagerly by <see cref="EnsureConfigured"/> before any row is read whenever
/// no format is given. Empty values are ignored; pair with <c>required</c> to make them errors.
/// </summary>
public sealed class DateRule : IValidationRule
{
    public const string Name = "date";

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule, AuditSettings settings)
    {
        if (string.IsNullOrWhiteSpace(rule.Format))
        {
            CulturalParsing.ResolveCulture(settings.Culture);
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

        EnsureConfigured(rule, settings);

        var value = EmptyValueChecker.NormalizedValue(rawValue, settings)!;
        var isValid = string.IsNullOrWhiteSpace(rule.Format)
            ? DateTime.TryParse(value, CulturalParsing.ResolveCulture(settings.Culture), DateTimeStyles.None, out _)
            : DateTime.TryParseExact(value, rule.Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

        if (!isValid)
        {
            yield return new AuditFinding(
                rule.Id,
                rule.Severity,
                rule.Rule,
                rule.Column,
                row.RowNumber,
                rawValue,
                $"Invalid date value in column '{rule.Column}' at row {row.RowNumber}: {value}");
        }
    }
}
