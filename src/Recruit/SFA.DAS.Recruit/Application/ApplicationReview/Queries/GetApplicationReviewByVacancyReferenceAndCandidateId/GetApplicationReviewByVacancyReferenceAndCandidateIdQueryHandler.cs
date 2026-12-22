using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.Extensions;
using SFA.DAS.Recruit.InnerApi.Requests;
using SFA.DAS.Recruit.InnerApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.Recruit.Application.ApplicationReview.Queries.GetApplicationReviewByVacancyReferenceAndCandidateId;

public class GetApplicationReviewByVacancyReferenceAndCandidateIdQueryHandler(
    IRecruitApiClient recruitApiClient,
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient) :
    IRequestHandler<GetApplicationReviewByVacancyReferenceAndCandidateIdQuery, GetApplicationReviewByVacancyReferenceAndCandidateIdQueryResult>
{
    public async Task<GetApplicationReviewByVacancyReferenceAndCandidateIdQueryResult> Handle(GetApplicationReviewByVacancyReferenceAndCandidateIdQuery request, CancellationToken cancellationToken)
    {
        var recruitRequest = new GetApplicationreviewsByVacancyReferenceCandidateByCandidateIdApiRequest(request.VacancyReference, request.CandidateId);
        var recruitResponse = await recruitApiClient.Get<GetApplicationReviewResponse>(recruitRequest);
        
        if (recruitResponse == null)
        {
            return new GetApplicationReviewByVacancyReferenceAndCandidateIdQueryResult();
        }
        
        var candidateResponse = await candidateApiClient.Get<GetApplicationsByVacancyReferenceApiResponse>(new GetApplicationsByVacancyReferenceApiRequest(request.VacancyReference));
        var applicationReview = Domain.ApplicationReview.From(recruitResponse);
        applicationReview.Application = candidateResponse?.Applications?.Find(a => a.Id == recruitResponse.ApplicationId);

        return new GetApplicationReviewByVacancyReferenceAndCandidateIdQueryResult
        {
            ApplicationReview = applicationReview
        };
    }
}