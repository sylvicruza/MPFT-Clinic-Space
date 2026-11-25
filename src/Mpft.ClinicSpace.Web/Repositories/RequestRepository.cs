using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Mpft.ClinicSpace.Web.Data;
using Mpft.ClinicSpace.Web.Dtos;
using Mpft.ClinicSpace.Web.Entities;
using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Repositories;

public sealed class RequestRepository(ApplicationDbContext db) : IRequestRepository
{
    public Task<List<RequestSummary>> MyRequestsAsync(string requesterId, CancellationToken cancellationToken) =>
        Summaries(db.Requests.AsNoTracking().Where(request => request.RequesterId == requesterId)
            .OrderByDescending(request => request.SubmittedUtc).ThenByDescending(request => request.Id))
            .ToListAsync(cancellationToken);

    public Task<RequestDetails?> MyRequestAsync(int id, string requesterId, CancellationToken cancellationToken) =>
        DetailsAsync(db.Requests.AsNoTracking().Where(request => request.Id == id && request.RequesterId == requesterId),
            includeDecisionMaker: false, cancellationToken);

    public Task<RequestDetails?> AdminRequestAsync(int id, CancellationToken cancellationToken) =>
        DetailsAsync(db.Requests.AsNoTracking().Where(request => request.Id == id), includeDecisionMaker: true, cancellationToken);

    public Task<List<RequestSummary>> AdminRequestsAsync(RequestListOptions options, CancellationToken cancellationToken)
    {
        var query = db.Requests.AsNoTracking();
        if (options.Status is RequestStatus status)
            query = query.Where(request => request.Status == status);

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            var search = options.Search.Trim();
            var reference = int.TryParse(search.TrimStart('#'), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                ? id : (int?)null;
            // Escape LIKE wildcards so user-entered punctuation is matched literally.
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(request => request.Id == reference
                || EF.Functions.Like(request.Requester.DisplayName, pattern, "\\")
                || EF.Functions.Like(request.Requester.Email!, pattern, "\\")
                || EF.Functions.Like(request.Building.Name, pattern, "\\")
                || EF.Functions.Like(request.Building.Site.Name, pattern, "\\")
                || EF.Functions.Like(request.Building.Site.Region.Name, pattern, "\\")
                || EF.Functions.Like(request.CostCode, pattern, "\\"));
        }

        var ordered = options.Sort switch
        {
            RequestSort.OldestSubmitted => query.OrderBy(request => request.SubmittedUtc).ThenBy(request => request.Id),
            RequestSort.EarliestStart => query.OrderBy(request => request.StartsUtc).ThenBy(request => request.Id),
            _ => query.OrderByDescending(request => request.SubmittedUtc).ThenByDescending(request => request.Id)
        };
        return Summaries(ordered).ToListAsync(cancellationToken);
    }

    public async Task<int> AddAsync(ClinicalSpaceRequest request, CancellationToken cancellationToken)
    {
        db.Requests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        return request.Id;
    }

    public async Task<DecisionWriteResult> RecordDecisionAsync(int id, string administratorId, RequestStatus outcome,
        DateTime decidedUtc, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Including the current status in the UPDATE allows only one administrator to decide the request.
        var updated = await db.Requests.Where(request => request.Id == id && request.Status == RequestStatus.Submitted)
            .ExecuteUpdateAsync(update => update.SetProperty(request => request.Status, outcome)
                .SetProperty(request => request.DecidedById, administratorId)
                .SetProperty(request => request.DecidedUtc, decidedUtc), cancellationToken);
        if (updated == 0)
            return await db.Requests.AnyAsync(request => request.Id == id, cancellationToken)
                ? DecisionWriteResult.AlreadyDecided : DecisionWriteResult.NotFound;

        var recipient = await db.Requests.Where(request => request.Id == id)
            .Select(request => request.Requester.Email).SingleAsync(cancellationToken);
        db.DecisionNotifications.Add(new DecisionNotification
        {
            RequestId = id,
            Recipient = recipient ?? throw new InvalidOperationException("Requester email is missing."),
            Outcome = outcome,
            CreatedUtc = decidedUtc
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return DecisionWriteResult.Recorded;
    }

    private static IQueryable<RequestSummary> Summaries(IQueryable<ClinicalSpaceRequest> query) =>
        query.Select(item => new RequestSummary(item.Id, item.Requester.DisplayName, item.Building.Name,
            item.StartsUtc, item.SubmittedUtc, item.DecidedUtc, item.Status));

    private static Task<RequestDetails?> DetailsAsync(IQueryable<ClinicalSpaceRequest> query, bool includeDecisionMaker,
        CancellationToken cancellationToken) =>
        query.Select(item => new RequestDetails(item.Id, item.Status, item.Building.Site.Region.Name,
            item.Building.Site.Name, item.Building.Name, item.StartsUtc, item.EndsUtc, item.Requester.DisplayName,
            item.Requester.Email, item.CostCode, item.BudgetHolderName, item.BudgetHolderEmail, item.RequiresSink,
            item.RequiresClinicalCouch, item.AdditionalRequirements, item.SubmittedUtc, item.DecidedUtc,
            includeDecisionMaker && item.DecidedBy != null ? item.DecidedBy.DisplayName : null, item.TermsVersion))
            .SingleOrDefaultAsync(cancellationToken);
}
