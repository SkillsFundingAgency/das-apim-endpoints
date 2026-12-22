using System;
using MediatR;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplications;

public class GetApplicationsQuery : IRequest<GetApplicationsQueryResult>
{
    public DateTime? AddedFromDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; }
}
