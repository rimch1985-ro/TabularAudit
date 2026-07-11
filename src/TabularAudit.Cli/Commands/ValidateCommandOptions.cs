namespace TabularAudit.Cli.Commands;

public sealed record ValidateCommandOptions(
    string File,
    string RulesFile,
    string? Output,
    string? Format,
    string? Sheet,
    bool RedactValues);
