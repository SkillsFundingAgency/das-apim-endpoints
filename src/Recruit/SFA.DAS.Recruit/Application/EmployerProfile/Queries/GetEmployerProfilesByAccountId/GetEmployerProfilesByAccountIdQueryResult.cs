using System.Collections.Generic;

namespace SFA.DAS.Recruit.Application.EmployerProfile.Queries.GetEmployerProfilesByAccountId;

public record GetEmployerProfilesByAccountIdQueryResult
{
    public List<Contracts.ApiResponses.EmployerProfile> EmployerProfiles { get; set; } = [];
}