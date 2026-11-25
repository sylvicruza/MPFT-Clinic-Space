using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Data.Seed;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Configuration;

internal static class DemoStartup
{
    internal static async Task SeedAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Demo seeding is available only in Development.");

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }

    internal static async Task PrepareAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Keep schema creation and sample account setup in the explicit seed command.
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
            throw new InvalidOperationException("Run with --seed-demo before starting the app. See the README for first-run setup.");

        await scope.ServiceProvider.GetRequiredService<INotificationService>().RetryPendingAsync();
    }
}
