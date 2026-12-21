using System;
using System.Collections.Generic;
using MediatR;

namespace SFA.DAS.Recruit.Application.User.Commands.UpsertUser;

public class UpsertUserCommand : IRequest
{
    public Guid Id { get; set; }
    public UserDto User { get; set; }
}

public class UserDto
{
    public string? IdamsUserId { get; set; } 
    public required string UserType { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? LastSignedInDate { get; set; }
    public IList<long> EmployerAccountIds { get; set; } = [];
    public long? Ukprn { get; set; }
    public DateTime? TransferredVacanciesEmployerRevokedPermissionAlertDismissedOn { get; set; }
    public DateTime? ClosedVacanciesBlockedProviderAlertDismissedOn { get; set; }
    public DateTime? TransferredVacanciesBlockedProviderAlertDismissedOn { get; set; }
    public DateTime? ClosedVacanciesWithdrawnByQaAlertDismissedOn { get; set; }
    public string? DfEUserId { get; set; }
}