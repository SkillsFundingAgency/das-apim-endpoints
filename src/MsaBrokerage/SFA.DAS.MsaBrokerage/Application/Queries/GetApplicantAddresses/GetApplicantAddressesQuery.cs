using System;
using MediatR;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantAddresses;

public class GetApplicantAddressesQuery : IRequest<GetApplicantAddressesQueryResult>
{
    public Guid ApplicantId { get; set; }
}
