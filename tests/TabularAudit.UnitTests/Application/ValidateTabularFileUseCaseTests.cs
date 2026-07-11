using FluentAssertions;
using TabularAudit.Application.Abstractions;
using TabularAudit.Application.UseCases;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;
using Xunit;

namespace TabularAudit.UnitTests.Application;

public class ValidateTabularFileUseCaseTests
{
    private static readonly AuditSettings Settings = new(
        "en-US",
        new HeaderSettings(true, false),
        new ValueParsingSettings(true, ["", "NULL"]),
        new CsvSettings(",", "utf-8"));

    [Fact]
    public void CanBeConstructed_WithMinimalFakes()
    {
        var useCase = new ValidateTabularFileUseCase(
            new FakeFileReader(EmptyDataset()),
            new FakeRuleLoader(EmptyRuleSet()),
            new FakeRuleEngine(new ValidationResult([])),
            new FakeReportWriter());

        useCase.Should().NotBeNull();
    }

    [Fact]
    public async Task ExecuteAsync_ThrowsTechnicalError_WhenFileDoesNotExist()
    {
        var useCase = new ValidateTabularFileUseCase(
            new FakeFileReader(EmptyDataset()),
            new FakeRuleLoader(EmptyRuleSet()),
            new FakeRuleEngine(new ValidationResult([])),
            new FakeReportWriter());

        var request = new ValidateTabularFileRequest("does-not-exist.csv", "does-not-exist-rules.json", null, null, false);

        var act = async () => await useCase.ExecuteAsync(request);

        await act.Should().ThrowAsync<TabularAuditException>();
    }

