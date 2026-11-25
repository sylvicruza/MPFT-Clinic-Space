using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Data.Seed;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Enums;
using Mpft.ClinicSpace.Web.Helpers;
using Mpft.ClinicSpace.Web.Security;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;
using Mpft.ClinicSpace.Web.Tests.Support;

namespace Mpft.ClinicSpace.Web.Tests;

public sealed class WorkflowTests
{
    [Fact]
    public async Task FreshDatabaseUsesThePasswordHashesFromUsersJson()
    {
        await using var app = new ClinicApp();
        await app.SeedAsync();

        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "users.json");
        await using var stream = File.OpenRead(path);
        using var seed = await JsonDocument.ParseAsync(stream);
        var hashes = seed.RootElement.EnumerateArray().ToDictionary(
            account => account.GetProperty("email").GetString()!,
            account => account.GetProperty("passwordHash").GetString());

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var accounts = await db.Users.ToListAsync();
        Assert.Equal(14, accounts.Count);
        Assert.All(accounts, account => Assert.Equal(hashes[account.Email!], account.PasswordHash));
        Assert.Equal(accounts.Count, accounts.Select(account => account.PasswordHash).Distinct().Count());
    }

    [Fact]
    public async Task FreshDatabaseMigratesAndRepeatedSeedPreservesCountsAndHashes()
    {
        await using var app = new ClinicApp();
        await app.SeedAsync();
        const string requesterEmail = "riley.green@example.nhs.uk";
        await app.AssignTestPasswordAsync(requesterEmail);
        await app.SeedAsync();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(11, await db.Regions.CountAsync());
        Assert.Equal(22, await db.Sites.CountAsync());
        Assert.Equal(44, await db.Buildings.CountAsync());
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal(4, (await users.GetUsersInRoleAsync(ClinicRoles.Administrator)).Count);
        var requesters = await users.GetUsersInRoleAsync(ClinicRoles.Requester);
        Assert.Equal(10, requesters.Count);
        var requester = Assert.Single(requesters, user => user.Email == requesterEmail);
        Assert.True(await users.CheckPasswordAsync(requester, ClinicApp.TestPassword));
    }

    [Fact]
    public async Task AdministratorCanSearchFilterAndSortRequestsAndSeeAuditHistory()
    {
        await using var app = new ClinicApp();
        await app.SeedAsync();
        using var requester = await app.SignInAsync("riley.green");
        using var admin = await app.SignInAsync("pat.jones");

        var first = await app.SubmitAsync(requester, "BUDGET_01", "2027-07-15");
        var second = await app.SubmitAsync(requester, "BUDGET-X02", "2027-07-13");
        var firstLabel = $"Request #{first}";
        var secondLabel = $"Request #{second}";
        var initialDetail = await admin.GetStringAsync($"/admin/requests/{first}");
        Assert.Contains("Last updated", initialDetail);
        Assert.DoesNotContain("Decided by", initialDetail);

        var newest = await admin.GetStringAsync("/admin/requests");
        Assert.True(newest.IndexOf(secondLabel, StringComparison.Ordinal) < newest.IndexOf(firstLabel, StringComparison.Ordinal));
        var oldest = await admin.GetStringAsync("/admin/requests?sort=OldestSubmitted");
        Assert.True(oldest.IndexOf(firstLabel, StringComparison.Ordinal) < oldest.IndexOf(secondLabel, StringComparison.Ordinal));
        var earliest = await admin.GetStringAsync("/admin/requests?sort=EarliestStart");
        Assert.True(earliest.IndexOf(secondLabel, StringComparison.Ordinal) < earliest.IndexOf(firstLabel, StringComparison.Ordinal));
        Assert.Contains("""scope="col" aria-sort="ascending">Requested start""", earliest);

        var referenceMatch = await admin.GetStringAsync($"/admin/requests?search=%23{second}");
        Assert.Contains(secondLabel, referenceMatch);
        Assert.DoesNotContain(firstLabel, referenceMatch);
        var costCodeMatch = await admin.GetStringAsync("/admin/requests?search=budget_");
        Assert.Contains(firstLabel, costCodeMatch);
        Assert.DoesNotContain(secondLabel, costCodeMatch);
        Assert.Contains("No matching requests", await admin.GetStringAsync("/admin/requests?search=%25"));

        Assert.Equal(HttpStatusCode.Redirect, (await DecideAsync(admin, first, "accept")).StatusCode);
        var filtered = await admin.GetStringAsync("/admin/requests?status=Accepted&search=riley");
        Assert.Contains("1 request found", filtered);
        Assert.Contains(firstLabel, filtered);
        Assert.DoesNotContain(secondLabel, filtered);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await db.Requests.FindAsync(first);
        Assert.NotNull(stored!.DecidedUtc);
        Assert.True(stored.DecidedUtc >= stored.SubmittedUtc);
        var reviewed = await admin.GetStringAsync($"/admin/requests/{first}");
        Assert.Contains("Decided by", reviewed);
        Assert.Contains("Pat Jones", reviewed);
        Assert.Contains($"datetime=\"{ClinicTime.IsoUtc(stored.SubmittedUtc)}\"", reviewed);
        Assert.Contains($"datetime=\"{ClinicTime.IsoUtc(stored.DecidedUtc.Value)}\"", reviewed);
        Assert.DoesNotContain("Pat Jones", await requester.GetStringAsync($"/requests/{first}"));
    }

    [Fact]
    public async Task RequesterOwnershipAndAdministratorDecisionsWorkThroughMvc()
    {
        await using var app = new ClinicApp();
        await app.SeedAsync();
        using var requester = await app.SignInAsync("riley.green");
        using var another = await app.SignInAsync("alex.evans");
        using var admin = await app.SignInAsync("pat.jones");
        using var anonymous = app.NewClient();
        Assert.Equal("/sign-in", RedirectPath(await anonymous.GetAsync("/requests")));
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/Identity/Account/Register")).StatusCode);
        Assert.Contains("Riley Green", await requester.GetStringAsync("/requests/new"));

        var first = await app.SubmitAsync(requester, "DEMO-A");
        var second = await app.SubmitAsync(requester, "DEMO-B");
        var third = await app.SubmitAsync(another, "DEMO-C");
        Assert.Contains("Submitted", await requester.GetStringAsync("/requests"));
        Assert.Contains("DEMO-A", await requester.GetStringAsync($"/requests/{first}"));
        var unowned = await another.GetAsync($"/requests/{first}");
        Assert.Equal(HttpStatusCode.NotFound, unowned.StatusCode);
        Assert.Contains("Page not found", await unowned.Content.ReadAsStringAsync());
        Assert.DoesNotContain($"Request #{third}", await requester.GetStringAsync("/requests"));
        Assert.Equal("/access-denied", RedirectPath(await requester.GetAsync("/admin/requests")));
        Assert.Equal("/access-denied", RedirectPath(await requester.PostAsync($"/admin/requests/{first}/decision",
            ClinicApp.Form(new() { ["outcome"] = "accept" }))));
        Assert.Equal("/access-denied", RedirectPath(await admin.GetAsync("/requests/new")));
        Assert.Contains("Alex Evans", await admin.GetStringAsync("/admin/requests"));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/admin/requests/{first}/decision",
            ClinicApp.Form(new() { ["outcome"] = "accept" }))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await DecideAsync(admin, first, "accept")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await DecideAsync(admin, second, "reject")).StatusCode);
        Assert.Contains("Accepted", await requester.GetStringAsync($"/requests/{first}"));
        Assert.Contains("Rejected", await requester.GetStringAsync($"/requests/{second}"));
        Assert.Contains("Pat Jones", await admin.GetStringAsync($"/admin/requests/{first}"));
        Assert.DoesNotContain("Accept request", await admin.GetStringAsync($"/admin/requests/{first}"));
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await db.Requests.FindAsync(first);
        Assert.Equal("exercise-v1", stored!.TermsVersion);
        Assert.Equal(new DateTime(2027, 7, 12, 8, 0, 0), stored.StartsUtc);
        Assert.True(stored.RequiresSink);
        Assert.False(stored.RequiresClinicalCouch);
        foreach (var (id, outcome) in new[] { (first, "accepted"), (second, "rejected") })
        {
            var message = await File.ReadAllTextAsync(Path.Combine(app.MailPath, $"request-{id}.eml"));
            Assert.Contains("To: riley.green@example.nhs.uk", message);
            Assert.Contains($"Subject: Clinic space request #{id} {outcome}", message);
        }
    }

    [Theory]
    [InlineData("BuildingId", "0", "Choose a building within the selected site and region.")]
    [InlineData("EndsLocal", "2027-07-12T09:00", "The end must be after the start.")]
    [InlineData("StartsLocal", "2027-03-28T01:30", "skipped or repeated")]
    [InlineData("StartsLocal", "2027-10-31T01:30", "skipped or repeated")]
    [InlineData("AcceptsTerms", "false", "Accept the terms before submitting.")]
    [InlineData("RequiresSink", "", "Choose whether you need a sink.")]
    [InlineData("BudgetHolderEmail", "invalid", "not a valid e-mail address")]
    [InlineData("CostCode", "", "The Cost code field is required.")]
    public async Task InvalidRequestsStayOnFormAndAreNotSaved(string field, string value, string expected)
    {
        await using var app = new ClinicApp();
        await app.SeedAsync();
        using var requester = await app.SignInAsync("riley.green");
        var data = await app.ValidRequestAsync(requester, "DEMO-INVALID");
        data[field] = value;
        var response = await requester.PostAsync("/requests/new", ClinicApp.Form(data));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
        await using var scope = app.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Requests.AnyAsync());
    }

    [Fact]
    public async Task CompetingDecisionsCreateOneOutcomeAndCaptureCanRecover()
    {
        await using var app = new ClinicApp();
        await app.SeedAsync();
        using var requester = await app.SignInAsync("riley.green");
        using var firstAdmin = await app.SignInAsync("pat.jones");
        using var secondAdmin = await app.SignInAsync("aman.singh");
        var id = await app.SubmitAsync(requester, "DEMO-RACE");

        // A file at this path makes the capture directory unavailable.
        await File.WriteAllTextAsync(app.MailPath, "blocked");
        var results = await Task.WhenAll(DecideAsync(firstAdmin, id, "accept"), DecideAsync(secondAdmin, id, "reject"));
        Assert.All(results, result => Assert.Equal(HttpStatusCode.Redirect, result.StatusCode));
        var pages = await Task.WhenAll(firstAdmin.GetStringAsync($"/admin/requests/{id}"),
            secondAdmin.GetStringAsync($"/admin/requests/{id}"));
        Assert.Single(pages, page => page.Contains("Email capture is pending", StringComparison.Ordinal));
        Assert.Single(pages, page => page.Contains("already has a decision", StringComparison.Ordinal));

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var before = await db.DecisionNotifications.AsNoTracking().SingleAsync();
        var request = await db.Requests.SingleAsync();
        Assert.NotEqual(RequestStatus.Submitted, request.Status);
        Assert.Equal(request.Status, before.Outcome);
        Assert.NotNull(request.DecidedById);
        Assert.NotNull(request.DecidedUtc);
        Assert.Null(before.CapturedUtc);

        File.Delete(app.MailPath);
        var capture = scope.ServiceProvider.GetRequiredService<INotificationService>();
        await capture.RetryPendingAsync();
        await capture.RetryPendingAsync();
        var mail = Assert.Single(Directory.GetFiles(app.MailPath));
        Assert.Contains($"was {request.Status.ToString().ToLowerInvariant()}", await File.ReadAllTextAsync(mail));
        Assert.NotNull((await db.DecisionNotifications.AsNoTracking().SingleAsync()).CapturedUtc);
    }

    [Fact]
    public async Task UnexpectedDecisionErrorShowsSafePageAndLogsItsReferenceToFile()
    {
        await using var app = new ClinicApp(configureServices: services =>
        {
            services.AddSingleton<INotificationWriter, FailingNotificationWriter>();
        }, captureFileLogs: true);
        await app.SeedAsync();
        using var requester = await app.SignInAsync("riley.green");
        using var admin = await app.SignInAsync("pat.jones");
        var id = await app.SubmitAsync(requester, "ERROR-01");

        using var response = await DecideAsync(admin, id, "accept");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("Something went wrong", html);
        Assert.DoesNotContain(FailingNotificationWriter.Detail, html);
        var reference = Regex.Match(html, "<code>([^<]+)</code>");
        Assert.True(reference.Success);

        var logPath = Assert.Single(Directory.GetFiles(app.LogDirectory, "clinic-space-*.log"));
        await using var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        var log = await reader.ReadToEndAsync();
        Assert.Contains($"Request {id} submitted.", log);
        Assert.Contains($"Request {id} decision recorded as Accepted.", log);
        Assert.Contains($"Reference {WebUtility.HtmlDecode(reference.Groups[1].Value)}.", log);
        Assert.Contains(FailingNotificationWriter.Detail, log);
        Assert.DoesNotContain(ClinicApp.TestPassword, log);
    }

    private sealed class FailingNotificationWriter : INotificationWriter
    {
        public const string Detail = "Simulated notification writer failure.";

        public Task WriteAsync(DecisionNotification notification, CancellationToken cancellationToken) =>
            Task.FromException(new InvalidOperationException(Detail));
    }

    private static async Task<HttpResponseMessage> DecideAsync(HttpClient client, int id, string outcome) =>
        await client.PostAsync($"/admin/requests/{id}/decision", ClinicApp.Form(new()
        {
            ["outcome"] = outcome,
            ["__RequestVerificationToken"] = await ClinicApp.TokenAsync(client, $"/admin/requests/{id}")
        }));

    private static string RedirectPath(HttpResponseMessage response) =>
        new Uri(response.RequestMessage!.RequestUri!, response.Headers.Location!).AbsolutePath;
}
