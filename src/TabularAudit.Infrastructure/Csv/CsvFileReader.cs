using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using TabularAudit.Application.Abstractions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Infrastructure.Csv;

/// <summary>
/// Reads <c>.csv</c> files via CsvHelper (MIT licensed, streaming, quote-aware — hand-rolled
/// delimiter splitting would silently break on quoted fields containing the delimiter or
/// newlines, which the frozen spec's streaming/reliability requirements rule out).
/// </summary>
public sealed class CsvFileReader : IFileReader
{
    public bool CanRead(string filePath) => filePath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);

    public Task<TabularDataset> ReadAsync(string filePath, AuditSettings settings, string? sheetName, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new TabularAuditException($"File not found: '{filePath}'.");
        }

        var encoding = ResolveEncoding(settings.Csv.Encoding);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = settings.Csv.Delimiter,
            HasHeaderRecord = true,
        };

        StreamReader streamReader;
        CsvReader csvReader;
        try
        {
            streamReader = new StreamReader(filePath, encoding, detectEncodingFromByteOrderMarks: true);
            csvReader = new CsvReader(streamReader, config);

            if (!csvReader.Read() || !csvReader.ReadHeader() || csvReader.HeaderRecord is null)
            {
                streamReader.Dispose();
                throw new TabularAuditException($"CSV file '{filePath}' has no header row.");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TabularAuditException($"Unable to read file '{filePath}': {ex.Message}", ex);
        }

        var headerRecord = csvReader.HeaderRecord;
        var columns = new List<ColumnDefinition>(headerRecord.Length);
        for (var i = 0; i < headerRecord.Length; i++)
        {
            var name = settings.Headers.Trim ? headerRecord[i].Trim() : headerRecord[i];
            columns.Add(new ColumnDefinition(name, i));
        }

        var comparer = settings.Headers.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var dataset = new TabularDataset(columns, ReadRowsAsync(csvReader, streamReader, columns, settings, comparer, cancellationToken));
        return Task.FromResult(dataset);
    }

    private static async IAsyncEnumerable<TabularRow> ReadRowsAsync(
        CsvReader csvReader,
        StreamReader streamReader,
        IReadOnlyList<ColumnDefinition> columns,
        AuditSettings settings,
        StringComparer comparer,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using (streamReader)
        using (csvReader)
        {
            var rowNumber = 0;
            while (await csvReader.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                rowNumber++;

                var values = new Dictionary<string, string?>(columns.Count, comparer);
                foreach (var column in columns)
                {
                    var raw = csvReader.GetField(column.Index);
                    values[column.Name] = settings.Values.Trim ? raw?.Trim() : raw;
                }

                yield return new TabularRow(rowNumber, values);
            }
        }
    }

    private static Encoding ResolveEncoding(string encodingName)
    {
        try
        {
            return encodingName.Trim().ToLowerInvariant() switch
            {
                "utf-8" or "utf8" => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                "latin1" or "iso-8859-1" => Encoding.Latin1,
                "ascii" or "us-ascii" => Encoding.ASCII,
                _ => Encoding.GetEncoding(encodingName),
            };
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8;
        }
    }
}
