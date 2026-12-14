using MediatR;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Requests;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.EmployerFinanceJobs.Queries.GetCommittedApprenticeships;

public class GetCommittedApprenticeshipsQueryHandler(
    ICommitmentsV2ApiClient<CommitmentsV2ApiConfiguration> commitmentsV2ApiClient)
    : IRequestHandler<GetCommittedApprenticeshipsQuery, GetCommittedApprenticeshipsResult>
{
    public async Task<GetCommittedApprenticeshipsResult> Handle(GetCommittedApprenticeshipsQuery request, CancellationToken cancellationToken)
    {
        // The account's own learners are read by account, and the learners it funds by transfer are read by transfer sender
        var response = await commitmentsV2ApiClient.Get<GetCommittedLearnersCostByAccountIdResponse>(
            new GetCommittedLearnersCostByAccountIdRequest(
                request.IsTransferOut ? null : request.AccountId,
                request.PageNumber,
                request.PageSize,
                request.IsTransferOut ? request.AccountId : null,
                [.. ImportLearnersRules.ActiveStatuses],
                LastUpdated: ImportLearnersRules.GetLastUpdatedFilter(request.LastSuccessfulImportDate)));

        // Learners funded by a transfer from another account are that account's cost, not this one's.
        // Learners with no approved on date are skipped, as the projection needs an approval date
        var apprenticeships = (response?.Apprenticeships ?? [])
            .Where(a => request.IsTransferOut || a.TransferSenderId == null)
            .Where(a => a.ApprovedOn != null)
            .Select(a => ImportLearnersApprenticeship.From(a, request.IsTransferOut))
            .ToList();

        return new GetCommittedApprenticeshipsResult
        {
            TotalApprenticeshipsFound = response?.TotalApprenticeshipsFound ?? 0,
            Apprenticeships = apprenticeships
        };
    }
}
