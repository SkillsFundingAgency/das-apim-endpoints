using System;
using MediatR;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;

public class GetApplicantsQuery : IRequest<GetApplicantsQueryResult>
{
    public DateTime? AddedFromDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; }
}
