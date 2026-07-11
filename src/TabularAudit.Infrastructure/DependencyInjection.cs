using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application.Abstractions;
using TabularAudit.Infrastructure.Csv;
using TabularAudit.Infrastructure.Excel;
using TabularAudit.Infrastructure.FileSystem;
using TabularAudit.Infrastructure.Json;
using TabularAudit.Infrastructure.Readers;
using TabularAudit.Infrastructure.Rules;

namespace TabularAudit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<CsvFileReader>();
        services.AddSingleton<ExcelFileReader>();
        services.AddSingleton<IFileReader, FileReaderSelector>();
        services.AddSingleton<IRuleLoader, JsonRuleLoader>();
        services.AddSingleton<IReportWriter, JsonReportWriter>();
        services.AddSingleton<IRuleEngine, RuleEngine>();
        return services;
    }
}
