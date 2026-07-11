using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class UniqueEvaluatorTests
{
    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditRule Rule = new("customerid-unique", "unique", Severity.Error, Column: "CustomerId");

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForUniqueValues()
    {
        var seen = new HashSet<string>();

        var first = UniqueEvaluator.Evaluate(Rule, Row(1, "CUST-001"), Settings, seen);
        var second = UniqueEvaluator.Evaluate(Rule, Row(2, "CUST-002"), Settings, seen);

        first.Should().BeNull();
        second.Should().BeNull();
    }

    [Fact]
    public void Evaluate_ReturnsFinding_OnSecondOccurrence()
    {
        var seen = new HashSet<string>();

        var first = UniqueEvaluator.Evaluate(Rule, Row(1, "CUST-001"), Settings, seen);
        var second = UniqueEvaluator.Evaluate(Rule, Row(4, "CUST-001"), Settings, seen);

        first.Should().BeNull("the first occurrence is always valid");
        second.Should().NotBeNull();
        second!.Row.Should().Be(4);
        second.Value.Should().Be("CUST-001");
        second.Severity.Should().Be(Severity.Error);
    }

    [Fact]
    public void Evaluate_IgnoresEmptyValues()
    {
        var seen = new HashSet<string>();

        var first = UniqueEvaluator.Evaluate(Rule, Row(1, ""), Settings, seen);
        var second = UniqueEvaluator.Evaluate(Rule, Row(2, ""), Settings, seen);

        first.Should().BeNull("empty values are ignored, deferred to `required`");
        second.Should().BeNull();
    }

    private static TabularRow Row(int rowNumber, string? value) =>
        new(rowNumber, new Dictionary<string, string?> { ["CustomerId"] = value });
}
