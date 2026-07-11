using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class MinRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Amount", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditSettings EsNiSettings = Settings with { Culture = "es-NI" };

    private readonly MinRule _rule = new();

    private static AuditRule MinAuditRule(decimal? min) => new("amount-min", "min", Severity.Error, Column: "Amount", Min: min);

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Amount"] = value });

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsAtOrAboveMinimum()
    {
        var rule = MinAuditRule(10);

        _rule.Evaluate(rule, Columns, Row(1, "10"), Settings).Should().BeEmpty();
        _rule.Evaluate(rule, Columns, Row(2, "15"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueIsBelowMinimum()
    {
        var rule = MinAuditRule(10);
        var findings = _rule.Evaluate(rule, Columns, Row(3, "5"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].Row.Should().Be(3);
        findings[0].RuleId.Should().Be("min");
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueIsNotANumber()
    {
        var rule = MinAuditRule(10);
        var findings = _rule.Evaluate(rule, Columns, Row(4, "not-a-number"), Settings).ToList();

        findings.Should().ContainSingle("an unparseable value is a data problem, not a technical error");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = MinAuditRule(10);

        _rule.Evaluate(rule, Columns, Row(5, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenMinIsNotConfigured()
    {
        var rule = MinAuditRule(null);

        var act = () => _rule.Evaluate(rule, Columns, Row(1, "10"), Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void Evaluate_ParsesNumbersUsingConfiguredCulture()
    {
        var rule = MinAuditRule(1000);

        // .NET's es-NI culture data uses "." as the decimal separator and "," as the group
        // separator (not the comma-decimal style some Spanish cultures use) — "1,250.50" is
        // 1250.50, well above the 1000 minimum.
        _rule.Evaluate(rule, Columns, Row(1, "1,250.50"), EsNiSettings).Should().BeEmpty();
    }
}