    [Fact]
    public async Task ExecuteAsync_ThrowsTechnicalErrorListingSupportedFormats_WhenFileExistsButExtensionIsUnsupported()
    {
        // N-06: the use case's own !CanRead guard runs before any reader is invoked, so its
        // message — not FileReaderSelector's — is what a caller actually sees. Both must name
        // the supported formats consistently.
        var tempFile = Path.Combine(Path.GetTempPath(), $"tabularaudit-test-{Guid.NewGuid():N}.xls");
        File.WriteAllText(tempFile, "placeholder");
        try
        {
            var useCase = new ValidateTabularFileUseCase(
                new UnreadableFileReader(),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult([])),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, false);

            var act = async () => await useCase.ExecuteAsync(request);

            var exception = (await act.Should().ThrowAsync<TabularAuditException>()).Which;
            exception.Message.Should().Contain("Unsupported file format");
            exception.Message.Should().Contain("Supported formats: .csv, .xlsx");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsFailedAndExitCode1_WhenAnErrorFindingExists()
    {
        var tempFile = CreateTempFile();
        try
        {
            var findings = new[]
            {
                new AuditFinding("f1", Severity.Error, "required", "Email", 2, null, "Missing required value"),
            };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings, RowsAnalyzed: 3)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, false);

            var result = await useCase.ExecuteAsync(request);

            result.Report.Summary.Result.Should().Be("FAILED");
            result.Report.Summary.ExitCode.Should().Be(1);
            result.Report.Summary.Findings.Error.Should().Be(1);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsPassedAndExitCode0_WhenNoErrorFindings()
    {
        var tempFile = CreateTempFile();
        try
        {
            var findings = new[]
            {
                new AuditFinding("f1", Severity.Warning, "email", "Email", 2, "bad@", "Invalid email format"),
            };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, false);

            var result = await useCase.ExecuteAsync(request);

            result.Report.Summary.Result.Should().Be("PASSED");
            result.Report.Summary.ExitCode.Should().Be(0);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_RedactsFindingValues_WhenRedactValuesRequested()
    {
        var tempFile = CreateTempFile();
        try
        {
            var findings = new[]
            {
                new AuditFinding("f1", Severity.Error, "required", "Email", 2, "sensitive@example.com", "Missing required value"),
            };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, RedactValues: true);

            var result = await useCase.ExecuteAsync(request);

            result.Report.Findings.Single().Value.Should().Be("***REDACTED***");
            result.Report.Input.Redacted.Should().BeTrue();
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Theory]
    [InlineData("email", "Invalid email format in column 'Email' at row 5: john.doe@", "Invalid email format.")]
    [InlineData("allowed_values", "Value 'Suspended' in column 'Status' at row 6 is not in the allowed catalog.", "Value is not in the allowed catalog.")]
    [InlineData("unique", "Duplicate value 'CUST-00003' in column 'CustomerId' at row 4.", "Duplicate value found.")]
    [InlineData("required", "Missing required value in column 'Email' at row 3.", "Required value is missing.")]
    [InlineData("date", "Invalid date value in column 'CreatedAt' at row 7: 2026-13-40", "Invalid date value.")]
    [InlineData("min", "Value '5' in column 'Amount' at row 2 is below the minimum allowed (10).", "Value is below the minimum allowed.")]
    [InlineData("max", "Value '150' in column 'Amount' at row 2 is above the maximum allowed (100).", "Value is above the maximum allowed.")]
    [InlineData("min_length", "Value 'AB' in column 'Code' at row 2 is shorter than the minimum length (4).", "Value is shorter than the minimum length.")]
    [InlineData("max_length", "Value 'ABCDEF' in column 'Code' at row 2 is longer than the maximum length (4).", "Value is longer than the maximum length.")]
    [InlineData("regex", "Value 'abcd-123' in column 'Code' at row 2 does not match the required pattern.", "Value does not match the required pattern.")]
    [InlineData("number", "Value 'abc' in column 'Amount' at row 2 is not a valid number.", "Invalid number value.")]
    [InlineData("integer", "Value '10.5' in column 'Quantity' at row 2 is not a valid integer.", "Invalid integer value.")]
    [InlineData("decimal", "Value 'abc' in column 'Amount' at row 2 is not a valid decimal value.", "Invalid decimal value.")]
    [InlineData("boolean", "Value 'maybe' in column 'Active' at row 2 is not a valid boolean.", "Invalid boolean value.")]
    public async Task ExecuteAsync_ReplacesMessageWithNeutralText_WhenRedactValuesRequested(string ruleId, string detailedMessage, string expectedNeutralMessage)
    {
        // H-06: masking `value` alone is not enough — the detailed message embeds the same raw
        // cell value as text, which would defeat the point of redaction.
        var tempFile = CreateTempFile();
        try
        {
            var findings = new[] { new AuditFinding("f1", Severity.Error, ruleId, "Column", 4, "raw-value", detailedMessage) };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, RedactValues: true);

            var result = await useCase.ExecuteAsync(request);

            var finding = result.Report.Findings.Single();
            finding.Message.Should().Be(expectedNeutralMessage);
            finding.Value.Should().Be("***REDACTED***");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_KeepsUniqueCombinationDuplicateMessageNeutral_ButStructuralMessageUnchanged()
    {
        var tempFile = CreateTempFile();
        try
        {
            var findings = new[]
            {
                // Row is set: an actual duplicate-combination finding — must become neutral.
                new AuditFinding("f1", Severity.Error, "unique_combination", null, 4, "CustomerId=CUST-001, ProductId=PROD-A", "Duplicate combination (CustomerId, ProductId) at row 4: CustomerId=CUST-001, ProductId=PROD-A"),
                // Row is null: the structural "missing column(s)" finding — names columns only,
                // never a cell value, so it must survive redaction unchanged.
                new AuditFinding("f2", Severity.Error, "unique_combination", null, null, null, "Missing column(s) for unique_combination: Phone"),
            };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, RedactValues: true);

            var result = await useCase.ExecuteAsync(request);

            var duplicateFinding = result.Report.Findings.Single(f => f.Id == "f1");
            duplicateFinding.Message.Should().Be("Duplicate combination found.");
            duplicateFinding.Value.Should().Be("***REDACTED***");

            var structuralFinding = result.Report.Findings.Single(f => f.Id == "f2");
            structuralFinding.Message.Should().Be("Missing column(s) for unique_combination: Phone");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_KeepsRequiredColumnMessageUnchanged_WhenRedactValuesRequested()
    {
        // required_column only ever names a column, never a cell value, so redaction must not
        // alter its message.
        var tempFile = CreateTempFile();
        try
        {
            var findings = new[]
            {
                new AuditFinding("email-column", Severity.Error, "required_column", "Email", null, null, "Missing required column: Email"),
            };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, RedactValues: true);

            var result = await useCase.ExecuteAsync(request);

            result.Report.Findings.Single().Message.Should().Be("Missing required column: Email");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_KeepsDetailedMessage_WhenRedactValuesNotRequested()
    {
        var tempFile = CreateTempFile();
        try
        {
            const string detailedMessage = "Invalid email format in column 'Email' at row 5: john.doe@";
            var findings = new[] { new AuditFinding("f1", Severity.Warning, "email", "Email", 5, "john.doe@", detailedMessage) };
            var useCase = new ValidateTabularFileUseCase(
                new FakeFileReader(EmptyDataset()),
                new FakeRuleLoader(EmptyRuleSet()),
                new FakeRuleEngine(new ValidationResult(findings)),
                new FakeReportWriter());

            var request = new ValidateTabularFileRequest(tempFile, tempFile, null, null, RedactValues: false);

            var result = await useCase.ExecuteAsync(request);

            var finding = result.Report.Findings.Single();
            finding.Message.Should().Be(detailedMessage);
            finding.Value.Should().Be("john.doe@");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    private static string CreateTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-test-{Guid.NewGuid():N}.tmp");
        File.WriteAllText(path, "placeholder");
        return path;
    }

    private static TabularDataset EmptyDataset() => new([], AsyncEnumerable.Empty<TabularRow>());

    private static RuleSet EmptyRuleSet() => new("0.1", "Test", Settings, []);

    private sealed class FakeFileReader(TabularDataset dataset) : IFileReader
    {
        public bool CanRead(string filePath) => true;

        public Task<TabularDataset> ReadAsync(string filePath, AuditSettings settings, string? sheetName, CancellationToken cancellationToken = default)
            => Task.FromResult(dataset);
    }

    private sealed class UnreadableFileReader : IFileReader
    {
        public bool CanRead(string filePath) => false;

        public Task<TabularDataset> ReadAsync(string filePath, AuditSettings settings, string? sheetName, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Should never be called: the use case must reject before invoking the reader.");
    }

    private sealed class FakeRuleLoader(RuleSet ruleSet) : IRuleLoader
    {
        public Task<RuleSet> LoadAsync(string rulesFilePath, CancellationToken cancellationToken = default)
            => Task.FromResult(ruleSet);
    }

    private sealed class FakeRuleEngine(ValidationResult result) : IRuleEngine
    {
        public void ValidateRules(IReadOnlyList<AuditRule> rules, AuditSettings settings)
        {
        }

        public Task<ValidationResult> ExecuteAsync(TabularDataset dataset, IReadOnlyList<AuditRule> rules, AuditSettings settings, CancellationToken cancellationToken = default)
            => Task.FromResult(result);
    }

    private sealed class FakeReportWriter : IReportWriter
    {
        public Task<string> WriteAsync(AuditReport report, string outputPath, CancellationToken cancellationToken = default)
            => Task.FromResult(outputPath);
    }
}
