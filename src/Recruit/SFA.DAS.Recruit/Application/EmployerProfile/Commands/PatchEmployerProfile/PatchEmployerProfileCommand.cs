using MediatR;

namespace SFA.DAS.Recruit.Application.EmployerProfile.Commands.PatchEmployerProfile;

public record PatchEmployerProfileCommand(long AccountLegalEntityId, Contracts.ApiResponses.EmployerProfile EmployerProfile) : IRequest;