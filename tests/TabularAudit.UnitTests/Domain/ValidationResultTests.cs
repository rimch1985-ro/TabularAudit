using FluentAssertions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Domain;

public class ValidationResultTests
{
    [Fact]
    public void Passed_IsFalse_WhenAnErrorFindingExists()
    {
        var result = new ValidationResult([
            new AuditFinding("f1", Severity.Error, "required", "Email", 2, null, "Missing required value"),
        ]);

        result.Passed.Should().BeFalse();
    }

    [Fact]
    public void Passed_IsTrue_WhenOnlyWarningsOrInfoExist()
    {
        var result = new ValidationResult([
            new AuditFinding("f1", Severity.Warning, "email", "Email", 2, "bad@", "Invalid email format"),
            new AuditFinding("f2", Severity.Info, "note", "Status", 3, "Active", "Informational note"),
        ]);

        result.Passed.Should().BeTrue();
    }

    [Fact]
    public void Passed_IsTrue_WhenNoFindingsExist()
    {
        var result = new ValidationResult([]);

        result.Passed.Should().BeTrue();
    }
}
