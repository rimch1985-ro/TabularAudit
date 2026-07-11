using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class MaxRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Amount", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly MaxRule _rule = new();

    private static AuditRule MaxAuditRule(decimal? max) => new("amount-max", "max", Severity.Error, Column: "Amount", Max: max);

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Amount"] = value });

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsAtOrBelowMaximum()
    {
        var rule = MaxAuditRule(100);

        _rule.Evaluate(rule, Columns, Row(1, "100"), Settings).Should().BeEmpty();
        _rule.Evaluate(rule, Columns, Row(2, "50"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueIsAboveMaximum()
    {
        var rule = MaxAuditRule(100);
        var findings = _rule.Evaluate(rule, Columns, Row(3, "150"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].Row.Should().Be(3);
        findings[0].RuleId.Should().Be("max");
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueIsNotANumber()
    {
        var rule = MaxAuditRule(100);
        var findings = _rule.Evaluate(rule, Columns, Row(4, "abc"), Settings).ToList();

        findings.Should().ContainSingle();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = MaxAuditRule(100);

        _rule.Evaluate(rule, Columns, Row(5, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenMaxIsNotConfigured()
    {
        var rule = MaxAuditRule(null);

        var act = () => _rule.Evaluate(rule, Columns, Row(1, "10"), Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }
}
