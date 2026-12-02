using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure;

public static class DbInitializer
{
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        logger.LogInformation("Applying EF migrations…");
        await db.Database.MigrateAsync(ct);

        logger.LogInformation("Applying initial security baseline if empty…");
        await SeedData.EnsureSeededAsync(db, ct);
        logger.LogInformation("Database ready.");
    }
}
