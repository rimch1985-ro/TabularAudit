using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>email</c> rule with a practical, safe format check (single <c>@</c>,
/// non-empty local and domain parts, domain contains a dot, no whitespace) rather than full
/// RFC 5322 validation — deliberately plain string operations, not a regex, to rule out
/// catastrophic-backtracking risk entirely. Empty values are ignored; pair with a
/// <c>required</c> rule on the same column to make them errors.
/// </summary>
public sealed class EmailRule : IValidationRule
{
    public string RuleId => "email";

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
        if (!IsValidEmail(value))
        {
            yield return new AuditFinding(
                rule.Id,
                rule.Severity,
                rule.Rule,
                rule.Column,
                row.RowNumber,
                rawValue,
                $"Invalid email format in column '{rule.Column}' at row {row.RowNumber}: {value}");
        }
    }

    private static bool IsValidEmail(string value)
    {
        var atIndex = value.IndexOf('@');
        if (atIndex <= 0 || atIndex != value.LastIndexOf('@') || atIndex == value.Length - 1)
        {
            return false;
        }

        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c))
            {
                return false;
            }
        }

        var domain = value[(atIndex + 1)..];
        return domain.Contains('.') && domain[0] != '.' && domain[^1] != '.';
    }
}
