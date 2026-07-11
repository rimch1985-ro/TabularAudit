using System.Text.RegularExpressions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Implements the <c>regex</c> rule. Unlike <c>email</c> (deliberately regex-free), this rule
/// lets the rules author supply an arbitrary pattern, so it is inherently ReDoS-exposed — every
/// match runs with a bounded <see cref="MatchTimeout"/>. An absent/empty <c>pattern</c>, an
/// invalid pattern, or a match timeout are all technical/execution errors (exit code 2): a
/// misbehaving pattern is a rules-authoring problem, not a data problem, and is risky enough that
/// silently downgrading it to a data finding would hide the real issue. The pattern is validated
/// eagerly (compiled once) before any row is read. Empty values are ignored; pair with
/// <c>required</c> to make them errors.
/// </summary>
public sealed class RegexRule : IValidationRule
{
    public const string Name = "regex";

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(250);

    public string RuleId => Name;

    public static void EnsureConfigured(AuditRule rule)
    {
        if (string.IsNullOrEmpty(rule.Pattern))
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (regex) on column '{rule.Column}' has no 'pattern' configured.");
        }

        try
        {
            _ = new Regex(rule.Pattern, RegexOptions.None, MatchTimeout);
        }
        catch (ArgumentException ex)
        {
            throw new TabularAuditException($"Rule '{rule.Id}' (regex) on column '{rule.Column}' has an invalid pattern: {ex.Message}", ex);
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
        var regex = new Regex(rule.Pattern!, RegexOptions.None, MatchTimeout);

        bool isMatch;
        try
        {
            isMatch = regex.IsMatch(value);
        }
        catch (RegexMatchTimeoutException ex)
        {
            throw new TabularAuditException(
                $"Rule '{rule.Id}' (regex) timed out evaluating column '{rule.Column}' at row {row.RowNumber}.", ex);
        }

        if (!isMatch)
        {
            yield return new AuditFinding(
                rule.Id, rule.Severity, rule.Rule, rule.Column, row.RowNumber, rawValue,
                $"Value '{value}' in column '{rule.Column}' at row {row.RowNumber} does not match the required pattern.");
        }
    }
}
