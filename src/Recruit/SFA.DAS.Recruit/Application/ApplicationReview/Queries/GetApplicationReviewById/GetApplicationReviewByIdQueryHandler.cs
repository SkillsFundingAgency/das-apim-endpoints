using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewById;

public class GetApplicationReviewByIdQueryHandler(IRecruitApiClient recruitApiClient, ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
    : IRequestHandler<GetApplicationReviewByIdQuery, GetApplicationReviewByIdQueryResult>
{
    public async Task<GetApplicationReviewByIdQueryResult> Handle(GetApplicationReviewByIdQuery request, CancellationToken cancellationToken)
    {
        var recruitApiResponse = await recruitApiClient.Get<GetApplicationReviewResponse>(new GetApplicationreviewsByApplicationIdApiRequest(request.ApplicationReviewId));
        if (recruitApiResponse == null) return new GetApplicationReviewByIdQueryResult();
        
        var applicationReviewDetails = Domain.ApplicationReview.From(recruitApiResponse);

        if (recruitApiResponse.ApplicationId != null)
        {
            var candidateApiResponse = await candidateApiClient.Get<Domain.Application>(
                new GetApplicationByIdApiRequest(recruitApiResponse.ApplicationId.Value, recruitApiResponse.CandidateId));
            applicationReviewDetails.Application = candidateApiResponse;
        }

        return new GetApplicationReviewByIdQueryResult
        {
            ApplicationReview = applicationReviewDetails
        };
    }
}