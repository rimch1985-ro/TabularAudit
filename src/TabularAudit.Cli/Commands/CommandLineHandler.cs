using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application.UseCases;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Errors;

namespace TabularAudit.Cli.Commands;

public static class CommandLineHandler
{
    public static async Task<int> RunAsync(string[] args, IServiceProvider services)
    {
        if (args.Length == 0 || args[0] is "--help" or "-h")
        {
            PrintUsage();
            return 0;
        }

        if (args[0] != "validate")
        {
            Console.Error.WriteLine($"Unknown command: {args[0]}");
            PrintUsage();
            return 2;
        }

        var validateArgs = args[1..];

        if (validateArgs.Contains("--help") || validateArgs.Contains("-h"))
        {
            PrintValidateUsage();
            return 0;
        }

        ValidateCommandOptions options;
        try
        {
            options = ValidateCommandParser.Parse(validateArgs);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            PrintValidateUsage();
            return 2;
        }

        var useCase = services.GetRequiredService<ValidateTabularFileUseCase>();
        var request = new ValidateTabularFileRequest(options.File, options.RulesFile, options.Output, options.Sheet, options.RedactValues);

        try
        {
            var result = await useCase.ExecuteAsync(request);
            PrintSummary(result.Report, result.ReportPath);
            return result.Report.Summary.ExitCode;
        }
        catch (TabularAuditException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 2;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Safety net (H-01): any technical failure we did not anticipate — and therefore did
            // not wrap in a TabularAuditException — must still map to exit code 2, never be
            // reported as a data-validation result, and never surface a raw stack trace.
            Console.Error.WriteLine($"Unexpected technical error: {ex.Message}");
            return 2;
        }
    }

    private static void PrintSummary(AuditReport report, string reportPath)
    {
        Console.WriteLine("TabularAudit Report");
        Console.WriteLine("-------------------");
        Console.WriteLine();
        Console.WriteLine($"File: {report.Input.File}");
        Console.WriteLine($"Rules: {report.Input.RulesFile} (schemaVersion {report.SchemaVersion})");
        Console.WriteLine($"Culture: {report.Input.Culture}");
        Console.WriteLine($"Rows analyzed: {report.Summary.RowsAnalyzed}");
        Console.WriteLine($"Columns analyzed: {report.Summary.ColumnsAnalyzed}");
        Console.WriteLine();
        Console.WriteLine($"Result: {report.Summary.Result}");
        Console.WriteLine();
        Console.WriteLine("Findings:");
        Console.WriteLine($"  Errors:   {report.Summary.Findings.Error}");
        Console.WriteLine($"  Warnings: {report.Summary.Findings.Warning}");
        Console.WriteLine($"  Info:     {report.Summary.Findings.Info}");

        if (report.Findings.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Top issues:");
            foreach (var finding in report.Findings.Take(10))
            {
                var location = finding.Row is not null ? $" row {finding.Row}" : string.Empty;
                Console.WriteLine($"  [{finding.Severity.ToString().ToUpperInvariant()}] ({finding.RuleId}){location} {finding.Message}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"Report generated: {reportPath}");
        Console.WriteLine($"Exit code: {report.Summary.ExitCode}");
    }

    private static void PrintUsage()
    {
        Console.WriteLine("TabularAudit CLI");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  tabular-audit validate <file> --rules <rules-file> [options]");
        Console.WriteLine();
        Console.WriteLine("Run 'tabular-audit validate --help' for the full list of options.");
    }

    private static void PrintValidateUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  tabular-audit validate <file> --rules <rules-file> [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --rules <path>           Path to the JSON rules file (required)");
        Console.WriteLine("  --output <path>          Path for the JSON report (default ./reports/...)");
        Console.WriteLine("  --format <console|json>  Output format (default: both)");
        Console.WriteLine("  --sheet <name>           Excel sheet name (default: first sheet)");
        Console.WriteLine("  --redact-values          Mask sensitive values in the report");
        Console.WriteLine("  --help                   Show command help");
    }
}
