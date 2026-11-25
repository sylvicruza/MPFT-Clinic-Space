using Mpft.ClinicSpace.Web.Dtos;

namespace Mpft.ClinicSpace.Web.ViewModels;

public sealed record AdminQueueViewModel(RequestListOptions Options, IReadOnlyList<RequestSummary> Requests)
{
    public const int MaxSearchLength = 100;
}
