using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class MaxLengthRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Code", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly MaxLengthRule _rule = new();

    private static AuditRule LengthAuditRule(int? maxLength) => new("code-max-length", "max_length", Severity.Error, Column: "Code", MaxLength: maxLength);

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Code"] = value });

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenLengthIsAllowed()
    {
        var rule = LengthAuditRule(4);

        _rule.Evaluate(rule, Columns, Row(1, "ABCD"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenLengthIsExcessive()
    {
        var rule = LengthAuditRule(4);
        var findings = _rule.Evaluate(rule, Columns, Row(2, "ABCDEF"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].RuleId.Should().Be("max_length");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = LengthAuditRule(4);

        _rule.Evaluate(rule, Columns, Row(3, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenMaxLengthIsNotConfigured()
    {
        var rule = LengthAuditRule(null);

        var act = () => _rule.Evaluate(rule, Columns, Row(1, "ABCD"), Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }
}
