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
/// Same fixture data as <see cref="CustomersGoldenTests"/>, run with <c>--redact-values</c>, to
/// pin the H-06 redaction contract: <c>value</c> is masked and <c>message</c> is neutral —
/// neither field may leak the original cell value — while <c>id</c>/<c>ruleId</c>/<c>severity</c>/
/// <c>column</c>/<c>row</c> stay intact for traceability.
/// </summary>
public class CustomersRedactedGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "customers-redacted");

    [Fact]
    public async Task CustomersRedactedFixture_MatchesExpectedReport()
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
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, outputPath, null, RedactValues: true);
            await useCase.ExecuteAsync(request);

            var reportJson = await File.ReadAllTextAsync(outputPath);

            // H-06: neither value nor message may leak the original cell value, anywhere in the
            // raw JSON — not just in the specific fields the DeepEquals comparison below covers.
            reportJson.Should().NotContain("john.doe@");
            reportJson.Should().NotContain("CUST-00003");
            reportJson.Should().NotContain("Suspended");
            reportJson.Should().NotContain("2026-13-40");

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
