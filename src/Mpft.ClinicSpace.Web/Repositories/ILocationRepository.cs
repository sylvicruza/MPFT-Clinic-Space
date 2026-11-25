using Mpft.ClinicSpace.Web.Dtos;

namespace Mpft.ClinicSpace.Web.Repositories;

public interface ILocationRepository
{
    Task<List<LocationOption>> RegionsAsync(CancellationToken cancellationToken);
    Task<List<LocationOption>> SitesAsync(int regionId, CancellationToken cancellationToken);
    Task<List<LocationOption>> BuildingsAsync(int siteId, CancellationToken cancellationToken);
    Task<bool> ContainsAsync(int regionId, int siteId, int buildingId, CancellationToken cancellationToken);
}
