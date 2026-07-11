using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Pure evaluator for the <c>unique</c> rule. Unlike <see cref="IValidationRule"/> strategies,
/// this needs cross-row state (which values have already been seen for this rule) — but that
/// state is owned by the caller (one <see cref="HashSet{T}"/> per rule per validation run),
/// never by this class, since rule strategies are registered as long-lived DI singletons and
/// must not carry state between validation runs. Comparison is ordinal/case-sensitive; empty
/// values are ignored (deferred to <c>required</c>).
/// </summary>
public static class UniqueEvaluator
{
    public const string RuleId = "unique";

    public static AuditFinding? Evaluate(AuditRule rule, TabularRow row, AuditSettings settings, HashSet<string> seenValues)
    {
        if (rule.Column is null || !row.Values.TryGetValue(rule.Column, out var rawValue))
        {
            return null;
        }

        if (EmptyValueChecker.IsEmpty(rawValue, settings))
        {
            return null;
        }

        var value = EmptyValueChecker.NormalizedValue(rawValue, settings)!;
        if (seenValues.Add(value))
        {
            return null;
        }

        return new AuditFinding(
            rule.Id,
            rule.Severity,
            rule.Rule,
            rule.Column,
            row.RowNumber,
            rawValue,
            $"Duplicate value '{value}' in column '{rule.Column}' at row {row.RowNumber}.");
    }
}
