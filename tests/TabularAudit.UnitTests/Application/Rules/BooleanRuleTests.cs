using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class BooleanRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Active", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly BooleanRule _rule = new();

    private static AuditRule BooleanAuditRule() => new("active-boolean", "boolean", Severity.Error, Column: "Active");

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Active"] = value });

    [Fact]
    public void RuleId_IsBoolean()
    {
        _rule.RuleId.Should().Be("boolean");
    }

    [Theory]
    [InlineData("true")]
    [InlineData("True")]
    [InlineData("TRUE")]
    [InlineData("false")]
    [InlineData("False")]
    [InlineData("FALSE")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("yes")]
    [InlineData("Yes")]
    [InlineData("no")]
    [InlineData("No")]
    [InlineData("y")]
    [InlineData("Y")]
    [InlineData("n")]
    [InlineData("N")]
    [InlineData("si")]
    [InlineData("Si")]
    [InlineData("sí")]
    [InlineData("SÍ")]
    public void Evaluate_ReturnsNoFinding_ForAcceptedValues(string value)
    {
        _rule.Evaluate(BooleanAuditRule(), Columns, Row(1, value), Settings).Should().BeEmpty();
    }

    [Theory]
    [InlineData("maybe")]
    [InlineData("2")]
    [InlineData("t")]
    [InlineData("f")]
    [InlineData("verdadero")]
    public void Evaluate_ReturnsFinding_ForUnacceptedValues(string value)
    {
        var findings = _rule.Evaluate(BooleanAuditRule(), Columns, Row(2, value), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].RuleId.Should().Be("boolean");
        findings[0].Row.Should().Be(2);
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        _rule.Evaluate(BooleanAuditRule(), Columns, Row(3, ""), Settings).Should().BeEmpty();
    }
}
