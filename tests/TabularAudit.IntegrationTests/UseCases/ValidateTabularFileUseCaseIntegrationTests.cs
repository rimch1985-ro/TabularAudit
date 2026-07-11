using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application;
using TabularAudit.Application.UseCases;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Infrastructure;
using TabularAudit.IntegrationTests.TestSupport;
using Xunit;

namespace TabularAudit.IntegrationTests.UseCases;

public class ValidateTabularFileUseCaseIntegrationTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task ExecuteAsync_WithSamplesCustomers_ReturnsFailedFromUniqueAllowedValuesAndDate()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        var request = new ValidateTabularFileRequest(
            Path.Combine(RepoPaths.Samples, "customers.csv"),
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            outputPath,
            null,
            false);

        try
        {
            var result = await useCase.ExecuteAsync(request);

            // Now that unique, email, allowed_values, and date are all implemented,
            // samples/customers.csv genuinely violates three error-severity rules:
            // `customerid-unique` (CUST-00003 repeats), `status-catalog` (Status=Suspended is
            // not in the allowed catalog), and `createdat-date` (2026-13-40 is not a valid
            // yyyy-MM-dd date — month 13 doesn't exist). `email-format` also fires on
            // "john.doe@", but it is severity `warning` and must not by itself cause FAILED.
            result.Report.Summary.Result.Should().Be("FAILED");
            result.Report.Summary.ExitCode.Should().Be(1);
            result.Report.Summary.RowsAnalyzed.Should().Be(7);
            result.Report.Summary.ColumnsAnalyzed.Should().Be(4);
            result.Report.Summary.Findings.Error.Should().Be(3);
            result.Report.Summary.Findings.Warning.Should().Be(1);

            result.Report.Findings.Should().Contain(f => f.RuleId == "unique" && f.Severity == Severity.Error && f.Value == "CUST-00003");
            result.Report.Findings.Should().Contain(f => f.RuleId == "allowed_values" && f.Severity == Severity.Error && f.Value == "Suspended");
            result.Report.Findings.Should().Contain(f => f.RuleId == "date" && f.Severity == Severity.Error && f.Row == 7);
            result.Report.Findings.Should().Contain(f => f.RuleId == "email" && f.Severity == Severity.Warning);

            File.Exists(outputPath).Should().BeTrue();
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithSamplesCustomersAndRedactValues_MasksNonNullFindingValues()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        var request = new ValidateTabularFileRequest(
            Path.Combine(RepoPaths.Samples, "customers.csv"),
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            outputPath,
            null,
            RedactValues: true);

        try
        {
            var result = await useCase.ExecuteAsync(request);

            result.Report.Input.Redacted.Should().BeTrue();
            result.Report.Findings.Should().NotBeEmpty();
            result.Report.Findings.Where(f => f.Value is not null)
                .Should().OnlyContain(f => f.Value == "***REDACTED***");
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithSamplesCustomersAndRedactValues_MessagesDoNotContainOriginalValues()
    {
        // H-06: value alone being masked is not enough — a detailed message like
        // "Invalid email format ... : john.doe@" would defeat the point of redaction.
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        var request = new ValidateTabularFileRequest(
            Path.Combine(RepoPaths.Samples, "customers.csv"),
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            outputPath,
            null,
            RedactValues: true);

        try
        {
            var result = await useCase.ExecuteAsync(request);

            var allMessages = string.Join(" | ", result.Report.Findings.Select(f => f.Message));

            allMessages.Should().NotContain("john.doe@");
            allMessages.Should().NotContain("CUST-00003");
            allMessages.Should().NotContain("Suspended");
            allMessages.Should().NotContain("2026-13-40");

            // Traceability fields (id, ruleId, severity, column, row) must survive redaction —
            // only the raw cell value is stripped, from both `value` and `message`.
            var uniqueFinding = result.Report.Findings.Single(f => f.RuleId == "unique");
            uniqueFinding.Id.Should().Be("customerid-unique");
            uniqueFinding.Column.Should().Be("CustomerId");
            uniqueFinding.Row.Should().Be(4);
            uniqueFinding.Severity.Should().Be(Severity.Error);
            uniqueFinding.Message.Should().Be("Duplicate value found.");

            var allowedValuesFinding = result.Report.Findings.Single(f => f.RuleId == "allowed_values");
            allowedValuesFinding.Column.Should().Be("Status");
            allowedValuesFinding.Row.Should().Be(6);
            allowedValuesFinding.Message.Should().Be("Value is not in the allowed catalog.");

            var emailFinding = result.Report.Findings.Single(f => f.RuleId == "email");
            emailFinding.Column.Should().Be("Email");
            emailFinding.Row.Should().Be(5);
            emailFinding.Message.Should().Be("Invalid email format.");

            var dateFinding = result.Report.Findings.Single(f => f.RuleId == "date");
            dateFinding.Column.Should().Be("CreatedAt");
            dateFinding.Row.Should().Be(7);
            dateFinding.Message.Should().Be("Invalid date value.");
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithoutRedactValues_MessagesRemainDetailed()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        var request = new ValidateTabularFileRequest(
            Path.Combine(RepoPaths.Samples, "customers.csv"),
            Path.Combine(RepoPaths.Samples, "customers-rules.json"),
            outputPath,
            null,
            RedactValues: false);

        try
        {
            var result = await useCase.ExecuteAsync(request);

            var allMessages = string.Join(" | ", result.Report.Findings.Select(f => f.Message));

            allMessages.Should().Contain("john.doe@");
            allMessages.Should().Contain("CUST-00003");
            allMessages.Should().Contain("Suspended");
            allMessages.Should().Contain("2026-13-40");
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithTypeRules_GeneratesExpectedFindings()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", """
            Amount,Quantity,Price,Active
            100.50,10,20.00,true
            abc,5,30,yes
            50,7.5,40,1
            60,8,xyz,0
            70,9,50,maybe
            """);
        var rulesPath = CreateTempFile("json", """
            {
              "schemaVersion": "0.1",
              "dataset": "TypeRules",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": ["", "NULL"] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "amount-number", "rule": "number", "column": "Amount", "severity": "error" },
                { "id": "quantity-integer", "rule": "integer", "column": "Quantity", "severity": "error" },
                { "id": "price-decimal", "rule": "decimal", "column": "Price", "severity": "error" },
                { "id": "active-boolean", "rule": "boolean", "column": "Active", "severity": "error" }
              ]
            }
            """);
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, outputPath, null, false);

            var result = await useCase.ExecuteAsync(request);

            result.Report.Summary.Result.Should().Be("FAILED");
            result.Report.Summary.ExitCode.Should().Be(1);
            result.Report.Summary.Findings.Error.Should().Be(4);

            result.Report.Findings.Should().Contain(f => f.RuleId == "number" && f.Row == 2 && f.Value == "abc");
            result.Report.Findings.Should().Contain(f => f.RuleId == "integer" && f.Row == 3 && f.Value == "7.5");
            result.Report.Findings.Should().Contain(f => f.RuleId == "decimal" && f.Row == 4 && f.Value == "xyz");
            result.Report.Findings.Should().Contain(f => f.RuleId == "boolean" && f.Row == 5 && f.Value == "maybe");

            File.Exists(outputPath).Should().BeTrue();
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithTypeRulesAndRedactValues_DoesNotLeakOriginalValues()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", """
            Amount,Active
            100,true
            abc,maybe
            """);
        var rulesPath = CreateTempFile("json", """
            {
              "schemaVersion": "0.1",
              "dataset": "TypeRulesRedacted",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": ["", "NULL"] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "amount-number", "rule": "number", "column": "Amount", "severity": "error" },
                { "id": "active-boolean", "rule": "boolean", "column": "Active", "severity": "error" }
              ]
            }
            """);
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, outputPath, null, RedactValues: true);

            await useCase.ExecuteAsync(request);

            var reportJson = await File.ReadAllTextAsync(outputPath);

            reportJson.Should().NotContain("\"abc\"");
            reportJson.Should().NotContain("maybe");
            reportJson.Should().Contain("***REDACTED***");
            reportJson.Should().Contain("Invalid number value.");
            reportJson.Should().Contain("Invalid boolean value.");
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithMissingRequiredValue_ReturnsFailedAndExitCode1()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", "CustomerId,Email\nCUST-001,\nCUST-002,jane@example.com\n");
        var rulesPath = CreateTempFile("json", """
            {
              "schemaVersion": "0.1",
              "dataset": "Basic",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": ["", "NULL"] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "email-required", "rule": "required", "column": "Email", "severity": "error" }
              ]
            }
            """);
        var outputPath = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.json");

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, outputPath, null, false);

            var result = await useCase.ExecuteAsync(request);

            result.Report.Summary.Result.Should().Be("FAILED");
            result.Report.Summary.ExitCode.Should().Be(1);
            result.Report.Findings.Should().ContainSingle(f => f.RuleId == "required" && f.Row == 1);
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ThrowsTechnicalError_WhenCultureIsInvalid()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", "Amount\n50\n");
        var rulesPath = CreateTempFile("json", """
            {
              "schemaVersion": "0.1",
              "dataset": "Basic",
              "settings": {
                "culture": "en_US_INVALID",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": [""] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "amount-min", "rule": "min", "column": "Amount", "min": 10, "severity": "error" }
              ]
            }
            """);

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, null, null, false);

            var act = async () => await useCase.ExecuteAsync(request);

            await act.Should().ThrowAsync<TabularAuditException>();
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ThrowsTechnicalError_WhenRegexPatternIsInvalid()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", "Code\nABC\n");
        var rulesPath = CreateTempFile("json", """
            {
              "schemaVersion": "0.1",
              "dataset": "Basic",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": [""] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "code-pattern", "rule": "regex", "column": "Code", "pattern": "[unterminated", "severity": "error" }
              ]
            }
            """);

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, null, null, false);

            var act = async () => await useCase.ExecuteAsync(request);

            await act.Should().ThrowAsync<TabularAuditException>();
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ThrowsTechnicalError_WhenRegexPatternIsMissing()
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", "Code\nABC\n");
        var rulesPath = CreateTempFile("json", """
            {
              "schemaVersion": "0.1",
              "dataset": "Basic",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": [""] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "code-pattern", "rule": "regex", "column": "Code", "severity": "error" }
              ]
            }
            """);

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, null, null, false);

            var act = async () => await useCase.ExecuteAsync(request);

            await act.Should().ThrowAsync<TabularAuditException>();
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
        }
    }

    [Theory]
    [InlineData("min", "Amount")]
    [InlineData("max", "Amount")]
    public async Task ExecuteAsync_ThrowsTechnicalError_WhenMinOrMaxIsNotConfigured(string ruleType, string column)
    {
        using var provider = BuildProvider();
        var useCase = provider.GetRequiredService<ValidateTabularFileUseCase>();

        var csvPath = CreateTempFile("csv", $"{column}\n50\n");
        var rulesPath = CreateTempFile("json", $$"""
            {
              "schemaVersion": "0.1",
              "dataset": "Basic",
              "settings": {
                "culture": "en-US",
                "headers": { "trim": true, "caseSensitive": false },
                "values": { "trim": true, "emptyValues": [""] },
                "csv": { "delimiter": ",", "encoding": "utf-8" }
              },
              "rules": [
                { "id": "amount-{{ruleType}}", "rule": "{{ruleType}}", "column": "{{column}}", "severity": "error" }
              ]
            }
            """);

        try
        {
            var request = new ValidateTabularFileRequest(csvPath, rulesPath, null, null, false);

            var act = async () => await useCase.ExecuteAsync(request);

            await act.Should().ThrowAsync<TabularAuditException>();
        }
        finally
        {
            File.Delete(csvPath);
            File.Delete(rulesPath);
        }
    }

    private static string CreateTempFile(string extension, string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"tabularaudit-{Guid.NewGuid():N}.{extension}");
        File.WriteAllText(path, content);
        return path;
    }
}
