using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Api.Models.Users;

public sealed record GetUserRequest
{
    public required string Email { get; set; }
    public required UserType UserType { get; set; }
}