using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class RequiredRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("CustomerId", 0)];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL", "N/A", "-"]),
        new CsvSettings(",", "utf-8"));

    private readonly RequiredRule _rule = new();

    [Fact]
    public void RuleId_IsRequired()
    {
        _rule.RuleId.Should().Be("required");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsPresent()
    {
        var rule = new AuditRule("customerid-required", "required", Severity.Error, Column: "CustomerId");
        var row = new TabularRow(1, new Dictionary<string, string?> { ["CustomerId"] = "CUST-001" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_WhenValueIsEmpty()
    {
        var rule = new AuditRule("customerid-required", "required", Severity.Error, Column: "CustomerId");
        var row = new TabularRow(3, new Dictionary<string, string?> { ["CustomerId"] = "" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].Row.Should().Be(3);
        findings[0].Column.Should().Be("CustomerId");
        findings[0].Severity.Should().Be(Severity.Error);
    }

    [Theory]
    [InlineData("NULL")]
    [InlineData("N/A")]
    [InlineData("-")]
    public void Evaluate_ReturnsFinding_WhenValueMatchesConfiguredEmptyValues(string emptyValue)
    {
        var rule = new AuditRule("customerid-required", "required", Severity.Error, Column: "CustomerId");
        var row = new TabularRow(5, new Dictionary<string, string?> { ["CustomerId"] = emptyValue });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().ContainSingle();
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenColumnDoesNotExistInRow()
    {
        var rule = new AuditRule("phone-required", "required", Severity.Error, Column: "Phone");
        var row = new TabularRow(1, new Dictionary<string, string?> { ["CustomerId"] = "CUST-001" });

        var findings = _rule.Evaluate(rule, Columns, row, Settings);

        findings.Should().BeEmpty("a missing column is reported once by required_column, not duplicated here");
    }
}
