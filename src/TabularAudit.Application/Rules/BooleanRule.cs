using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>boolean</c> rule. Deliberately not culture-aware — the accepted value set is
/// fixed and documented here rather than driven by <c>settings.culture</c>, to keep behavior
/// simple and predictable. Matching is case-insensitive.
/// <list type="bullet">
/// <item>Accepted as true: <c>true</c>, <c>1</c>, <c>yes</c>, <c>y</c>, <c>si</c>, <c>sí</c>.</item>
/// <item>Accepted as false: <c>false</c>, <c>0</c>, <c>no</c>, <c>n</c>.</item>
/// </list>
/// Anything else is a data finding. Empty values are ignored; pair with <c>required</c> to make
/// them errors.
/// </summary>
public sealed class BooleanRule : IValidationRule
{
    public const string Name = "boolean";

    private static readonly HashSet<string> TrueValues = new(StringComparer.OrdinalIgnoreCase) { "true", "1", "yes", "y", "si", "sí" };
    private static readonly HashSet<string> FalseValues = new(StringComparer.OrdinalIgnoreCase) { "false", "0", "no", "n" };

    public string RuleId => Name;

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

        var value = EmptyValueChecker.NormalizedValue(rawValue, settings)!;

        if (!TrueValues.Contains(value) && !FalseValues.Contains(value))
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} is not a valid boolean.");
        }
    }
}
