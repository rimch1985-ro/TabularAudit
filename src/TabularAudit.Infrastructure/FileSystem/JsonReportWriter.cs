using System.Text.Json;
using System.Text.Json.Serialization;
using TabularAudit.Application.Abstractions;
using TabularAudit.Domain.Entities;

namespace TabularAudit.Infrastructure.FileSystem;

/// <summary>
/// Serializes an <see cref="AuditReport"/> to disk exactly per the frozen report schema
/// (tool/version/schemaVersion/generatedAt/input/summary/findings). Value redaction is a
/// business decision made by the use case before the report is built — this writer only
/// serializes whatever <see cref="AuditFinding.Value"/> it is given.
/// </summary>
public sealed class JsonReportWriter : IReportWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public async Task<string> WriteAsync(AuditReport report, string outputPath, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(outputPath);
        await JsonSerializer.SerializeAsync(stream, report, SerializerOptions, cancellationToken);

        return outputPath;
    }
}
