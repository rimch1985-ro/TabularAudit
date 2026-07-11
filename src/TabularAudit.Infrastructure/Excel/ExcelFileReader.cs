using System.Globalization;
using ClosedXML.Excel;
using TabularAudit.Application.Abstractions;
using TabularAudit.Application.Rules;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Infrastructure.Excel;

/// <summary>
/// Reads <c>.xlsx</c> files via ClosedXML (MIT licensed, no Office/native dependency).
///
/// Behavior decisions, per the frozen spec (FR-1.2/1.6/1.7/1.8) and beta scope:
/// <list type="bullet">
/// <item>The first <em>used</em> row of the sheet is the header row; data rows follow through the
/// last used row. The whole sheet is materialized in memory — the spec explicitly allows
/// non-streaming reads with reasonable size limits for Excel, unlike CSV.</item>
/// <item>Sheet lookup is case-insensitive, matching Excel's own semantics: Excel itself forbids
/// two sheets whose names differ only by case, so no ambiguity is possible. A missing sheet is a
/// technical error (exit code 2).</item>
/// <item>Formulas are <b>never</b> evaluated (and macros never run): formula cells read their
/// <see cref="IXLCell.CachedValue"/> — the value Excel stored when it last calculated the file.
/// If no cached value exists (e.g. a file written programmatically without calculation), the
/// cell is treated as empty. <c>GetFormattedString()</c>/<c>Value</c> are deliberately avoided
/// for formula cells because ClosedXML silently evaluates the formula when the cache is empty
/// (verified empirically).</item>
/// <item>Typed cells are rendered to text deterministically: numbers with
/// <c>settings.culture</c> (so they round-trip through <see cref="CulturalParsing"/> in
/// <c>number</c>/<c>min</c>/<c>max</c> rules), dates as ISO <c>yyyy-MM-dd</c> (with
/// <c> HH:mm:ss</c> when a time component exists), booleans as Excel's visible
/// <c>TRUE</c>/<c>FALSE</c>. Machine-locale display formats are deliberately not used —
/// they would make results non-deterministic across machines.</item>
/// <item>An empty or duplicate header (under <c>settings.headers.caseSensitive</c>) is a
/// technical/structure error — the tabular model would be ambiguous.</item>
/// <item>A corrupt, non-OOXML, or password-protected/encrypted file is a technical error;
/// ClosedXML cannot open encrypted workbooks, which is the desired behavior.</item>
/// </list>
/// </summary>
public sealed class ExcelFileReader : IFileReader
{
    public bool CanRead(string filePath) => filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase);

    public Task<TabularDataset> ReadAsync(string filePath, AuditSettings settings, string? sheetName, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new TabularAuditException($"File not found: '{filePath}'.");
        }

        var culture = CulturalParsing.ResolveCulture(settings.Culture);

        // The workbook is fully materialized here and both stream and workbook are disposed
        // before returning, so no file handle outlives this call — even on failure.
        List<ColumnDefinition> columns;
        List<TabularRow> rows;
        try
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var workbook = new XLWorkbook(stream);

            var worksheet = ResolveWorksheet(workbook, sheetName, filePath);
            (columns, rows) = ReadSheet(worksheet, settings, culture, cancellationToken);
        }
        catch (TabularAuditException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new TabularAuditException(
                $"Unable to read '{filePath}' as an Excel (.xlsx) workbook. The file may be corrupted, not a valid .xlsx file, or password-protected. ({ex.Message})", ex);
        }

        return Task.FromResult(new TabularDataset(columns, ToAsyncRows(rows)));
    }

    private static IXLWorksheet ResolveWorksheet(XLWorkbook workbook, string? sheetName, string filePath)
    {
        if (string.IsNullOrWhiteSpace(sheetName))
        {
            var first = workbook.Worksheets.FirstOrDefault();
            return first ?? throw new TabularAuditException($"Excel file '{filePath}' contains no worksheets.");
        }

        if (!workbook.TryGetWorksheet(sheetName, out var worksheet))
        {
            var available = string.Join(", ", workbook.Worksheets.Select(w => $"'{w.Name}'"));
            throw new TabularAuditException($"Sheet '{sheetName}' was not found in '{filePath}'. Available sheets: {available}.");
        }

        return worksheet;
    }

    private static (List<ColumnDefinition> Columns, List<TabularRow> Rows) ReadSheet(
        IXLWorksheet worksheet, AuditSettings settings, CultureInfo culture, CancellationToken cancellationToken)
    {
        var headerRow = worksheet.FirstRowUsed();
        if (headerRow is null)
        {
            throw new TabularAuditException($"Sheet '{worksheet.Name}' is empty — it has no header row.");
        }

        var firstColumn = worksheet.FirstColumnUsed()!.ColumnNumber();
        var lastColumn = worksheet.LastColumnUsed()!.ColumnNumber();
        var lastRow = worksheet.LastRowUsed()!.RowNumber();

        var comparer = settings.Headers.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var seenHeaders = new HashSet<string>(comparer);
        var columns = new List<ColumnDefinition>(lastColumn - firstColumn + 1);

        for (var col = firstColumn; col <= lastColumn; col++)
        {
            var rawHeader = CellToString(headerRow.Cell(col), culture);
            var name = settings.Headers.Trim ? rawHeader.Trim() : rawHeader;

            if (string.IsNullOrEmpty(name))
            {
                throw new TabularAuditException(
                    $"Sheet '{worksheet.Name}' has an empty header in column {col} (row {headerRow.RowNumber()}). Every column in the header row must have a name.");
            }

            if (!seenHeaders.Add(name))
            {
                throw new TabularAuditException(
                    $"Sheet '{worksheet.Name}' has a duplicate header '{name}'. Column names must be unique for the tabular model to be unambiguous.");
            }

            columns.Add(new ColumnDefinition(name, col - firstColumn));
        }

        var rows = new List<TabularRow>();
        var rowNumber = 0;
        for (var rowIndex = headerRow.RowNumber() + 1; rowIndex <= lastRow; rowIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            rowNumber++;

            var sheetRow = worksheet.Row(rowIndex);
            var values = new Dictionary<string, string?>(columns.Count, comparer);
            foreach (var column in columns)
            {
                var raw = CellToString(sheetRow.Cell(firstColumn + column.Index), culture);
                values[column.Name] = settings.Values.Trim ? raw.Trim() : raw;
            }

            rows.Add(new TabularRow(rowNumber, values));
        }

        return (columns, rows);
    }

    private static string CellToString(IXLCell cell, CultureInfo culture)
    {
        // Formula cells: read only the value Excel cached at its last calculation. Never call
        // Value/GetFormattedString here — ClosedXML evaluates the formula when the cache is
        // empty, which the spec forbids (no formula execution, ever).
        var value = cell.HasFormula ? cell.CachedValue : cell.Value;

        return value.Type switch
        {
            XLDataType.Blank => string.Empty,
            XLDataType.Text => value.GetText(),
            XLDataType.Number => value.GetNumber().ToString(culture),
            XLDataType.Boolean => value.GetBoolean() ? "TRUE" : "FALSE",
            XLDataType.DateTime => FormatDateTime(value.GetDateTime()),
            XLDataType.TimeSpan => value.GetTimeSpan().ToString(),
            XLDataType.Error => value.GetError().ToString(),
            _ => value.ToString() ?? string.Empty,
        };
    }

    private static string FormatDateTime(DateTime dateTime) =>
        dateTime.TimeOfDay == TimeSpan.Zero
            ? dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static async IAsyncEnumerable<TabularRow> ToAsyncRows(IReadOnlyList<TabularRow> rows)
    {
        foreach (var row in rows)
        {
            yield return row;
        }

        await Task.CompletedTask;
    }
}
