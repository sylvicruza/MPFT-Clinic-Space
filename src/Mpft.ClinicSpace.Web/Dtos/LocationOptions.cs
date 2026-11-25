namespace Mpft.ClinicSpace.Web.Dtos;

public sealed record LocationOptions(IReadOnlyList<LocationOption> Regions, IReadOnlyList<LocationOption> Sites,
    IReadOnlyList<LocationOption> Buildings);
