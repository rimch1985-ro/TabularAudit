using System.Text.Json.Nodes;
using FluentAssertions;
using TabularAudit.Application.Rules;
using TabularAudit.Application.UseCases;
using TabularAudit.Infrastructure.Csv;
using TabularAudit.Infrastructure.Excel;
using TabularAudit.Infrastructure.FileSystem;
using TabularAudit.Infrastructure.Json;
using TabularAudit.Infrastructure.Readers;
using TabularAudit.Infrastructure.Rules;
using Xunit;

namespace TabularAudit.GoldenTests;

/// <summary>
/// input.csv + rules.json → expected-report.json for the v0.1.0-alpha.4 type rules: <c>number</c>,
/// <c>integer</c>, <c>decimal</c>, <c>boolean</c>. Row 1 is fully valid (no findings); each row
/// after it violates exactly one rule, pinning the deterministic row-ascending /
/// JSON-declaration-order dispatch.
/// </summary>
public class TypeRulesGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "type-rules");

    [Fact]
    public async Task TypeRulesFixture_MatchesExpectedReport()
    {
        var csvPath = Path.Combine(FixtureDirectory, "input.csv");
        var rulesPath = Path.Combine(FixtureDirectory, "rules.json");
        var expectedPath = Path.Combine(FixtureDirectory, "expected-report.json");
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-golden-{Guid.NewGuid():N}.json");

        var useCase = new ValidateTabularFileUseCase(
            new FileReaderSelector(new CsvFileReader(), new ExcelFileReader()),
            new JsonRuleLoader(),
            new RuleEngine([new NumberRule(), new IntegerRule(), new DecimalRule(), new BooleanRule()]),
            new JsonReportWriter());

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, outputPath, null, false);
            await useCase.ExecuteAsync(request);

            var actual = JsonNode.Parse(await File.ReadAllTextAsync(outputPath));
            var expected = JsonNode.Parse(await File.ReadAllTextAsync(expectedPath));

            actual!["generatedAt"] = "STABLE_TIMESTAMP";
            actual["input"]!["file"] = "input.csv";
            actual["input"]!["rulesFile"] = "rules.json";

            JsonNode.DeepEquals(actual, expected)
                .Should().BeTrue($"normalized actual report was:\n{actual.ToJsonString()}\n\nexpected was:\n{expected!.ToJsonString()}");
        }
        finally
        {
            File.Delete(outputPath);
        }
    }
}
