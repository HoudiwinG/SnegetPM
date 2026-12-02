using Microsoft.Extensions.DependencyInjection;
using Pm.Application.Visibility;

namespace Pm.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IVisibilityPolicy, VisibilityPolicy>();
        return services;
    }
}
