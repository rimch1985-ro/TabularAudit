using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class RequiredColumnEvaluatorTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns =
    [
        new ColumnDefinition("CustomerId", 0),
        new ColumnDefinition("Email", 1),
    ];

    [Fact]
    public void Evaluate_ReturnsErrorFinding_WhenColumnIsMissing()
    {
        var rule = new AuditRule("email-column", "required_column", Severity.Error, Column: "Phone");

        var finding = RequiredColumnEvaluator.Evaluate(rule, Columns, caseSensitiveHeaders: false);

        finding.Should().NotBeNull();
        finding!.Severity.Should().Be(Severity.Error);
        finding.Row.Should().BeNull();
        finding.Value.Should().BeNull();
        finding.Message.Should().Contain("Phone");
    }

    [Fact]
    public void Evaluate_ReturnsNull_WhenColumnExists()
    {
        var rule = new AuditRule("email-column", "required_column", Severity.Error, Column: "Email");

        var finding = RequiredColumnEvaluator.Evaluate(rule, Columns, caseSensitiveHeaders: false);

        finding.Should().BeNull();
    }

    [Fact]
    public void Evaluate_RespectsCaseSensitivity_WhenHeadersAreCaseSensitive()
    {
        var rule = new AuditRule("email-column", "required_column", Severity.Error, Column: "email");

        var finding = RequiredColumnEvaluator.Evaluate(rule, Columns, caseSensitiveHeaders: true);

        finding.Should().NotBeNull("'email' does not match 'Email' under case-sensitive comparison");
    }

    [Fact]
    public void Evaluate_UsesConfiguredSeverity()
    {
        var rule = new AuditRule("phone-column", "required_column", Severity.Warning, Column: "Phone");

        var finding = RequiredColumnEvaluator.Evaluate(rule, Columns, caseSensitiveHeaders: false);

        finding!.Severity.Should().Be(Severity.Warning);
    }
}
