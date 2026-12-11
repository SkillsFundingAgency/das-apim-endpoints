using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewsByIds;

public class GetApplicationReviewsByIdsQueryHandler(
    IRecruitApiClient recruitApiClient, ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
    : IRequestHandler<GetApplicationReviewsByIdsQuery, GetApplicationReviewsByIdsQueryResult>
{
    public async Task<GetApplicationReviewsByIdsQueryResult> Handle(GetApplicationReviewsByIdsQuery query, CancellationToken cancellationToken)
    {
        var request = new PostApplicationreviewsApiRequest { Data = query.ApplicationIds };
        var recruitApiResponse = await recruitApiClient.PostWithResponseCode<List<Guid>, List<GetApplicationReviewResponse>>(request);

        // If the API itself failed or returned nothing
        if (recruitApiResponse.Body is not { Count: > 0 })
        {
            return new GetApplicationReviewsByIdsQueryResult { ApplicationReviews = [] };
        }
        
        var applicationReviews = recruitApiResponse.Body.Select(Domain.ApplicationReview.From).ToList();
        foreach (var applicationReview in applicationReviews)
        {
            if (applicationReview?.ApplicationId == null)
            {
                continue;
            }

            var candidateApiResponse = await candidateApiClient.Get<Domain.Application>(
                new GetApplicationByIdApiRequest(applicationReview.ApplicationId.Value, applicationReview.CandidateId));

            var target = applicationReviews.FirstOrDefault(x => x.ApplicationId == applicationReview.ApplicationId);
            target?.Application = candidateApiResponse;
        }

        return new GetApplicationReviewsByIdsQueryResult
        {
            ApplicationReviews = applicationReviews
        };
    }
}