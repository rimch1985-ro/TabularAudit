using FluentAssertions;
using TabularAudit.Domain.Errors;
using TabularAudit.Infrastructure.Json;
using TabularAudit.IntegrationTests.TestSupport;
using Xunit;

namespace TabularAudit.IntegrationTests.Json;

public class JsonRuleLoaderTests
{
    [Fact]
    public async Task LoadAsync_LoadsSamplesCustomersRules()
    {
        var loader = new JsonRuleLoader();
        var path = Path.Combine(RepoPaths.Samples, "customers-rules.json");

        var ruleSet = await loader.LoadAsync(path);

        ruleSet.SchemaVersion.Should().Be("0.1");
        ruleSet.Dataset.Should().Be("Customers");
        ruleSet.Settings.Culture.Should().Be("es-NI");
        ruleSet.Settings.Csv.Delimiter.Should().Be(",");
        ruleSet.Rules.Should().HaveCount(7);
        ruleSet.Rules.Should().Contain(r => r.Id == "customerid-column" && r.Rule == "required_column");
        ruleSet.Rules.Should().Contain(r => r.Id == "customerid-required" && r.Rule == "required");
    }

    [Fact]
    public async Task LoadAsync_Throws_WhenFileDoesNotExist()
    {
        var loader = new JsonRuleLoader();

        var act = async () => await loader.LoadAsync("does-not-exist-rules.json");

        await act.Should().ThrowAsync<TabularAuditException>();
    }
}
