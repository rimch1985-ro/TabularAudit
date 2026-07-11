using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application;
using TabularAudit.Infrastructure;

namespace TabularAudit.Cli;

public static class DependencyInjection
{
    public static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure();
        return services.BuildServiceProvider();
    }
}
