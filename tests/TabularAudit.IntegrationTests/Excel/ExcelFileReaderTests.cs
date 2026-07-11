using ClosedXML.Excel;
using FluentAssertions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using TabularAudit.Infrastructure.Excel;
using Xunit;

namespace TabularAudit.IntegrationTests.Excel;

/// <summary>
/// Tests for the real <see cref="ExcelFileReader"/>. Fixtures are generated in-test with
/// ClosedXML itself (already a transitive dependency via Infrastructure) instead of committing
/// binary files — inputs stay reviewable as code and can't rot silently.
/// </summary>
public class ExcelFileReaderTests : IDisposable
{
    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    private readonly List<string> _tempFiles = [];
    private readonly ExcelFileReader _reader = new();

    public void Dispose()
    {
        foreach (var file in _tempFiles)
        {
            File.Delete(file);
        }
    }

    private string TempXlsxPath()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.xlsx");
        _tempFiles.Add(path);
        return path;
    }

    [Fact]
    public void CanRead_ReturnsTrue_ForXlsx_AndFalse_ForCsvAndXls()
    {
        _reader.CanRead("customers.xlsx").Should().BeTrue();
        _reader.CanRead("customers.XLSX").Should().BeTrue();
        _reader.CanRead("customers.csv").Should().BeFalse();
        _reader.CanRead("customers.xls").Should().BeFalse("legacy .xls is out of scope");
    }

    [Fact]
    public async Task ReadAsync_ReadsFirstSheetByDefault_WithTypedCells()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = " Name ";
            sheet.Cell(1, 2).Value = "Amount";
            sheet.Cell(1, 3).Value = "CreatedAt";
            sheet.Cell(1, 4).Value = "Active";
            sheet.Cell(2, 1).Value = "Alice";
            sheet.Cell(2, 2).Value = 1250.5;
            sheet.Cell(2, 3).Value = new DateTime(2026, 5, 7);
            sheet.Cell(2, 4).Value = true;
            workbook.SaveAs(path);
        }

        var dataset = await _reader.ReadAsync(path, Settings, sheetName: null);

        dataset.Columns.Select(c => c.Name).Should().Equal("Name", "Amount", "CreatedAt", "Active");

        var rows = await CollectAsync(dataset.Rows);
        rows.Should().HaveCount(1);
        rows[0].Values["Name"].Should().Be("Alice");
        rows[0].Values["Amount"].Should().Be("1250.5", "numbers render with settings.culture (en-US)");
        rows[0].Values["CreatedAt"].Should().Be("2026-05-07", "typed dates render as deterministic ISO, not machine-locale display format");
        rows[0].Values["Active"].Should().Be("TRUE", "booleans render as Excel's visible representation");
    }

    [Fact]
    public async Task ReadAsync_ReadsNamedSheet_CaseInsensitively()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            workbook.AddWorksheet("First").Cell(1, 1).Value = "WrongSheet";
            var second = workbook.AddWorksheet("Second Sheet");
            second.Cell(1, 1).Value = "Code";
            second.Cell(2, 1).Value = "OK";
            workbook.SaveAs(path);
        }

        // Case-insensitive lookup matches Excel's own semantics: Excel forbids two sheets whose
        // names differ only by case, so this can never be ambiguous. Spaces in names work.
        var dataset = await _reader.ReadAsync(path, Settings, sheetName: "second sheet");

        dataset.Columns.Single().Name.Should().Be("Code");
        (await CollectAsync(dataset.Rows))[0].Values["Code"].Should().Be("OK");
    }

    [Fact]
    public async Task ReadAsync_Throws_WhenSheetDoesNotExist()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            workbook.AddWorksheet("Data").Cell(1, 1).Value = "Code";
            workbook.SaveAs(path);
        }

        var act = async () => await _reader.ReadAsync(path, Settings, sheetName: "Missing");

        (await act.Should().ThrowAsync<TabularAuditException>())
            .Which.Message.Should().Contain("Missing").And.Contain("'Data'", "the error should list available sheets");
    }

    [Fact]
    public async Task ReadAsync_Throws_WhenFileIsNotAValidXlsx()
    {
        var path = TempXlsxPath();
        await File.WriteAllTextAsync(path, "this is not an xlsx workbook");

        var act = async () => await _reader.ReadAsync(path, Settings, sheetName: null);

        await act.Should().ThrowAsync<TabularAuditException>();
    }

    [Fact]
    public async Task ReadAsync_Throws_WhenFileDoesNotExist()
    {
        var act = async () => await _reader.ReadAsync("does-not-exist.xlsx", Settings, sheetName: null);

        await act.Should().ThrowAsync<TabularAuditException>();
    }

    [Fact]
    public async Task ReadAsync_Throws_WhenSheetIsEmpty()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            workbook.AddWorksheet("Empty");
            workbook.SaveAs(path);
        }

        var act = async () => await _reader.ReadAsync(path, Settings, sheetName: null);

        (await act.Should().ThrowAsync<TabularAuditException>())
            .Which.Message.Should().Contain("empty");
    }

    [Fact]
    public async Task ReadAsync_Throws_WhenAHeaderCellIsEmpty()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = "Name";
            // Column 2 header left blank, but it has data below — ambiguous tabular model.
            sheet.Cell(2, 1).Value = "Alice";
            sheet.Cell(2, 2).Value = "orphan value";
            workbook.SaveAs(path);
        }

        var act = async () => await _reader.ReadAsync(path, Settings, sheetName: null);

        (await act.Should().ThrowAsync<TabularAuditException>())
            .Which.Message.Should().Contain("empty header");
    }

    [Fact]
    public async Task ReadAsync_Throws_WhenHeadersAreDuplicated()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = "Name";
            sheet.Cell(1, 2).Value = "name"; // duplicate under caseSensitive=false
            workbook.SaveAs(path);
        }

        var act = async () => await _reader.ReadAsync(path, Settings, sheetName: null);

        (await act.Should().ThrowAsync<TabularAuditException>())
            .Which.Message.Should().Contain("duplicate header");
    }

    [Fact]
    public async Task ReadAsync_ReadsCachedFormulaValue_WithoutEvaluatingFormulas()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = "Amount";
            sheet.Cell(1, 2).Value = "Doubled";
            sheet.Cell(2, 1).Value = 10;
            sheet.Cell(2, 2).FormulaA1 = "=A2*2";
            // Simulate what real Excel does on save: calculate and persist cached values.
            // (Verified empirically: plain SaveAs and RecalculateAllFormulas+SaveAs do NOT
            // persist the cache; only this save option does.)
            workbook.SaveAs(path, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        }

        var dataset = await _reader.ReadAsync(path, Settings, sheetName: null);
        var rows = await CollectAsync(dataset.Rows);

        rows[0].Values["Doubled"].Should().Be("20", "the cached value Excel stored is read; the formula itself is never executed");
    }

    [Fact]
    public async Task ReadAsync_TreatsFormulaWithoutCachedValueAsEmpty()
    {
        var path = TempXlsxPath();
        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.AddWorksheet("Data");
            sheet.Cell(1, 1).Value = "Amount";
            sheet.Cell(1, 2).Value = "Doubled";
            sheet.Cell(2, 1).Value = 10;
            sheet.Cell(2, 2).FormulaA1 = "=A2*2";
            // No recalculation: the file is saved with no cached value for the formula cell.
            workbook.SaveAs(path);
        }

        var dataset = await _reader.ReadAsync(path, Settings, sheetName: null);
        var rows = await CollectAsync(dataset.Rows);

        rows[0].Values["Doubled"].Should().Be("", "no cached value exists and the formula must not be evaluated");
    }

    private static async Task<List<TabularRow>> CollectAsync(IAsyncEnumerable<TabularRow> rows)
    {
        var list = new List<TabularRow>();
        await foreach (var row in rows)
        {
            list.Add(row);
        }

        return list;
    }
}
