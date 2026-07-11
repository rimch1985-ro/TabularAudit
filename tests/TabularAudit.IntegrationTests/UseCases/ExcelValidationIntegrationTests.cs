using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application;
using TabularAudit.Application.UseCases;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Infrastructure;
using TabularAudit.IntegrationTests.TestSupport;
using Xunit;

namespace TabularAudit.IntegrationTests.UseCases;

/// <summary>
/// End-to-end validation of <c>.xlsx</c> input through the full DI-composed pipeline, mirroring
/// what the CLI does. Workbooks are generated in-test with ClosedXML.
/// </summary>
public class ExcelValidationIntegrationTests : IDisposable
{
    private readonly List<string> _tempFiles = [];

    public void Dispose()
    {
        foreach (var file in _tempFiles)
        {
            File.Delete(file);
        }
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure();
        return services.BuildServiceProvider();
    }

    private string TempFile(string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.{extension}");
        _tempFiles.Add(path);
        return path;
    }

    private string CreateCustomersLikeWorkbook()
    {
        // Same shape and defects as samples/customers.csv, but with a decoy second sheet so the
        // "first sheet by default" behavior is what's actually exercised.
        var path = TempFile("xlsx");
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Customers");
        string[][] rows =
        [
            ["CustomerId", "Email", "Status", "CreatedAt"],
            ["CUST-00001", "ana.lopez@example.com", "Active", "2026-01-15"],
            ["CUST-00002", "carlos.perez@example.com", "Inactive", "2026-02-20"],
            ["CUST-00003", "", "Active", "2026-03-05"],
            ["CUST-00003", "maria.gomez@example.com", "Blocked", "2026-03-10"],
            ["CUST-00004", "john.doe@", "Active", "2026-04-01"],
            ["CUST-00005", "sofia.ramirez@example.com", "Suspended", "2026-05-12"],
            ["CUST-00006", "pedro.martinez@example.com", "Active", "2026-13-40"],
        ];
        for (var r = 0; r < rows.Length; r++)
        {
            for (var c = 0; c < rows[r].Length; c++)
            {
                sheet.Cell(r + 1, c + 1).Value = rows[r][c];
            }
        }

        var second = workbook.AddWorksheet("Notes");
        second.Cell(1, 1).Value = "ShouldNotBeRead";
        workbook.SaveAs(path);
        return path;
    }

    [Fact]
    public async Task ExecuteAsync_WithXlsx_ProducesSameFindingsAsEquivalentCsv()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var xlsxPath = CreateCustomersLikeWorkbook();
        var outputPath = TempFile("json");

        var request = new ValidateTabularFileRequest(
            xlsxPath,
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            outputPath,
            null,
            false);

        var result = await useCase.ExecuteAsync(request);

        result.Report.Summary.Result.Should().Be("FAILED");
        result.Report.Summary.ExitCode.Should().Be(1);
        result.Report.Summary.RowsAnalyzed.Should().Be(7);
        result.Report.Summary.ColumnsAnalyzed.Should().Be(4);
        result.Report.Summary.Findings.Error.Should().Be(3);
        result.Report.Summary.Findings.Warning.Should().Be(1);
        result.Report.Findings.Should().Contain(f => f.RuleId == "unique" && f.Row == 4 && f.Value == "CUST-00003");
        result.Report.Findings.Should().Contain(f => f.RuleId == "email" && f.Row == 5 && f.Severity == Severity.Warning);
        result.Report.Findings.Should().Contain(f => f.RuleId == "allowed_values" && f.Row == 6 && f.Value == "Suspended");
        result.Report.Findings.Should().Contain(f => f.RuleId == "date" && f.Row == 7 && f.Value == "2026-13-40");
        File.Exists(outputPath).Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_WithSheetName_ReadsTheRequestedSheet()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var xlsxPath = TempFile("xlsx");
        using (var workbook = new XLWorkbook())
        {
            // First sheet is clean; second sheet has the defect. Reading "Second" must find it.
            var first = workbook.AddWorksheet("First");
            first.Cell(1, 1).Value = "CustomerId";
            first.Cell(2, 1).Value = "CUST-001";
            var second = workbook.AddWorksheet("Second");
            second.Cell(1, 1).Value = "CustomerId";
            second.Cell(1, 2).Value = "Notes";
            // CustomerId left blank (violates required); Notes holds a real value so the row
            // counts as "used" — a row of only-empty cells would be invisible to LastRowUsed().
            second.Cell(2, 2).Value = "some note";
            workbook.SaveAs(xlsxPath);
        }

        var rulesPath = TempFile("json");
        await File.WriteAllTextAsync(rulesPath, """
            {
              "schemaVersion": "0.1",
              "dataset": "SheetTest",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": ["", "NULL"] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "customerid-required", "rule": "required", "column": "CustomerId", "severity": "error" }
              ]
            }
            """);

        var request = new ValidateTabularFileRequest(xlsxPath, rulesPath, TempFile("json"), "Second", false);

        var result = await useCase.ExecuteAsync(request);

        result.Report.Summary.Result.Should().Be("FAILED");
        result.Report.Findings.Should().ContainSingle(f => f.RuleId == "required" && f.Row == 1);
    }

    [Fact]
    public async Task ExecuteAsync_WithMissingSheet_ThrowsTechnicalError()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var xlsxPath = CreateCustomersLikeWorkbook();

        var request = new ValidateTabularFileRequest(
            xlsxPath,
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            null,
            "DoesNotExist",
            false);

        var act = async () => await useCase.ExecuteAsync(request);

        (await act.Should().ThrowAsync<TabularAuditException>())
            .Which.Message.Should().Contain("DoesNotExist");
    }

    [Fact]
    public async Task ExecuteAsync_WithXlsxAndRedactValues_DoesNotLeakOriginalValues()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var xlsxPath = CreateCustomersLikeWorkbook();
        var outputPath = TempFile("json");

        var request = new ValidateTabularFileRequest(
            xlsxPath,
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            outputPath,
            null,
            RedactValues: true);

        await useCase.ExecuteAsync(request);

        var reportJson = await File.ReadAllTextAsync(outputPath);
        reportJson.Should().NotContain("john.doe@");
        reportJson.Should().NotContain("CUST-00003");
        reportJson.Should().NotContain("Suspended");
        reportJson.Should().NotContain("2026-13-40");
        reportJson.Should().Contain("***REDACTED***");
    }
}
