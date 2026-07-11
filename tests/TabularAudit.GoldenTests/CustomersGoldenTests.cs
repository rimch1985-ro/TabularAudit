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
/// input.csv + rules.json → expected-report.json, pinning the "official" customers sample
/// scenario now that <c>unique</c>, <c>email</c>, <c>allowed_values</c>, and <c>date</c> are
/// implemented. This fixture is a self-contained copy of <c>samples/customers.csv</c> and
/// <c>samples/customers-rules.json</c> at the time it was written — it is intentionally *not*
/// read from <c>samples/</c> directly, so this golden report only changes when someone
/// deliberately updates the fixture, never as a side effect of editing the samples.
///
/// <c>generatedAt</c> and the input file paths are normalized before comparison since they are
/// run-dependent; everything else — including finding order — is compared as-is. The engine
/// produces findings in a deterministic order (structural first, then row by row ascending, then
/// JSON rule declaration order within a row), so no fragile "sort before compare" step is needed.
/// </summary>
public class CustomersGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "customers");

    [Fact]
    public async Task CustomersFixture_MatchesExpectedReport()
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
