using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Services.ServiceImpl;

public interface IRequestService
{
    Task<List<RequestSummary>> MyRequestsAsync(string requesterId, CancellationToken cancellationToken);
    Task<RequestDetails?> MyRequestAsync(int id, string requesterId, CancellationToken cancellationToken);
    Task<List<RequestSummary>> AdminRequestsAsync(RequestListOptions options, CancellationToken cancellationToken);
    Task<RequestDetails?> AdminRequestAsync(int id, CancellationToken cancellationToken);
    Task<SubmissionResult> SubmitAsync(SubmitRequest input, CancellationToken cancellationToken);
    Task<DecisionResult> DecideAsync(int id, string administratorId, RequestStatus outcome, CancellationToken cancellationToken);
}
