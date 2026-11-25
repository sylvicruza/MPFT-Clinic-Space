using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Entities;

namespace Mpft.ClinicSpace.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<ClinicalSpaceRequest> Requests => Set<ClinicalSpaceRequest>();
    public DbSet<DecisionNotification> DecisionNotifications => Set<DecisionNotification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>().Property(user => user.DisplayName).HasMaxLength(150).HasDefaultValue("");

        builder.Entity<Region>().HasIndex(region => region.Name).IsUnique();
        builder.Entity<Site>().HasIndex(site => new { site.RegionId, site.Name }).IsUnique();
        builder.Entity<Building>().HasIndex(building => new { building.SiteId, building.Name }).IsUnique();

        var request = builder.Entity<ClinicalSpaceRequest>();
        request.Property(item => item.CostCode).HasMaxLength(50);
        request.Property(item => item.BudgetHolderName).HasMaxLength(150);
        request.Property(item => item.BudgetHolderEmail).HasMaxLength(254);
        request.Property(item => item.AdditionalRequirements).HasMaxLength(1000);
        request.Property(item => item.TermsVersion).HasMaxLength(30);
        request.Property(item => item.Status).HasConversion<string>().HasMaxLength(12);
        request.HasIndex(item => new { item.RequesterId, item.SubmittedUtc });
        request.HasOne(item => item.Requester).WithMany().HasForeignKey(item => item.RequesterId).OnDelete(DeleteBehavior.Restrict);
        request.HasOne(item => item.DecidedBy).WithMany().HasForeignKey(item => item.DecidedById).OnDelete(DeleteBehavior.Restrict);
        request.HasOne(item => item.Building).WithMany().HasForeignKey(item => item.BuildingId).OnDelete(DeleteBehavior.Restrict);

        var notification = builder.Entity<DecisionNotification>();
        notification.HasKey(item => item.RequestId);
        notification.HasOne<ClinicalSpaceRequest>().WithOne().HasForeignKey<DecisionNotification>(item => item.RequestId);
        notification.Property(item => item.Recipient).HasMaxLength(254);
        notification.Property(item => item.Outcome).HasConversion<string>().HasMaxLength(12);
    }
}
