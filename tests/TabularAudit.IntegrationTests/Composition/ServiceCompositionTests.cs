using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application;
using TabularAudit.Application.Abstractions;
using TabularAudit.Application.UseCases;
using TabularAudit.Infrastructure;
using TabularAudit.Infrastructure.Csv;
using TabularAudit.Infrastructure.Excel;
using Xunit;

namespace TabularAudit.IntegrationTests.Composition;

/// <summary>
/// Smoke tests for the composition root wiring. They verify that the Application and
/// Infrastructure layers register together exactly as the CLI composes them
/// (<c>services.AddApplication().AddInfrastructure()</c>), and that
/// <see cref="ValidateTabularFileUseCase"/> is fully resolvable end to end: <see cref="IFileReader"/>
/// resolves via the <c>FileReaderSelector</c>, and <see cref="IRuleEngine"/> resolves via the real
/// v0.1.0-alpha engine (required_column + required; other rule types still pending).
/// </summary>
public class ServiceCompositionTests
{
    private static ServiceCollection BuildServices()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure();
        return services;
    }

    [Fact]
    public void AddApplication_RegistersValidateUseCaseDescriptor()
    {
        var services = BuildServices();

        services.Should().Contain(d => d.ServiceType == typeof(ValidateTabularFileUseCase));
    }

    [Fact]
    public void AddInfrastructure_ResolvesRegisteredAbstractions()
    {
        using var provider = BuildServices().BuildServiceProvider();

        provider.GetService<IRuleLoader>().Should().NotBeNull();
        provider.GetService<IReportWriter>().Should().NotBeNull();
        provider.GetService<IFileReader>().Should().NotBeNull();
        provider.GetService<IRuleEngine>().Should().NotBeNull();
        provider.GetService<CsvFileReader>().Should().NotBeNull();
        provider.GetService<ExcelFileReader>().Should().NotBeNull();
    }

    [Fact]
    public void ValidateTabularFileUseCase_IsResolvableByDI()
    {
        using var provider = BuildServices().BuildServiceProvider();

        var useCase = provider.GetService<ValidateTabularFileUseCase>();

        useCase.Should().NotBeNull();
    }
}
