using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.CreateJob;

public class CreateJobCommandHandler(ICandidateApiClient<CandidateApiConfiguration> apiClient)
    : IRequestHandler<CreateJobCommand, CreateJobCommandResult>
{
    public async Task<CreateJobCommandResult?> Handle(CreateJobCommand command, CancellationToken cancellationToken)
    {
        var requestBody = new PutUpsertWorkHistoryApiRequest.PutUpsertWorkHistoryApiRequestData
        {
            Employer = command.EmployerName,
            Description = command.JobDescription,
            JobTitle = command.JobTitle,
            StartDate = command.StartDate,
            EndDate = command.EndDate,
            WorkHistoryType = WorkHistoryType.Job
        };
        var request = new PutUpsertWorkHistoryApiRequest(command.ApplicationId, command.CandidateId, Guid.NewGuid(), requestBody);

        var result = await apiClient.PutWithResponseCode<PutUpsertWorkHistoryApiResponse>(request);
        result.EnsureSuccessStatusCode();

        if (result is null) return null;

        return new CreateJobCommandResult
        {
            Id = result.Body.Id
        };
    }
}
