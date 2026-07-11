using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class DateRuleTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns = [new ColumnDefinition("CreatedAt", 0)];

    private static AuditSettings SettingsWithCulture(string culture) => new(
        culture,
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditSettings Settings = SettingsWithCulture("en-US");

    private readonly DateRule _rule = new();

    private static AuditRule DateAuditRule(string? format = null, Severity severity = Severity.Error) =>
        new("createdat-date", "date", severity, Column: "CreatedAt", Format: format);

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["CreatedAt"] = value });

    [Fact]
    public void RuleId_IsDate()
    {
        _rule.RuleId.Should().Be("date");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForValidDateWithFormat()
    {
        var rule = DateAuditRule("yyyy-MM-dd");
        var findings = _rule.Evaluate(rule, Columns, Row(1, "2026-05-07"), Settings);

        findings.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_ForInvalidDateWithFormat()
    {
        var rule = DateAuditRule("yyyy-MM-dd");
        var findings = _rule.Evaluate(rule, Columns, Row(7, "2026-13-40"), Settings).ToList();

        findings.Should().ContainSingle();
        findings[0].Row.Should().Be(7);
        findings[0].RuleId.Should().Be("date");
    }

    [Fact]
    public void Evaluate_UsesCultureFallback_WhenFormatIsAbsent()
    {
        var rule = DateAuditRule(format: null);
        var findings = _rule.Evaluate(rule, Columns, Row(1, "05/07/2026"), Settings);

        findings.Should().BeEmpty("05/07/2026 is a valid en-US date (May 7th)");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_WhenValueIsEmpty()
    {
        var rule = DateAuditRule("yyyy-MM-dd");
        var findings = _rule.Evaluate(rule, Columns, Row(3, ""), Settings);

        findings.Should().BeEmpty("empty values are deferred to a `required` rule, not duplicated here");
    }

    [Fact]
    public void Evaluate_Throws_WhenCultureIsInvalidAndNoFormatGiven()
    {
        var rule = DateAuditRule(format: null);
        var settings = SettingsWithCulture("en_US_INVALID");

        var act = () => _rule.Evaluate(rule, Columns, Row(1, "2026-05-07"), settings).ToList();

        act.Should().Throw<TabularAuditException>();
    }

    [Fact]
    public void EnsureConfigured_DoesNotValidateCulture_WhenFormatIsGiven()
    {
        var rule = DateAuditRule("yyyy-MM-dd");
        var settings = SettingsWithCulture("en_US_INVALID");

        var act = () => DateRule.EnsureConfigured(rule, settings);

        act.Should().NotThrow("an explicit format makes the culture irrelevant for this rule");
    }
}
