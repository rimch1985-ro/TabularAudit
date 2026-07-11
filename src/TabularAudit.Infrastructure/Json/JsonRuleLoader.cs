using System.Text.Json;
using TabularAudit.Application.Abstractions;
using TabularAudit.Domain.Entities;
using TabularAudit.Domain.Enums;
using TabularAudit.Domain.Errors;
using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Infrastructure.Json;

/// <summary>
/// Loads and validates the rules JSON file. Every failure here is a technical/execution error
/// (invalid JSON, unsupported schemaVersion, malformed rule) — never a data-validation finding —
/// so callers should map any <see cref="TabularAuditException"/> from this loader to exit code 2.
/// </summary>
public sealed class JsonRuleLoader : IRuleLoader
{
    private const string SupportedSchemaVersion = "0.1";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<RuleSet> LoadAsync(string rulesFilePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(rulesFilePath))
        {
            throw new TabularAuditException($"Rules file not found: '{rulesFilePath}'.");
        }

        RulesFileDto? dto;
        try
        {
            await using var stream = File.OpenRead(rulesFilePath);
            dto = await JsonSerializer.DeserializeAsync<RulesFileDto>(stream, SerializerOptions, cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new TabularAuditException($"Invalid rules JSON in '{rulesFilePath}': {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new TabularAuditException($"Unable to read rules file '{rulesFilePath}': {ex.Message}", ex);
        }

        if (dto is null)
        {
            throw new TabularAuditException($"Rules file '{rulesFilePath}' is empty or invalid.");
        }

        if (string.IsNullOrWhiteSpace(dto.SchemaVersion))
        {
            throw new TabularAuditException("Rules file is missing required field 'schemaVersion'.");
        }

        if (dto.SchemaVersion != SupportedSchemaVersion)
        {
            throw new TabularAuditException($"Unsupported schemaVersion '{dto.SchemaVersion}'. Expected '{SupportedSchemaVersion}'.");
        }

        if (dto.Rules is null || dto.Rules.Count == 0)
        {
            throw new TabularAuditException("Rules file must declare at least one rule in 'rules'.");
        }

        var rules = new List<AuditRule>(dto.Rules.Count);
        for (var i = 0; i < dto.Rules.Count; i++)
        {
            rules.Add(MapRule(dto.Rules[i], i));
        }

        var settings = MapSettings(dto.Settings, rulesFilePath);

        return new RuleSet(dto.SchemaVersion, dto.Dataset, settings, rules);
    }

    private static AuditRule MapRule(RuleDto ruleDto, int index)
    {
        if (string.IsNullOrWhiteSpace(ruleDto.Id))
        {
            throw new TabularAuditException($"Rule at index {index} is missing required field 'id'.");
        }

        if (string.IsNullOrWhiteSpace(ruleDto.Rule))
        {
            throw new TabularAuditException($"Rule '{ruleDto.Id}' is missing required field 'rule'.");
        }

        var severity = ParseSeverity(ruleDto.Severity, ruleDto.Id);

        return new AuditRule(
            ruleDto.Id,
            ruleDto.Rule,
            severity,
            ruleDto.Column,
            ruleDto.Columns,
            ruleDto.Values,
            ruleDto.Format,
            ruleDto.Min,
            ruleDto.Max,
            ruleDto.MinLength,
            ruleDto.MaxLength,
            ruleDto.Pattern);
    }

    private static Severity ParseSeverity(string? value, string ruleId)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Severity.Error;
        }

        return value.ToLowerInvariant() switch
        {
            "error" => Severity.Error,
            "warning" => Severity.Warning,
            "info" => Severity.Info,
            _ => throw new TabularAuditException($"Rule '{ruleId}' has invalid severity '{value}'. Expected 'error', 'warning', or 'info'."),
        };
    }

    private static AuditSettings MapSettings(SettingsDto? dto, string rulesFilePath)
    {
        if (dto is null)
        {
            throw new TabularAuditException($"Rules file '{rulesFilePath}' is missing required 'settings' block.");
        }

        var headers = dto.Headers ?? new HeaderSettingsDto();
        var values = dto.Values ?? new ValueSettingsDto();
        var csv = dto.Csv ?? new CsvSettingsDto();

        return new AuditSettings(
            dto.Culture ?? "en-US",
            new HeaderSettings(headers.Trim ?? true, headers.CaseSensitive ?? false),
            new ValueParsingSettings(values.Trim ?? true, values.EmptyValues ?? []),
            new CsvSettings(csv.Delimiter ?? ",", csv.Encoding ?? "utf-8"));
    }

    private sealed class RulesFileDto
    {
        public string? SchemaVersion { get; set; }

        public string? Dataset { get; set; }

        public SettingsDto? Settings { get; set; }

        public List<RuleDto>? Rules { get; set; }
    }

    private sealed class SettingsDto
    {
        public string? Culture { get; set; }

        public HeaderSettingsDto? Headers { get; set; }

        public ValueSettingsDto? Values { get; set; }

        public CsvSettingsDto? Csv { get; set; }
    }

    private sealed class HeaderSettingsDto
    {
        public bool? Trim { get; set; }

        public bool? CaseSensitive { get; set; }
    }

    private sealed class ValueSettingsDto
    {
        public bool? Trim { get; set; }

        public List<string>? EmptyValues { get; set; }
    }

    private sealed class CsvSettingsDto
    {
        public string? Delimiter { get; set; }

        public string? Encoding { get; set; }
    }

    private sealed class RuleDto
    {
        public string? Id { get; set; }

        public string? Rule { get; set; }

        public string? Severity { get; set; }

        public string? Column { get; set; }

        public List<string>? Columns { get; set; }

        public List<object>? Values { get; set; }

        public string? Format { get; set; }

        public decimal? Min { get; set; }

        public decimal? Max { get; set; }

        public int? MinLength { get; set; }

        public int? MaxLength { get; set; }

        public string? Pattern { get; set; }
    }
}
