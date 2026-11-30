using MediatR;
using SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAll;
using SFA.DAS.Approvals.InnerApi.Requests;

namespace SFA.DAS.Approvals.Application.ChangeHistory.Queries.GetAllChangeHistoryEmployer;

public class GetAllChangeHistoryForEmployerQuery : GetAllChangeHistoryForEmployerRequest, IRequest<GetAllChangeHistoryForEmployerQueryResult>
{
}