using System;
using MediatR;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantApplications;

public class GetApplicantApplicationsQuery : IRequest<GetApplicantApplicationsQueryResult>
{
    public Guid ApplicantId { get; set; }
}
