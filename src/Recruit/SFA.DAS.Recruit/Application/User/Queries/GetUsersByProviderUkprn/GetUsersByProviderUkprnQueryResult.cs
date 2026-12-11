using System.Collections.Generic;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUsersByProviderUkprn;

public sealed record GetUsersByProviderUkprnQueryResult(List<RecruitUser> Users);