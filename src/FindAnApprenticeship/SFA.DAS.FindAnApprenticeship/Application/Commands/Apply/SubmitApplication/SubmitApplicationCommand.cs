using System;
using MediatR;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.SubmitApplication;

public class SubmitApplicationCommand : IRequest
{
    public Guid ApplicationId { get; set; }
    public Guid CandidateId { get; set; }
}