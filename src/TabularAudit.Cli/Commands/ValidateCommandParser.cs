namespace TabularAudit.Cli.Commands;

public static class ValidateCommandParser
{
    public static ValidateCommandOptions Parse(string[] args)
    {
        string? file = null;
        string? rules = null;
        string? output = null;
        string? format = null;
        string? sheet = null;
        var redactValues = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--rules":
                    rules = RequireValue(args, ref i, "--rules");
                    break;
                case "--output":
                    output = RequireValue(args, ref i, "--output");
                    break;
                case "--format":
                    format = RequireValue(args, ref i, "--format");
                    break;
                case "--sheet":
                    sheet = RequireValue(args, ref i, "--sheet");
                    break;
                case "--redact-values":
                    redactValues = true;
                    break;
                default:
                    if (args[i].StartsWith("--", StringComparison.Ordinal))
                    {
                        throw new ArgumentException($"Unknown option: {args[i]}");
                    }

                    if (file is not null)
                    {
                        throw new ArgumentException($"Unexpected argument: {args[i]}");
                    }

                    file = args[i];
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(file))
        {
            throw new ArgumentException("Missing required argument: <file>");
        }

        if (string.IsNullOrWhiteSpace(rules))
        {
            throw new ArgumentException("Missing required option: --rules <path>");
        }

        return new ValidateCommandOptions(file, rules, output, format, sheet, redactValues);
    }

    private static string RequireValue(string[] args, ref int i, string optionName)
    {
        if (i + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for option: {optionName}");
        }

        i++;
        return args[i];
    }
}
