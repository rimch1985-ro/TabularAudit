using ClosedXML.Excel;
using FluentAssertions;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using TabularAudit.Infrastructure.Csv;
using TabularAudit.Infrastructure.Excel;
using TabularAudit.Infrastructure.Readers;
using Xunit;

namespace TabularAudit.IntegrationTests.Readers;

public class FileReaderSelectorTests
{
    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly FileReaderSelector _selector = new(new CsvFileReader(), new ExcelFileReader());

    [Theory]
    [InlineData("data.csv", true)]
    [InlineData("data.CSV", true)]
    [InlineData("data.xlsx", true)]
    [InlineData("data.XLSX", true)]
    [InlineData("data.xls", false)]
    [InlineData("data.txt", false)]
    [InlineData("data.parquet", false)]
    public void CanRead_RoutesByExtension(string filePath, bool expected)
    {
        _selector.CanRead(filePath).Should().Be(expected);
    }

    [Fact]
    public async Task ReadAsync_RoutesCsvToCsvReader()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.csv");
        await File.WriteAllTextAsync(path, "Code\nOK\n");

        try
        {
            var dataset = await _selector.ReadAsync(path, Settings, sheetName: null);

            dataset.Columns.Single().Name.Should().Be("Code");
            await foreach (var _ in dataset.Rows)
            {
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadAsync_RoutesXlsxToExcelReader()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.xlsx");
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = "Code";
            sheet.Cell(2, 1).Value = "OK";
            workbook.SaveAs(path);
        }

        try
        {
            var dataset = await _selector.ReadAsync(path, Settings, sheetName: null);

            dataset.Columns.Single().Name.Should().Be("Code");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReadAsync_Throws_ForUnsupportedExtension()
    {
        var act = async () => await _selector.ReadAsync("data.xls", Settings, sheetName: null);

        (await act.Should().ThrowAsync<TabularAuditException>())
            .Which.Message.Should().Contain(".csv, .xlsx", "the error should tell the user which formats ARE supported");
    }
}
