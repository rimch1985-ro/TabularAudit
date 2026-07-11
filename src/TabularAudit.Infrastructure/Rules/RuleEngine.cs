using TabularAudit.Application.Abstractions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Infrastructure.Rules;

/// <summary>
/// Rule engine for v0.1.0-alpha.4. Structural rules (<c>required_column</c>, and the
/// column-existence check for <c>unique_combination</c>) are delegated to pure evaluators before
/// any row is read. Stateful set rules (<c>unique</c>, <c>unique_combination</c>) are dispatched
/// directly here, with their "seen values" state scoped to a single <see cref="ExecuteAsync"/>
/// call and keyed by rule id — never held on the (singleton) rule classes themselves. Every other
/// rule type is dispatched, one row at a time, to the registered <see cref="IValidationRule"/>
/// strategy matching its <c>rule</c> id (<c>required</c>, <c>email</c>, <c>allowed_values</c>,
/// <c>date</c>, <c>min</c>, <c>max</c>, <c>min_length</c>, <c>max_length</c>, <c>regex</c>,
/// <c>number</c>, <c>integer</c>, <c>decimal</c>, <c>boolean</c>). Unknown rule types (nothing in
/// the current MVP scope — real Excel reading is the only thing still out of scope) are ignored
/// for forward compatibility until they are implemented, rather than failing the run. Rules with
/// a fixed, checkable configuration (<c>allowed_values</c>.values, <c>min</c>/<c>max</c>,
/// <c>min_length</c>/<c>max_length</c>, <c>regex</c>.pattern, <c>date</c>/<c>min</c>/<c>max</c>/
/// <c>number</c>/<c>integer</c>/<c>decimal</c>'s culture) are validated by
/// <see cref="ValidateRules"/>, dataset-independent so callers can run it before opening the
/// input file at all.
///
/// Findings are produced in a deterministic order: structural findings first, then row by row in
/// ascending order, and within each row, in the JSON rules array's declaration order.
/// </summary>
public sealed class RuleEngine : IRuleEngine
{
    private readonly IReadOnlyDictionary<string, IValidationRule> _cellRules;

    public RuleEngine(IEnumerable<IValidationRule> cellRules)
    {
        _cellRules = cellRules.ToDictionary(r => r.RuleId, StringComparer.Ordinal);
    }

    public void ValidateRules(IReadOnlyList<AuditRule> rules, AuditSettings settings)
    {
        foreach (var rule in rules)
        {
            switch (rule.Rule)
            {
                case AllowedValuesRule.Name:
                    AllowedValuesRule.EnsureConfigured(rule);
                    break;
                case DateRule.Name:
                    DateRule.EnsureConfigured(rule, settings);
                    break;
                case MinRule.Name:
                    MinRule.EnsureConfigured(rule, settings);
                    break;
                case MaxRule.Name:
                    MaxRule.EnsureConfigured(rule, settings);
                    break;
                case MinLengthRule.Name:
                    MinLengthRule.EnsureConfigured(rule);
                    break;
                case MaxLengthRule.Name:
                    MaxLengthRule.EnsureConfigured(rule);
                    break;
                case RegexRule.Name:
                    RegexRule.EnsureConfigured(rule);
                    break;
                case NumberRule.Name:
                    NumberRule.EnsureConfigured(settings);
                    break;
                case IntegerRule.Name:
                    IntegerRule.EnsureConfigured(settings);
                    break;
                case DecimalRule.Name:
                    DecimalRule.EnsureConfigured(settings);
                    break;
            }
        }
    }

    public async Task<ValidationResult> ExecuteAsync(TabularDataset dataset, IReadOnlyList<AuditRule> rules, AuditSettings settings, CancellationToken cancellationToken = default)
    {
        // Callers are encouraged to call ValidateRules(...) themselves before opening the input
        // file (see the interface doc); calling it again here makes ExecuteAsync correct on its
        // own too, e.g. for callers/tests that invoke it directly. Idempotent, no side effects.
        ValidateRules(rules, settings);

        var findings = new List<AuditFinding>();
        var caseSensitiveHeaders = settings.Headers.CaseSensitive;
        var missingColumns = new HashSet<string>(caseSensitiveHeaders ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);

        // 1. Structural: required_column (JSON order).
        foreach (var rule in rules.Where(r => r.Rule == RequiredColumnEvaluator.RuleId))
        {
            var finding = RequiredColumnEvaluator.Evaluate(rule, dataset.Columns, caseSensitiveHeaders);
            if (finding is null)
            {
                continue;
            }

            findings.Add(finding);
            if (rule.Column is not null)
            {
                missingColumns.Add(rule.Column);
            }
        }

        // 2. Structural: unique_combination column existence (JSON order). A rule that fails this
        // check is reported once here and excluded from the per-row pass below.
        var skippedRuleIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in rules.Where(r => r.Rule == UniqueCombinationEvaluator.RuleId))
        {
            var finding = UniqueCombinationEvaluator.EvaluateColumnsExist(rule, dataset.Columns, caseSensitiveHeaders);
            if (finding is not null)
            {
                findings.Add(finding);
                skippedRuleIds.Add(rule.Id);
            }
        }

        // Rules evaluated per row, preserving JSON declaration order, minus required_column
        // (already handled structurally) and anything already reported missing/invalid above.
        var rowRules = rules
            .Where(r => r.Rule != RequiredColumnEvaluator.RuleId)
            .Where(r => !skippedRuleIds.Contains(r.Id))
            .Where(r => r.Column is null || !missingColumns.Contains(r.Column))
            .ToList();

        var uniqueState = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var uniqueCombinationState = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        var rowsAnalyzed = 0;
        await foreach (var row in dataset.Rows.WithCancellation(cancellationToken))
        {
            rowsAnalyzed++;
            foreach (var rule in rowRules)
            {
                AuditFinding? finding;
                if (rule.Rule == UniqueEvaluator.RuleId)
                {
                    finding = UniqueEvaluator.Evaluate(rule, row, settings, GetOrAddState(uniqueState, rule.Id));
                }
                else if (rule.Rule == UniqueCombinationEvaluator.RuleId)
                {
                    finding = UniqueCombinationEvaluator.Evaluate(rule, row, settings, GetOrAddState(uniqueCombinationState, rule.Id));
                }
                else if (_cellRules.TryGetValue(rule.Rule, out var strategy))
                {
                    findings.AddRange(strategy.Evaluate(rule, dataset.Columns, row, settings));
                    continue;
                }
                else
                {
                    continue; // unknown rule type — ignored for forward compatibility.
                }

                if (finding is not null)
                {
                    findings.Add(finding);
                }
            }
        }

        return new ValidationResult(findings, rowsAnalyzed);
    }

    private static HashSet<string> GetOrAddState(Dictionary<string, HashSet<string>> state, string ruleId)
    {
        if (!state.TryGetValue(ruleId, out var set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            state[ruleId] = set;
        }

        return set;
    }
}
