using TabularAudit.Application.Abstractions;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using TabularAudit.Infrastructure.Csv;
using TabularAudit.Infrastructure.Excel;

namespace TabularAudit.Infrastructure.Readers;

/// <summary>
/// Minimal <see cref="IFileReader"/> selector that picks <see cref="CsvFileReader"/> or
/// <see cref="ExcelFileReader"/> by file extension. This class only resolves which reader
/// applies; it does not parse anything itself. Other formats (`.xls`, JSON, Parquet, TSV, ...)
/// are explicit v0.1 non-goals, so an unsupported extension is a clean technical error
/// (exit code 2), not an "implementation pending" condition.
/// </summary>
public sealed class FileReaderSelector : IFileReader
{
    private readonly IReadOnlyList<IFileReader> _readers;

    public FileReaderSelector(CsvFileReader csvFileReader, ExcelFileReader excelFileReader)
    {
        _readers = [csvFileReader, excelFileReader];
    }

    public bool CanRead(string filePath) => _readers.Any(r => r.CanRead(filePath));

    public Task<TabularDataset> ReadAsync(string filePath, AuditSettings settings, string? sheetName, CancellationToken cancellationToken = default)
    {
        var reader = _readers.FirstOrDefault(r => r.CanRead(filePath));
        if (reader is null)
        {
            throw new TabularAuditException($"Unsupported file format: '{filePath}'. Supported formats: .csv, .xlsx.");
        }

        return reader.ReadAsync(filePath, settings, sheetName, cancellationToken);
    }
}
