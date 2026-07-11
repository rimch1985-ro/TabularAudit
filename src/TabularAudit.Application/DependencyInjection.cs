using Microsoft.Extensions.DependencyInjection;
using TabularAudit.Application.Rules;
using TabularAudit.Application.UseCases;

namespace TabularAudit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ValidateTabularFileUseCase>();
        services.AddSingleton<IValidationRule, RequiredRule>();
        services.AddSingleton<IValidationRule, EmailRule>();
        services.AddSingleton<IValidationRule, AllowedValuesRule>();
        services.AddSingleton<IValidationRule, DateRule>();
        services.AddSingleton<IValidationRule, MinRule>();
        services.AddSingleton<IValidationRule, MaxRule>();
        services.AddSingleton<IValidationRule, MinLengthRule>();
        services.AddSingleton<IValidationRule, MaxLengthRule>();
        services.AddSingleton<IValidationRule, RegexRule>();
        services.AddSingleton<IValidationRule, NumberRule>();
        services.AddSingleton<IValidationRule, IntegerRule>();
        services.AddSingleton<IValidationRule, DecimalRule>();
        services.AddSingleton<IValidationRule, BooleanRule>();
        return services;
    }
}
