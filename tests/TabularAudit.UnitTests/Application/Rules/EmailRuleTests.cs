using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class EmailRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("Email", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly EmailRule _rule = new();

    [Fact]
    public void RuleId_IsEmail()
    {
        _rule.RuleId.Should().Be("email");
    }

    [Theory]
    [InlineData("ana.lopez@example.com")]
    [InlineData("a@b.co")]
    [InlineData("first.last@sub.domain.com")]
    public void Evaluate_ReturnsNoFinding_WhenEmailIsValid(string email)
    {
        var rule = new AuditRule("email-format", "email", Severity.Warning, Column: "Email");
        var row = new TabularRow(1, new Dictionary<string, string?> { ["Email"] = email });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("john.doe@")]
    [InlineData("no-at-sign.com")]
    [InlineData("two@at@signs.com")]
    [InlineData("has space@example.com")]
    [InlineData("trailing.dot@example.")]
    [InlineData("@example.com")]
    public void Evaluate_ReturnsFinding_WhenEmailIsInvalid(string email)
    {
        var rule = new AuditRule("email-format", "email", Severity.Warning, Column: "Email");
        var row = new TabularRow(5, new Dictionary<string, string?> { ["Email"] = email });

        var findings = _rule.Evaluate(rule, Columns, row, Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].Severity.Should().Be(Severity.Warning);
        findings[0].Row.Should().Be(5);
        findings[0].RuleId.Should().Be("email");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = new AuditRule("email-format", "email", Severity.Warning, Column: "Email");
        var row = new TabularRow(3, new Dictionary<string, string?> { ["Email"] = "" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().BeEmpty("empty values are deferred to a `required` rule, not duplicated here");
    }
}
