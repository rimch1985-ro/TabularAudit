using TabularAudit.Application.Abstractions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;

namespace TabularAudit.Application.UseCases;

public sealed record ValidateTabularFileRequest(
    string FilePath,
    string RulesFilePath,
    string? OutputPath,
    string? SheetName,
    bool RedactValues);

/// <summary>
/// <see cref="Report"/> is the schema-defined output; <see cref="ReportPath"/> is the resolved
/// path it was written to (identical to the request's OutputPath when one was supplied),
/// surfaced so callers don't have to re-derive the default `./reports/...` path themselves.
/// </summary>
public sealed record ValidateTabularFileResult(AuditReport Report, string ReportPath);

public sealed class ValidateTabularFileUseCase
{
    private const string ToolName = "TabularAudit";
    private const string ToolVersion = "0.1.0";
    private const string RedactedPlaceholder = "***REDACTED***";

    private readonly IFileReader _fileReader;
    private readonly IRuleLoader _ruleLoader;
    private readonly IRuleEngine _ruleEngine;
    private readonly IReportWriter _reportWriter;

    public ValidateTabularFileUseCase(
        IFileReader fileReader,
        IRuleLoader ruleLoader,
        IRuleEngine ruleEngine,
        IReportWriter reportWriter)
    {
        _fileReader = fileReader;
        _ruleLoader = ruleLoader;
        _ruleEngine = ruleEngine;
        _reportWriter = reportWriter;
    }

    public async Task<ValidateTabularFileResult> ExecuteAsync(ValidateTabularFileRequest request, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(request.FilePath))
        {
            throw new TabularAuditException($"File not found: '{request.FilePath}'.");
        }

        if (!_fileReader.CanRead(request.FilePath))
        {
            // .csv/.xlsx are the fixed v0.1 formats per the frozen spec, so naming them here is
            // contract knowledge, not a layering leak into reader implementation details.
            throw new TabularAuditException($"Unsupported file format: '{request.FilePath}'. Supported formats: .csv, .xlsx.");
        }

        var ruleSet = await _ruleLoader.LoadAsync(request.RulesFilePath, cancellationToken);

        // Validated before the file is opened: a misconfigured rule must not leave an input
        // file handle open across a technical-error exit.
        _ruleEngine.ValidateRules(ruleSet.Rules, ruleSet.Settings);

        var dataset = await _fileReader.ReadAsync(request.FilePath, ruleSet.Settings, request.SheetName, cancellationToken);
        var validationResult = await _ruleEngine.ExecuteAsync(dataset, ruleSet.Rules, ruleSet.Settings, cancellationToken);

        var findings = request.RedactValues
            ? validationResult.Findings.Select(Redact).ToList()
            : validationResult.Findings.ToList();

        var errorCount = findings.Count(f => f.Severity == Severity.Error);
        var warningCount = findings.Count(f => f.Severity == Severity.Warning);
        var infoCount = findings.Count(f => f.Severity == Severity.Info);

        var result = errorCount > 0 ? "FAILED" : "PASSED";
        var exitCode = errorCount > 0 ? 1 : 0;

        var report = new AuditReport(
            ToolName,
            ToolVersion,
            ruleSet.SchemaVersion,
            DateTimeOffset.Now,
            new AuditReportInput(request.FilePath, request.RulesFilePath, ruleSet.Dataset, ruleSet.Settings.Culture, request.RedactValues),
            new AuditReportSummary(result, exitCode, validationResult.RowsAnalyzed, dataset.Columns.Count, new FindingCounts(errorCount, warningCount, infoCount)),
            findings);

        var outputPath = ResolveOutputPath(request);
        var writtenPath = await _reportWriter.WriteAsync(report, outputPath, cancellationToken);

        return new ValidateTabularFileResult(report, writtenPath);
    }

    /// <summary>
    /// With <c>--redact-values</c>, neither <c>value</c> nor <c>message</c> may contain the
    /// original cell value (H-06): a detailed message like "Invalid email format ... :
    /// john.doe@" would defeat the point of masking <c>value</c>. Structural findings that only
    /// ever name a column — <c>required_column</c>, and <c>unique_combination</c>'s own
    /// "missing column(s)" check (identifiable by having no <see cref="AuditFinding.Row"/>) —
    /// are left as-is, since a column name is not a cell value.
    /// </summary>
    private static AuditFinding Redact(AuditFinding finding) => finding with
    {
        Value = finding.Value is null ? null : RedactedPlaceholder,
        Message = NeutralMessage(finding),
    };

    private static string NeutralMessage(AuditFinding finding) => finding.RuleId switch
    {
        "required" => "Required value is missing.",
        "email" => "Invalid email format.",
        "allowed_values" => "Value is not in the allowed catalog.",
        "unique" => "Duplicate value found.",
        "unique_combination" when finding.Row is not null => "Duplicate combination found.",
        "date" => "Invalid date value.",
        "min" => "Value is below the minimum allowed.",
        "max" => "Value is above the maximum allowed.",
        "min_length" => "Value is shorter than the minimum length.",
        "max_length" => "Value is longer than the maximum length.",
        "regex" => "Value does not match the required pattern.",
        "number" => "Invalid number value.",
        "integer" => "Invalid integer value.",
        "decimal" => "Invalid decimal value.",
        "boolean" => "Invalid boolean value.",
        _ => finding.Message,
    };

    private static string ResolveOutputPath(ValidateTabularFileRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.OutputPath))
        {
            return request.OutputPath;
        }

        var fileName = Path.GetFileNameWithoutExtension(request.FilePath);
        return Path.Combine("reports", $"{fileName}-audit-report.json");
    }
}
