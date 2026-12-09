using System.Globalization;
using Bridle.Application.Common.Behaviors;
using Bridle.Application.Features.Auth;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Bridle.Application;

public static class DependencyInjection
{
    /// <summary>Registers the handlers, the validators and the request pipeline.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);

            // Order matters: logging wraps validation, so a refused request is logged too.
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Messages are English whatever the server culture; clients translate by error code.
        ValidatorOptions.Global.LanguageManager.Culture = CultureInfo.InvariantCulture;

        services.AddScoped<SessionIssuer>();
        services.AddScoped<UserSessions>();

        return services;
    }
}
