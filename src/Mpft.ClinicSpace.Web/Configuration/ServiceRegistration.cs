using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Data.Seed;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Exceptions;
using Mpft.ClinicSpace.Web.Helpers;
using Mpft.ClinicSpace.Web.Repositories;
using Mpft.ClinicSpace.Web.Services;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Configuration;

internal static class ServiceRegistration
{
    internal static void AddClinicSpace(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var environment = provider.GetRequiredService<IWebHostEnvironment>();
            var connection = new SqliteConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection."));
            // Use the same database file whether launched from Visual Studio or the terminal.
            if (!Path.IsPathRooted(connection.DataSource))
                connection.DataSource = Path.GetFullPath(connection.DataSource, environment.ContentRootPath);
            options.UseSqlite(connection.ConnectionString);
        });

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/sign-in";
            options.AccessDeniedPath = "/access-denied";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });

        services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        services.AddExceptionHandler<RequestExceptionHandler>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<DemoDataSeeder>();

        services.AddScoped<IRequestRepository, RequestRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();

        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<ILocationService, LocationService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddSingleton<INotificationWriter, FileNotificationWriter>();
    }
}
