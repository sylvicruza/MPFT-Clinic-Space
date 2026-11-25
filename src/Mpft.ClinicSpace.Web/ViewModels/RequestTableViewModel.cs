using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.ViewModels;

public sealed record RequestTableViewModel(IReadOnlyList<RequestSummary> Requests, RequestSort? AdminSort = null);
