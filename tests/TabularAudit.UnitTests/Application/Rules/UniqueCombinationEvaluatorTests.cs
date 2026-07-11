using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class UniqueCombinationEvaluatorTests
{
    private static readonly IReadOnlyList<ColumnDefinition> Columns =
    [
        new ColumnDefinition("CustomerId", 0),
        new ColumnDefinition("ProductId", 1),
    ];

    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private static readonly AuditRule Rule = new(
        "customer-product-unique",
        "unique_combination",
        Severity.Error,
        Columns: ["CustomerId", "ProductId"]);

    [Fact]
    public void EvaluateColumnsExist_ReturnsNull_WhenAllColumnsExist()
    {
        var finding = UniqueCombinationEvaluator.EvaluateColumnsExist(Rule, Columns, caseSensitiveHeaders: false);

        finding.Should().BeNull();
    }

    [Fact]
    public void EvaluateColumnsExist_ReturnsFinding_WhenAColumnIsMissing()
    {
        var rule = Rule with { Columns = ["CustomerId", "Phone"] };

        var finding = UniqueCombinationEvaluator.EvaluateColumnsExist(rule, Columns, caseSensitiveHeaders: false);

        finding.Should().NotBeNull();
        finding!.Message.Should().Contain("Phone");
    }

    [Fact]
    public void Evaluate_ReturnsNoFinding_ForUniqueCombinations()
    {
        var seen = new HashSet<string>();

        var first = UniqueCombinationEvaluator.Evaluate(Rule, Row(1, "CUST-001", "PROD-A"), Settings, seen);
        var second = UniqueCombinationEvaluator.Evaluate(Rule, Row(2, "CUST-001", "PROD-B"), Settings, seen);

        first.Should().BeNull();
        second.Should().BeNull("same CustomerId but a different ProductId is a different combination");
    }

    [Fact]
    public void Evaluate_ReturnsFinding_OnDuplicateCombination()
    {
        var seen = new HashSet<string>();

        var first = UniqueCombinationEvaluator.Evaluate(Rule, Row(1, "CUST-001", "PROD-A"), Settings, seen);
        var second = UniqueCombinationEvaluator.Evaluate(Rule, Row(5, "CUST-001", "PROD-A"), Settings, seen);

        first.Should().BeNull();
        second.Should().NotBeNull();
        second!.Row.Should().Be(5);
        second.Value.Should().Contain("CUST-001").And.Contain("PROD-A");
    }

    [Fact]
    public void Evaluate_IgnoresRow_WhenEveryColumnValueIsEmpty()
    {
        var seen = new HashSet<string>();

        var first = UniqueCombinationEvaluator.Evaluate(Rule, Row(1, "", ""), Settings, seen);
        var second = UniqueCombinationEvaluator.Evaluate(Rule, Row(2, "", ""), Settings, seen);

        first.Should().BeNull("a fully-empty combination is deferred to `required`, not duplicated here");
        second.Should().BeNull();
    }

    [Fact]
    public void Evaluate_StillChecksDuplicates_WhenOnlySomeColumnValuesAreEmpty()
    {
        var seen = new HashSet<string>();

        var first = UniqueCombinationEvaluator.Evaluate(Rule, Row(1, "CUST-001", ""), Settings, seen);
        var second = UniqueCombinationEvaluator.Evaluate(Rule, Row(2, "CUST-001", ""), Settings, seen);

        first.Should().BeNull("first occurrence is always valid");
        second.Should().NotBeNull("a partially-empty combination is still checked for duplicates");
    }

    private static TabularRow Row(int rowNumber, string? customerId, string? productId) =>
        new(rowNumber, new Dictionary<string, string?> { ["CustomerId"] = customerId, ["ProductId"] = productId });
}
