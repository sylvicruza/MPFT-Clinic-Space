using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Dtos;

public sealed record RequestListOptions(string? Search, RequestStatus? Status, RequestSort Sort);
