using System;
using MediatR;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicant;

public class GetApplicantQuery : IRequest<GetApplicantQueryResult>
{
    public Guid ApplicantId { get; set; }
}
