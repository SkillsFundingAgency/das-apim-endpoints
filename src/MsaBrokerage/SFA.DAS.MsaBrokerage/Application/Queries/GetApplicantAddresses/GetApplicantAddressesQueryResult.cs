using System.Collections.Generic;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Application.Queries.GetApplicantAddresses;

public class GetApplicantAddressesQueryResult
{
    public List<Address> Addresses { get; set; } = [];
}
