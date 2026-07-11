using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class NumberRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Amount", 0)];

    private static AuditSettings SettingsWithCulture(string culture) => new(
        culture,
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditSettings Settings = SettingsWithCulture("en-US");

    private readonly NumberRule _rule = new();

    private static AuditRule NumberAuditRule() => new("amount-number", "number", Severity.Error, Column: "Amount");

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Amount"] = value });

    [Fact]
    public void RuleId_IsNumber()
    {
        _rule.RuleId.Should().Be("number");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForValidInteger()
    {
        _rule.Evaluate(NumberAuditRule(), Columns, Row(1, "42"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForValidDecimal()
    {
        _rule.Evaluate(NumberAuditRule(), Columns, Row(1, "42.5"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForValueWithThousandsSeparator()
    {
        // en-US: comma is the group separator, period is decimal.
        _rule.Evaluate(NumberAuditRule(), Columns, Row(1, "1,250.50"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_ForNonNumericText()
    {
        var findings = _rule.Evaluate(NumberAuditRule(), Columns, Row(2, "abc"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].RuleId.Should().Be("number");
        findings[0].Row.Should().Be(2);
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        _rule.Evaluate(NumberAuditRule(), Columns, Row(3, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenCultureIsInvalid()
    {
        var settings = SettingsWithCulture("en_US_INVALID");

        var act = () => _rule.Evaluate(NumberAuditRule(), Columns, Row(1, "42"), settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void Evaluate_ReportsOriginalValue_NotAnyNormalizedForm()
    {
        var findings = _rule.Evaluate(NumberAuditRule(), Columns, Row(1, "not-a-number"), Settings).ToList();

        findings.Single().Value.Should().Be("not-a-number");
    }
}
