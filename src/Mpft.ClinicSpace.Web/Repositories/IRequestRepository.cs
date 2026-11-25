using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Repositories;

public enum DecisionWriteResult
{
    Recorded,
    AlreadyDecided,
    NotFound
}

public interface IRequestRepository
{
    Task<List<RequestSummary>> MyRequestsAsync(string requesterId, CancellationToken cancellationToken);
    Task<RequestDetails?> MyRequestAsync(int id, string requesterId, CancellationToken cancellationToken);
    Task<List<RequestSummary>> AdminRequestsAsync(RequestListOptions options, CancellationToken cancellationToken);
    Task<RequestDetails?> AdminRequestAsync(int id, CancellationToken cancellationToken);
    Task<int> AddAsync(ClinicalSpaceRequest request, CancellationToken cancellationToken);

    // Saves the decision and queues its notification in the same transaction.
    Task<DecisionWriteResult> RecordDecisionAsync(int id, string administratorId, RequestStatus outcome,
        DateTime decidedUtc, CancellationToken cancellationToken);
}
