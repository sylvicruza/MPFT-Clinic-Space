namespace Mpft.ClinicSpace.Web.Entities;

public sealed class Region
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Site> Sites { get; } = [];
}

public sealed class Site
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int RegionId { get; set; }
    public Region Region { get; set; } = null!;
    public List<Building> Buildings { get; } = [];
}

public sealed class Building
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int SiteId { get; set; }
    public Site Site { get; set; } = null!;
}
