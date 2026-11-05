using FluentValidation;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Services;
using LmsPlatform.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace LmsPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

        // كل كلاس في Services يُسجَّل (Scoped) بواجهاته الموجودة في Interfaces
        var servicesNamespace = typeof(AuthService).Namespace;
        var interfacesNamespace = typeof(IAuthService).Namespace;

        var implementations = typeof(AuthService).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Namespace == servicesNamespace);

        foreach (var impl in implementations)
        {
            foreach (var iface in impl.GetInterfaces().Where(i => i.Namespace == interfacesNamespace))
                services.AddScoped(iface, impl);
        }

        return services;
    }
}