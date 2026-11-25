using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Repositories;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Services;

public sealed class LocationService(ILocationRepository locations) : ILocationService
{
    public async Task<LocationOptions> GetFormOptionsAsync(int? regionId, int? siteId, CancellationToken cancellationToken)
    {
        var regions = await locations.RegionsAsync(cancellationToken);
        if (regionId is not int selectedRegion)
            return new LocationOptions(regions, [], []);

        var sites = await locations.SitesAsync(selectedRegion, cancellationToken);

        // A stale or tampered site selection cannot populate buildings for the selected region.
        var buildings = siteId is int selectedSite && sites.Any(site => site.Id == selectedSite)
            ? await locations.BuildingsAsync(selectedSite, cancellationToken)
            : [];

        return new LocationOptions(regions, sites, buildings);
    }

    public Task<List<LocationOption>> SitesAsync(int regionId, CancellationToken cancellationToken) =>
        locations.SitesAsync(regionId, cancellationToken);

    public Task<List<LocationOption>> BuildingsAsync(int siteId, CancellationToken cancellationToken) =>
        locations.BuildingsAsync(siteId, cancellationToken);
}
