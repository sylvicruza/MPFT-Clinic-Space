using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Security;

namespace Mpft.ClinicSpace.Web.Data.Seed;

public sealed class DemoDataSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var locations = await ReadAsync<RegionSeed[]>("locations.json", cancellationToken);
        var accounts = await ReadAsync<UserSeed[]>("users.json", cancellationToken);

        await db.Database.MigrateAsync(cancellationToken);

        // Identity uses the same scoped DbContext, so accounts and locations seed together.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await SeedLocationsAsync(locations, cancellationToken);
        await SeedAccountsAsync(accounts);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task SeedLocationsAsync(RegionSeed[] locations, CancellationToken cancellationToken)
    {
        var existingRegions = await db.Regions.Include(region => region.Sites)
            .ThenInclude(site => site.Buildings).AsSplitQuery()
            .ToDictionaryAsync(region => region.Name, cancellationToken);
        foreach (var location in locations)
        {
            if (!existingRegions.TryGetValue(location.Name, out var region))
            {
                region = new Region { Name = location.Name };
                db.Regions.Add(region);
            }

            foreach (var siteSeed in location.Sites)
            {
                var site = region.Sites.SingleOrDefault(candidate => candidate.Name == siteSeed.Name);
                if (site is null)
                {
                    site = new Site { Name = siteSeed.Name };
                    region.Sites.Add(site);
                }

                foreach (var name in siteSeed.Buildings)
                {
                    if (site.Buildings.All(building => building.Name != name))
                        site.Buildings.Add(new Building { Name = name });
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAccountsAsync(UserSeed[] accounts)
    {
        var demoRoles = new[] { ClinicRoles.Administrator, ClinicRoles.Requester };
        foreach (var role in demoRoles)
        {
            if (!await roles.RoleExistsAsync(role))
                EnsureSuccess(await roles.CreateAsync(new IdentityRole(role)), "create demo role");
        }

        foreach (var account in accounts)
        {
            if (!demoRoles.Contains(account.Role))
                throw new InvalidDataException($"Invalid role for demo account {account.Email}.");

            var user = await users.FindByNameAsync(account.Email);
            if (user is null)
            {
                if (string.IsNullOrWhiteSpace(account.PasswordHash))
                    throw new InvalidDataException($"The demo account {account.Email} has no bundled password hash.");

                user = new ApplicationUser
                {
                    UserName = account.Email,
                    Email = account.Email,
                    DisplayName = account.Name,
                    PasswordHash = account.PasswordHash
                };
                EnsureSuccess(await users.CreateAsync(user), "create demo account");
                EnsureSuccess(await users.AddToRoleAsync(user, account.Role), "assign demo role");
            }
            else if (user.Email != account.Email || user.DisplayName != account.Name ||
                     !(await users.GetRolesAsync(user)).SequenceEqual([account.Role]))
            {
                throw new InvalidOperationException("A demo username already exists with a different profile or role. Use a fresh demo database.");
            }
        }
    }

    private static void EnsureSuccess(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not {operation}: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
    }

    private static async Task<T> ReadAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Data", "Seed", fileName));
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidDataException($"Seed file {fileName} was empty.");
    }

    private sealed record RegionSeed(string Name, SiteSeed[] Sites);
    private sealed record SiteSeed(string Name, string[] Buildings);
    private sealed record UserSeed(string Name, string Email, string Role, string? PasswordHash);
}
