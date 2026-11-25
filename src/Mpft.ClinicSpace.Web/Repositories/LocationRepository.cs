using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Dtos;

namespace Mpft.ClinicSpace.Web.Repositories;

public sealed class LocationRepository(ApplicationDbContext db) : ILocationRepository
{
    public Task<List<LocationOption>> RegionsAsync(CancellationToken cancellationToken) =>
        db.Regions.AsNoTracking().OrderBy(region => region.Name)
            .Select(region => new LocationOption(region.Id, region.Name)).ToListAsync(cancellationToken);

    public Task<List<LocationOption>> SitesAsync(int regionId, CancellationToken cancellationToken) =>
        db.Sites.AsNoTracking().Where(site => site.RegionId == regionId).OrderBy(site => site.Name)
            .Select(site => new LocationOption(site.Id, site.Name)).ToListAsync(cancellationToken);

    public Task<List<LocationOption>> BuildingsAsync(int siteId, CancellationToken cancellationToken) =>
        db.Buildings.AsNoTracking().Where(building => building.SiteId == siteId).OrderBy(building => building.Name)
            .Select(building => new LocationOption(building.Id, building.Name)).ToListAsync(cancellationToken);

    public Task<bool> ContainsAsync(int regionId, int siteId, int buildingId, CancellationToken cancellationToken) =>
        db.Buildings.AnyAsync(building => building.Id == buildingId && building.SiteId == siteId &&
            building.Site.RegionId == regionId, cancellationToken);
}
