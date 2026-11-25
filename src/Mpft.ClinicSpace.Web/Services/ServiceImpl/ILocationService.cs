using Mpft.ClinicSpace.Web.Dtos;

namespace Mpft.ClinicSpace.Web.Services.ServiceImpl;

public interface ILocationService
{
    Task<LocationOptions> GetFormOptionsAsync(int? regionId, int? siteId, CancellationToken cancellationToken);
    Task<List<LocationOption>> SitesAsync(int regionId, CancellationToken cancellationToken);
    Task<List<LocationOption>> BuildingsAsync(int siteId, CancellationToken cancellationToken);
}
