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
/// input.csv + rules.json → expected-report.json for the v0.1.0-alpha.3 numeric/length/pattern
/// rules: <c>min</c>, <c>max</c>, <c>min_length</c>, <c>max_length</c>, <c>regex</c>. Each data
/// row after the first violates exactly one rule, so the fixture also pins the deterministic
/// row-ascending / JSON-declaration-order dispatch: one finding per row, in row order.
/// </summary>
public class NumericAndLengthRulesGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "numeric-and-length-rules");

    [Fact]
    public async Task NumericAndLengthRulesFixture_MatchesExpectedReport()
    {
        var csvPath = Path.Combine(FixtureDirectory, "input.csv");
        var rulesPath = Path.Combine(FixtureDirectory, "rules.json");
        var expectedPath = Path.Combine(FixtureDirectory, "expected-report.json");
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-golden-{Guid.NewGuid():N}.json");

        var useCase = new ValidateTabularFileUseCase(
            new FileReaderSelector(new CsvFileReader(), new ExcelFileReader()),
            new JsonRuleLoader(),
            new RuleEngine([new RequiredRule(), new EmailRule(), new AllowedValuesRule(), new DateRule(), new MinRule(), new MaxRule(), new MinLengthRule(), new MaxLengthRule(), new RegexRule()]),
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
