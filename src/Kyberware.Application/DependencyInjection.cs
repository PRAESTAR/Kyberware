using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Kyberware.Application;

/// <summary>
/// Registrácia služieb aplikačnej vrstvy do DI kontajnera.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddKyberwareApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining(typeof(DependencyInjection));
        return services;
    }
}
