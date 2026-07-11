using FluentAssertions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.ValueObjects;
using TabularAudit.Infrastructure.Csv;
using TabularAudit.IntegrationTests.TestSupport;
using Xunit;

namespace TabularAudit.IntegrationTests.Csv;

public class CsvFileReaderTests
{
    private static readonly AuditSettings Settings = new(
        "es-NI",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL", "N/A", "-"]),
        new CsvSettings(",", "utf-8"));

    [Fact]
    public async Task ReadAsync_ReadsSamplesCustomersCsv()
    {
        var reader = new CsvFileReader();
        var path = Path.Combine(RepoPaths.Samples, "customers.csv");

        var dataset = await reader.ReadAsync(path, Settings, sheetName: null);

        dataset.Columns.Select(c => c.Name).Should().Equal("CustomerId", "Email", "Status", "CreatedAt");

        var rows = new List<TabularRow>();
        await foreach (var row in dataset.Rows)
        {
            rows.Add(row);
        }

        rows.Should().HaveCount(7);
        rows[0].RowNumber.Should().Be(1);
        rows[0].Values["CustomerId"].Should().Be("CUST-00001");
        rows[2].Values["Email"].Should().BeEmpty();
    }

    [Fact]
    public async Task ReadAsync_RespectsCustomDelimiter()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.csv");
        await File.WriteAllTextAsync(path, "CustomerId;Email\nCUST-001;jane@example.com\n");

        try
        {
            var reader = new CsvFileReader();
            var settings = Settings with { Csv = new CsvSettings(";", "utf-8") };

            var dataset = await reader.ReadAsync(path, settings, sheetName: null);

            dataset.Columns.Select(c => c.Name).Should().Equal("CustomerId", "Email");

            // Fully drain (and thereby dispose) the underlying file stream before the temp
            // file is deleted in `finally` — the reader only releases its handle once the
            // async-enumerable is exhausted or explicitly disposed.
            await foreach (var _ in dataset.Rows)
            {
            }
        }
        finally
        {
            File.Delete(path);
        }
    }
}
