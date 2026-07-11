using TabularAudit.Cli;
using TabularAudit.Cli.Commands;

await using var services = DependencyInjection.BuildServiceProvider();

return await CommandLineHandler.RunAsync(args, services);
