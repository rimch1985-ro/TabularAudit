using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class IntegerRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Quantity", 0)];

    private static AuditSettings SettingsWithCulture(string culture) => new(
        culture,
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditSettings Settings = SettingsWithCulture("en-US");

    private readonly IntegerRule _rule = new();

    private static AuditRule IntegerAuditRule() => new("quantity-integer", "integer", Severity.Error, Column: "Quantity");

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Quantity"] = value });

    [Fact]
    public void RuleId_IsInteger()
    {
        _rule.RuleId.Should().Be("integer");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForValidInteger()
    {
        _rule.Evaluate(IntegerAuditRule(), Columns, Row(1, "42"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForIntegerWithThousandsSeparator()
    {
        _rule.Evaluate(IntegerAuditRule(), Columns, Row(1, "1,234"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_ForDecimalWithFraction()
    {
        var findings = _rule.Evaluate(IntegerAuditRule(), Columns, Row(2, "10.5"), Settings).ToList();

        findings.Should().ContainSingle();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_ForWholeNumberWrittenAsDecimal()
    {
        // Deliberate design decision: "10.0" is rejected even though it is mathematically whole —
        // presence of the decimal separator alone disqualifies it, no fractional-part detection.
        var findings = _rule.Evaluate(IntegerAuditRule(), Columns, Row(2, "10.0"), Settings).ToList();

        findings.Should().ContainSingle("a value containing the decimal separator is never accepted as an integer");
    }

    [Fact]
    public void Evaluate_ReturnsFinding_ForNonNumericText()
    {
        var findings = _rule.Evaluate(IntegerAuditRule(), Columns, Row(3, "abc"), Settings).ToList();

        findings.Should().ContainSingle();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        _rule.Evaluate(IntegerAuditRule(), Columns, Row(4, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenCultureIsInvalid()
    {
        var settings = SettingsWithCulture("en_US_INVALID");

        var act = () => _rule.Evaluate(IntegerAuditRule(), Columns, Row(1, "42"), settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }
}
