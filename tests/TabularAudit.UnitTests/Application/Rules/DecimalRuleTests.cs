using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class DecimalRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Amount", 0)];

    private static AuditSettings SettingsWithCulture(string culture) => new(
        culture,
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditSettings Settings = SettingsWithCulture("en-US");

    private readonly DecimalRule _rule = new();

    private static AuditRule DecimalAuditRule() => new("amount-decimal", "decimal", Severity.Error, Column: "Amount");

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Amount"] = value });

    [Fact]
    public void RuleId_IsDecimal()
    {
        _rule.RuleId.Should().Be("decimal");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForValidDecimal()
    {
        _rule.Evaluate(DecimalAuditRule(), Columns, Row(1, "19.99"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForWholeNumber()
    {
        // Every integer is a valid decimal in numeric-type terms.
        _rule.Evaluate(DecimalAuditRule(), Columns, Row(1, "10"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_ForNonNumericText()
    {
        var findings = _rule.Evaluate(DecimalAuditRule(), Columns, Row(2, "not-a-decimal"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].RuleId.Should().Be("decimal");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        _rule.Evaluate(DecimalAuditRule(), Columns, Row(3, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenCultureIsInvalid()
    {
        var settings = SettingsWithCulture("en_US_INVALID");

        var act = () => _rule.Evaluate(DecimalAuditRule(), Columns, Row(1, "10"), settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }
}
