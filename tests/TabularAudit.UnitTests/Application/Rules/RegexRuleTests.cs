using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class RegexRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Code", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly RegexRule _rule = new();

    private static AuditRule PatternAuditRule(string? pattern) => new("code-pattern", "regex", Severity.Error, Column: "Code", Pattern: pattern);

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["Code"] = value });

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueMatchesPattern()
    {
        var rule = PatternAuditRule(@"^[A-Z]{4}-\d{3}$");

        _rule.Evaluate(rule, Columns, Row(1, "ABCD-123"), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueDoesNotMatchPattern()
    {
        var rule = PatternAuditRule(@"^[A-Z]{4}-\d{3}$");
        var findings = _rule.Evaluate(rule, Columns, Row(2, "abcd-123"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].RuleId.Should().Be("regex");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = PatternAuditRule(@"^[A-Z]{4}-\d{3}$");

        _rule.Evaluate(rule, Columns, Row(3, ""), Settings).Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_Throws_WhenPatternIsAbsent()
    {
        var rule = PatternAuditRule(null);

        var act = () => _rule.Evaluate(rule, Columns, Row(1, "ABCD-123"), Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void Evaluate_Throws_WhenPatternIsEmpty()
    {
        var rule = PatternAuditRule("");

        var act = () => _rule.Evaluate(rule, Columns, Row(1, "ABCD-123"), Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void EnsureConfigured_Throws_WhenPatternIsInvalid()
    {
        var rule = PatternAuditRule("[unterminated");

        var act = () => RegexRule.EnsureConfigured(rule);

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void Evaluate_Throws_WhenPatternCausesCatastrophicBacktracking()
    {
        // Classic ReDoS pattern: nested quantifiers force exponential backtracking on a string
        // that almost-but-doesn't match. The 250ms match timeout must convert this into a clean
        // technical error instead of hanging.
        var rule = PatternAuditRule("^(a+)+$");
        var value = new string('a', 35) + "!";

        var act = () => _rule.Evaluate(rule, Columns, Row(1, value), Settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }
}
