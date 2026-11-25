using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Data.Seed;
using Mpft.ClinicSpace.Web.Entities;

namespace Mpft.ClinicSpace.Web.Tests.Support;

internal sealed class ClinicApp(
    Action<IServiceCollection>? configureServices = null,
    bool captureFileLogs = false) : WebApplicationFactory<Program>
{
    // Each test host owns its database, email captures and log files.
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("clinic-space-tests-");
    public const string TestPassword = "OnlyForTests!789";
    public string MailPath => Path.Combine(directory.FullName, "mail");
    public string LogDirectory => Path.Combine(directory.FullName, "logs");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing").ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={Path.Combine(directory.FullName, "test.db")};Pooling=False",
                ["Notifications:CaptureDirectory"] = MailPath,
                ["Logging:FilePath"] = Path.Combine(LogDirectory, "clinic-space-.log"),
                ["Logging:LogLevel:Default"] = "Warning",
                ["Logging:Serilog:LogLevel:Default"] = "None",
                ["Logging:Serilog:LogLevel:Mpft.ClinicSpace.Web"] = captureFileLogs ? "Information" : "None"
            }));

        if (configureServices is not null)
            builder.ConfigureTestServices(configureServices);
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public async Task SeedAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
    }

    public async Task<HttpClient> SignInAsync(string name)
    {
        var email = $"{name}@example.nhs.uk";
        await AssignTestPasswordAsync(email);

        var client = NewClient();
        var result = await client.PostAsync("/sign-in", Form(new()
        {
            ["Email"] = email,
            ["Password"] = TestPassword,
            ["__RequestVerificationToken"] = await TokenAsync(client, "/sign-in")
        }));
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        return client;
    }

    public async Task AssignTestPasswordAsync(string email)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);

        // Sign-in tests use a known password in the isolated test database.
        user.PasswordHash = users.PasswordHasher.HashPassword(user, TestPassword);
        Assert.True((await users.UpdateAsync(user)).Succeeded);
    }

    public async Task<int> SubmitAsync(HttpClient client, string costCode, string date = "2027-07-12")
    {
        var data = await ValidRequestAsync(client, costCode);
        data["StartsLocal"] = date + "T09:00";
        data["EndsLocal"] = date + "T11:00";
        var response = await client.PostAsync("/requests/new", Form(data));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Requests
            .Where(request => request.CostCode == costCode).Select(request => request.Id).SingleAsync();
    }

    public async Task<Dictionary<string, string>> ValidRequestAsync(HttpClient client, string costCode)
    {
        await using var scope = Services.CreateAsyncScope();
        var location = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Buildings
            .OrderBy(building => building.Id).Select(building => new { building.Id, building.SiteId, building.Site.RegionId })
            .FirstAsync();
        return new Dictionary<string, string>
        {
            ["CostCode"] = costCode,
            ["BudgetHolderName"] = "Demo Budget Holder",
            ["BudgetHolderEmail"] = "budget@example.invalid",
            ["RegionId"] = location.RegionId.ToString(),
            ["SiteId"] = location.SiteId.ToString(),
            ["BuildingId"] = location.Id.ToString(),
            ["StartsLocal"] = "2027-07-12T09:00",
            ["EndsLocal"] = "2027-07-12T11:00",
            ["RequiresSink"] = "true",
            ["RequiresClinicalCouch"] = "false",
            ["AcceptsTerms"] = "true",
            ["__RequestVerificationToken"] = await TokenAsync(client, "/requests/new")
        };
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                directory.Delete(recursive: true);
                return;
            }
            catch (IOException error) when (OperatingSystem.IsWindows() && attempt <= 5 &&
                                            (error.HResult & 0xffff) is 32 or 33)
            {
                // Windows can briefly hold a log file open after the test host shuts down.
                await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt));
            }
        }
    }

    internal static FormUrlEncodedContent Form(Dictionary<string, string> fields) => new(fields);

    internal static async Task<string> TokenAsync(HttpClient client, string url)
    {
        var html = await client.GetStringAsync(url);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, $"Expected a form token at {url}.");
        return WebUtility.HtmlDecode(token.Groups[1].Value);
    }
}
