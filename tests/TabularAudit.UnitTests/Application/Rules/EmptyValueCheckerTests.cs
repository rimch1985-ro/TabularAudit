using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application.Rules;

public class EmptyValueCheckerTests
{
    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL", "N/A", "-"]),
        new CsvSettings(",", "utf-8"));

    [Theory]
    [InlineData("NULL")]
    [InlineData("null")]
    [InlineData("Null")]
    [InlineData("nUlL")]
    public void IsEmpty_MatchesConfiguredEmptyValues_RegardlessOfCase(string value)
    {
        // H-04: enterprise CSV/Excel exports mix "NULL"/"null"/"Null" interchangeably.
        EmptyValueChecker.IsEmpty(value, Settings).Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_ReturnsFalse_ForNonEmptyValue()
    {
        EmptyValueChecker.IsEmpty("CUST-001", Settings).Should().BeFalse();
    }

    [Fact]
    public void IsEmpty_ReturnsTrue_ForNullOrWhitespaceAfterTrim()
    {
        EmptyValueChecker.IsEmpty("   ", Settings).Should().BeTrue();
        EmptyValueChecker.IsEmpty(null, Settings).Should().BeTrue();
    }
}
