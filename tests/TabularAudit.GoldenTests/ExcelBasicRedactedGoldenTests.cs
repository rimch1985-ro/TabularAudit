using System.Text.Json.Nodes;
using ClosedXML.Excel;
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
/// Same generated workbook as <see cref="ExcelBasicGoldenTests"/>, run with
/// <c>--redact-values</c>, pinning the H-06 redaction contract over Excel input at golden level:
/// <c>value</c> masked, <c>message</c> neutral, and no original cell value anywhere in the raw
/// JSON — including values that originated from typed Excel cells (number 150, text dates,
/// boolean-ish text).
/// </summary>
public class ExcelBasicRedactedGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "excel-basic-redacted");

    [Fact]
    public async Task ExcelBasicRedactedFixture_MatchesExpectedReport()
    {
        var xlsxPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-golden-{Guid.NewGuid():N}.xlsx");
        var rulesPath = Path.Combine(FixtureDirectory, "rules.json");
        var expectedPath = Path.Combine(FixtureDirectory, "expected-report.json");
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-golden-{Guid.NewGuid():N}.json");

        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = "Code";
            sheet.Cell(1, 2).Value = "Amount";
            sheet.Cell(1, 3).Value = "CreatedAt";
            sheet.Cell(1, 4).Value = "Active";
            sheet.Cell(2, 1).Value = "A-001";
            sheet.Cell(2, 2).Value = 50;
            sheet.Cell(2, 3).Value = new DateTime(2026, 1, 15);
            sheet.Cell(2, 4).Value = true;
            sheet.Cell(3, 1).Value = "A-002";
            sheet.Cell(3, 2).Value = 150; // above max
            sheet.Cell(3, 3).Value = new DateTime(2026, 2, 20);
            sheet.Cell(3, 4).Value = false;
            sheet.Cell(4, 1).Value = "A-003";
            sheet.Cell(4, 2).Value = 50;
            sheet.Cell(4, 3).Value = "not-a-date"; // invalid date
            sheet.Cell(4, 4).Value = true;
            sheet.Cell(5, 1).Value = "A-004";
            sheet.Cell(5, 2).Value = 50;
            sheet.Cell(5, 3).Value = new DateTime(2026, 3, 5);
            sheet.Cell(5, 4).Value = "maybe"; // invalid boolean
            workbook.SaveAs(xlsxPath);
        }

        var useCase = new ValidateTabularFileUseCase(
            new FileReaderSelector(new CsvFileReader(), new ExcelFileReader()),
            new JsonRuleLoader(),
            new RuleEngine([new RequiredRule(), new EmailRule(), new AllowedValuesRule(), new DateRule(), new MinRule(), new MaxRule(), new MinLengthRule(), new MaxLengthRule(), new RegexRule(), new NumberRule(), new IntegerRule(), new DecimalRule(), new BooleanRule()]),
            new JsonReportWriter());

        try
        {
            var request = new ValidateTabularFileRequest(xlsxPath, rulesPath, outputPath, null, RedactValues: true);
            await useCase.ExecuteAsync(request);

            var reportJson = await File.ReadAllTextAsync(outputPath);

            // H-06 over Excel: no original cell value may survive anywhere in the raw JSON.
            reportJson.Should().NotContain("150");
            reportJson.Should().NotContain("not-a-date");
            reportJson.Should().NotContain("maybe");

            var actual = JsonNode.Parse(reportJson);
            var expected = JsonNode.Parse(await File.ReadAllTextAsync(expectedPath));

            actual!["generatedAt"] = "STABLE_TIMESTAMP";
            actual["input"]!["file"] = "input.xlsx";
            actual["input"]!["rulesFile"] = "rules.json";

            JsonNode.DeepEquals(actual, expected)
                .Should().BeTrue($"normalized actual report was:\n{actual.ToJsonString()}\n\nexpected was:\n{expected!.ToJsonString()}");
        }
        finally
        {
            File.Delete(xlsxPath);
            File.Delete(outputPath);
        }
    }
}
