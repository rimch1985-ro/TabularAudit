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
/// input.xlsx + rules.json → expected-report.json for the v0.1.0-beta Excel reader. Unlike the
/// CSV fixtures, <c>input.xlsx</c> is generated at test time (deterministic, code below) instead
/// of committing a binary — the input stays reviewable as code and can't rot silently. Typed
/// cells (number, date, boolean) are deliberately used so the fixture pins the reader's
/// deterministic text rendering (culture numbers, ISO dates, TRUE/FALSE) as well as the findings.
/// </summary>
public class ExcelBasicGoldenTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "excel-basic");

    [Fact]
    public async Task ExcelBasicFixture_MatchesExpectedReport()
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
            // Row 1: fully valid (typed number, typed date, typed boolean).
            sheet.Cell(2, 1).Value = "A-001";
            sheet.Cell(2, 2).Value = 50;
            sheet.Cell(2, 3).Value = new DateTime(2026, 1, 15);
            sheet.Cell(2, 4).Value = true;
            // Row 2: Amount above max.
            sheet.Cell(3, 1).Value = "A-002";
            sheet.Cell(3, 2).Value = 150;
            sheet.Cell(3, 3).Value = new DateTime(2026, 2, 20);
            sheet.Cell(3, 4).Value = false;
            // Row 3: CreatedAt is not a date.
            sheet.Cell(4, 1).Value = "A-003";
            sheet.Cell(4, 2).Value = 50;
            sheet.Cell(4, 3).Value = "not-a-date";
            sheet.Cell(4, 4).Value = true;
            // Row 4: Active is not a boolean.
            sheet.Cell(5, 1).Value = "A-004";
            sheet.Cell(5, 2).Value = 50;
            sheet.Cell(5, 3).Value = new DateTime(2026, 3, 5);
            sheet.Cell(5, 4).Value = "maybe";
            workbook.SaveAs(xlsxPath);
        }

        var useCase = new ValidateTabularFileUseCase(
            new FileReaderSelector(new CsvFileReader(), new ExcelFileReader()),
            new JsonRuleLoader(),
            new RuleEngine([new RequiredRule(), new EmailRule(), new AllowedValuesRule(), new DateRule(), new MinRule(), new MaxRule(), new MinLengthRule(), new MaxLengthRule(), new RegexRule(), new NumberRule(), new IntegerRule(), new DecimalRule(), new BooleanRule()]),
            new JsonReportWriter());

        try
        {
            var request = new ValidateTabularFileRequest(xlsxPath, rulesPath, outputPath, null, false);
            await useCase.ExecuteAsync(request);

            var actual = JsonNode.Parse(await File.ReadAllTextAsync(outputPath));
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
