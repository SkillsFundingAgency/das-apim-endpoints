using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Recruit.GraphQL;
using SFA.DAS.Recruit.GraphQL.RecruitInner.Mappers;

namespace SFA.DAS.Recruit.Application.Vacancies.Queries.GetVacancyById;

public class GetVacancyByIdQueryHandler(IRecruitGqlClient recruitGqlClient) : IRequestHandler<GetVacancyByIdQuery, GetVacancyByIdQueryResult>
{
    public async Task<GetVacancyByIdQueryResult> Handle(GetVacancyByIdQuery request, CancellationToken cancellationToken)
    {
        var response = await recruitGqlClient.GetVacancyById.ExecuteAsync(request.Id, cancellationToken);
        if (response is not { Data.Vacancies.Count: > 0 })
        {
            return GetVacancyByIdQueryResult.None;
        }
        
        var vacancy = GqlVacancyMapper.From(response.Data.Vacancies[0]);
        return new GetVacancyByIdQueryResult(vacancy);
    }
}