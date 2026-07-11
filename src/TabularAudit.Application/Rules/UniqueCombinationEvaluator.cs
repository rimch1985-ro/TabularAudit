using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Pure evaluator for the <c>unique_combination</c> rule. Like <see cref="UniqueEvaluator"/>,
/// the "seen combinations" state is owned by the caller, not this class. Comparison is
/// ordinal/case-sensitive per column; a combination is ignored only if every one of its column
/// values is empty (deferred to <c>required</c>) — a partially-empty combination is still
/// checked for duplicates.
/// </summary>
public static class UniqueCombinationEvaluator
{
    public const string RuleId = "unique_combination";

    // U+0001 (unprintable control char) as a composite-key separator: astronomically unlikely
    // to appear in real column values, unlike a comma or pipe.
    private const string KeySeparator = "\u0001";

    /// <summary>
    /// Structural check: every column the rule references must exist in the dataset. Missing
    /// columns are reported the same way <c>required_column</c> reports a missing column — as a
    /// finding, not a thrown exception — since this is a data/authoring problem, not a technical
    /// failure of the tool itself.
    /// </summary>
    public static AuditFinding? EvaluateColumnsExist(AuditRule rule, IReadOnlyList<ColumnDefinition> columns, bool caseSensitiveHeaders)
    {
        if (rule.Columns is null || rule.Columns.Count == 0)
        {
            return new AuditFinding(rule.Id, rule.Severity, rule.Rule, null, null, null, $"Rule '{rule.Id}' (unique_combination) does not declare any 'columns'.");
        }

        var comparison = caseSensitiveHeaders ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var missing = rule.Columns.Where(col => !columns.Any(c => string.Equals(c.Name, col, comparison))).ToList();

        return missing.Count == 0
            ? null
            : new AuditFinding(rule.Id, rule.Severity, rule.Rule, null, null, null, $"Missing column(s) for unique_combination: {string.Join(", ", missing)}");
    }

    public static AuditFinding? Evaluate(AuditRule rule, TabularRow row, AuditSettings settings, HashSet<string> seenCombinations)
    {
        if (rule.Columns is null || rule.Columns.Count == 0)
        {
            return null;
        }

        var parts = new string?[rule.Columns.Count];
        var allEmpty = true;
        for (var i = 0; i < rule.Columns.Count; i++)
        {
            if (!row.Values.TryGetValue(rule.Columns[i], out var rawValue))
            {
                // Structural problem already reported once by EvaluateColumnsExist.
                return null;
            }

            if (!EmptyValueChecker.IsEmpty(rawValue, settings))
            {
                allEmpty = false;
            }

            parts[i] = EmptyValueChecker.NormalizedValue(rawValue, settings);
        }

        if (allEmpty)
        {
            return null;
        }

        var key = string.Join(KeySeparator, parts);
        if (seenCombinations.Add(key))
        {
            return null;
        }

        var readable = string.Join(", ", rule.Columns.Zip(parts, (column, value) => $"{column}={value}"));
        return new AuditFinding(
            rule.Id,
            rule.Severity,
            rule.Rule,
            null,
            row.RowNumber,
            readable,
            $"Duplicate combination ({string.Join(", ", rule.Columns)}) at row {row.RowNumber}: {readable}");
    }
}
