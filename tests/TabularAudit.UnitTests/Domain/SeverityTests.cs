using FluentAssertions;
using TabularAudit.Domain.Enums;
using Xunit;

namespace TabularAudit.UnitTests.Domain;

public class SeverityTests
{
    [Fact]
    public void Severity_HasErrorWarningAndInfo()
    {
        Enum.GetValues<Severity>().Should().BeEquivalentTo([Severity.Error, Severity.Warning, Severity.Info]);
    }
}
