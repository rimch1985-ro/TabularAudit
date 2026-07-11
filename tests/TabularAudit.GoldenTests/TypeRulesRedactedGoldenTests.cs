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
/// Same fixture data as <see cref="TypeRulesGoldenTests"/>, run with <c>--redact-values</c>, to
/// pin the H-06 redaction contract for the type rules: <c>value</c> masked, <c>message</c>
/// neutral, no original cell value ("abc", "7.5", "xyz", "maybe") anywhere in the raw JSON.
/// </summary>
public class TypeRulesRedactedGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "type-rules-redacted");

    [Fact]
    public async Task TypeRulesRedactedFixture_MatchesExpectedReport()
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
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, outputPath, null, RedactValues: true);
            await useCase.ExecuteAsync(request);

            var reportJson = await File.ReadAllTextAsync(outputPath);

            reportJson.Should().NotContain("\"abc\"");
            reportJson.Should().NotContain("7.5");
            reportJson.Should().NotContain("xyz");
            reportJson.Should().NotContain("maybe");

            var actual = JsonNode.Parse(reportJson);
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
