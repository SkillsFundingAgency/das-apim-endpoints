using System.Collections.Generic;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.User.Queries.GetUsersByEmployerAccountId;

public sealed record GetUsersByEmployerAccountIdQueryResult(List<RecruitUser> Users);