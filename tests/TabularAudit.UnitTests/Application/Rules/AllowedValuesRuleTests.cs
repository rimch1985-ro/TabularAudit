using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class AllowedValuesRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Status", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly AllowedValuesRule _rule = new();

    private static AuditRule CatalogRule(IReadOnlyList<object>? values, Severity severity = Severity.Error) =>
        new("status-catalog", "allowed_values", severity, Column: "Status", Values: values);

    [Fact]
    public void RuleId_IsAllowedValues()
    {
        _rule.RuleId.Should().Be("allowed_values");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsInCatalog()
    {
        var rule = CatalogRule(["Active", "Inactive", "Blocked"]);
        var row = new TabularRow(1, new Dictionary<string, string?> { ["Status"] = "Active" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueIsNotInCatalog()
    {
        var rule = CatalogRule(["Active", "Inactive", "Blocked"]);
        var row = new TabularRow(6, new Dictionary<string, string?> { ["Status"] = "Suspended" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].Row.Should().Be(6);
        findings[0].Value.Should().Be("Suspended");
        findings[0].Severity.Should().Be(Severity.Error);
    }

    [Fact]
    public void Evaluate_IsCaseSensitive()
    {
        var rule = CatalogRule(["Active", "Inactive", "Blocked"]);
        var row = new TabularRow(1, new Dictionary<string, string?> { ["Status"] = "active" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().ContainSingle("'active' does not match 'Active' under ordinal/case-sensitive comparison");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = CatalogRule(["Active", "Inactive", "Blocked"]);
        var row = new TabularRow(3, new Dictionary<string, string?> { ["Status"] = "" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().BeEmpty("empty values are deferred to a `required` rule, not duplicated here");
    }

    [Fact]
    public void Evaluate_Throws_WhenValuesCatalogIsAbsent()
    {
        var rule = CatalogRule(null);
        var row = new TabularRow(1, new Dictionary<string, string?> { ["Status"] = "Active" });

        var act = () => _rule.Evaluate(rule, Columns, row, Settings).ToList();

        act.Should().Throw<TabularAuditException>("a rule with no configured catalog is a technical/rules-authoring error, not a data finding");
    }

    [Fact]
    public void Evaluate_Throws_WhenValuesCatalogIsEmpty()
    {
        var rule = CatalogRule([]);
        var row = new TabularRow(1, new Dictionary<string, string?> { ["Status"] = "Active" });

        var act = () => _rule.Evaluate(rule, Columns, row, Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void EnsureConfigured_Throws_WhenValuesIsNullOrEmpty()
    {
        var rule = CatalogRule(null);

        var act = () => AllowedValuesRule.EnsureConfigured(rule);

        act.Should().Throw<TabularAuditException>();
    }
}
