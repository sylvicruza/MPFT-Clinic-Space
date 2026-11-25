using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Enums;
using Mpft.ClinicSpace.Web.Helpers;
using Mpft.ClinicSpace.Web.Repositories;
using Mpft.ClinicSpace.Web.Services.ServiceImpl;

namespace Mpft.ClinicSpace.Web.Services;

public sealed class RequestService(
    IRequestRepository requests,
    ILocationRepository locations,
    INotificationService notifications,
    TimeProvider clock,
    ILogger<RequestService> logger) : IRequestService
{
    private const string CurrentTermsVersion = "exercise-v1";

    public Task<List<RequestSummary>> MyRequestsAsync(string requesterId, CancellationToken cancellationToken) =>
        requests.MyRequestsAsync(requesterId, cancellationToken);

    public Task<RequestDetails?> MyRequestAsync(int id, string requesterId, CancellationToken cancellationToken) =>
        requests.MyRequestAsync(id, requesterId, cancellationToken);

    public Task<List<RequestSummary>> AdminRequestsAsync(RequestListOptions options, CancellationToken cancellationToken) =>
        requests.AdminRequestsAsync(options, cancellationToken);

    public Task<RequestDetails?> AdminRequestAsync(int id, CancellationToken cancellationToken) =>
        requests.AdminRequestAsync(id, cancellationToken);

    public async Task<SubmissionResult> SubmitAsync(SubmitRequest input, CancellationToken cancellationToken)
    {
        var errors = new List<SubmissionError>();
        var startsUtc = ClinicTime.ToUtc(input.StartsLocal);
        var endsUtc = ClinicTime.ToUtc(input.EndsLocal);
        if (startsUtc is null) errors.Add(SubmissionError.InvalidStart);
        if (endsUtc is null) errors.Add(SubmissionError.InvalidEnd);
        if (startsUtc.HasValue && endsUtc.HasValue && endsUtc.Value <= startsUtc.Value)
            errors.Add(SubmissionError.EndBeforeStart);
        if (!input.AcceptsTerms) errors.Add(SubmissionError.MissingTerms);

        // Validate the whole hierarchy even if the options were selected in the browser.
        if (!await locations.ContainsAsync(input.RegionId, input.SiteId, input.BuildingId, cancellationToken))
            errors.Add(SubmissionError.InvalidLocation);
        if (errors.Count > 0) return new SubmissionResult(null, errors);

        var id = await requests.AddAsync(new ClinicalSpaceRequest
        {
            RequesterId = input.RequesterId,
            BuildingId = input.BuildingId,
            CostCode = input.CostCode.Trim(),
            BudgetHolderName = input.BudgetHolderName.Trim(),
            BudgetHolderEmail = input.BudgetHolderEmail.Trim(),
            StartsUtc = startsUtc!.Value,
            EndsUtc = endsUtc!.Value,
            RequiresSink = input.RequiresSink,
            RequiresClinicalCouch = input.RequiresClinicalCouch,
            AdditionalRequirements = input.AdditionalRequirements?.Trim(),
            TermsVersion = CurrentTermsVersion,
            Status = RequestStatus.Submitted,
            SubmittedUtc = clock.GetUtcNow().UtcDateTime
        }, cancellationToken);
        logger.LogInformation("Request {ClinicRequestId} submitted.", id);
        return new SubmissionResult(id, []);
    }

    public async Task<DecisionResult> DecideAsync(int id, string administratorId, RequestStatus outcome, CancellationToken cancellationToken)
    {
        if (outcome is not (RequestStatus.Accepted or RequestStatus.Rejected))
            throw new ArgumentOutOfRangeException(nameof(outcome));

        var write = await requests.RecordDecisionAsync(id, administratorId, outcome, clock.GetUtcNow().UtcDateTime,
            cancellationToken);
        if (write == DecisionWriteResult.AlreadyDecided) return DecisionResult.AlreadyDecided;
        if (write == DecisionWriteResult.NotFound) return DecisionResult.NotFound;

        logger.LogInformation("Request {ClinicRequestId} decision recorded as {Outcome}.", id, outcome.ToString());

        // A failed file write leaves a committed notification for the retry path.
        return await notifications.TryCaptureAsync(id, cancellationToken)
            ? DecisionResult.Saved
            : DecisionResult.NotificationPending;
    }
}
