using System.Net;
using MediatR;
using SFA.DAS.AdminRoatp.Infrastructure;
using SFA.DAS.AdminRoatp.InnerApi.Models;
using SFA.DAS.AdminRoatp.InnerApi.Requests;
using SFA.DAS.AdminRoatp.InnerApi.Responses;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.AdminRoatp.Application.Commands.RemoveProviderRestrictedApprenticeship;

public class RemoveProviderRestrictedApprenticeshipCommandHandler(
    IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration> _courseManagementApiClient,
    IRoatpCMApiRestClient _roatpCmApiRestClient) : IRequestHandler<RemoveProviderRestrictedApprenticeshipCommand>
{
    public async Task Handle(RemoveProviderRestrictedApprenticeshipCommand command, CancellationToken cancellationToken)
    {
        var providerAllowedCourseResponse = await _courseManagementApiClient.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse?>(new GetProviderAllowedCourseDetailsRequest(command.Ukprn, command.LarsCode));

        providerAllowedCourseResponse.EnsureSuccessStatusCode();

        switch (providerAllowedCourseResponse)
        {
            case { StatusCode: HttpStatusCode.NoContent }:
                await CreateProviderAllowedCourse(command);
                return;

            case { StatusCode: HttpStatusCode.OK, Body.IsCourseRestricted: true }:
                await UpdateProviderAllowedCourse(command);
                return;

            case { StatusCode: HttpStatusCode.OK, Body.IsCourseRestricted: false }:
                await DeleteProviderAllowedCourse(command, cancellationToken);
                return;
        }
    }

    private async Task CreateProviderAllowedCourse(RemoveProviderRestrictedApprenticeshipCommand command)
    {
        var model = new AddProviderAllowedCourseModel
        {
            UserId = command.UserId,
            UserDisplayName = command.UserDisplayName,
            LastDateStarts = null,
            IsStartRestricted = false
        };

        var request = new AddProviderAllowedCourseRequest(command.Ukprn, command.LarsCode, model);

        ApiResponse<Unit> response = await _courseManagementApiClient.PostWithResponseCode<Unit>(request);

        response.EnsureSuccessStatusCode();
    }

    private async Task UpdateProviderAllowedCourse(RemoveProviderRestrictedApprenticeshipCommand command)
    {
        var request = new PutProviderAllowedCourseRequest(command.Ukprn, command.LarsCode, new PutProviderAllowedCourseModel(null, command.UserId, command.UserDisplayName));

        await _courseManagementApiClient.Put(request);
    }

    private async Task DeleteProviderAllowedCourse(RemoveProviderRestrictedApprenticeshipCommand command, CancellationToken cancellationToken)
    {
        Refit.ApiResponse<object> response = await _roatpCmApiRestClient.DeleteProviderAllowedCourse(
            command.Ukprn,
            command.LarsCode,
            command.UserId,
            command.UserDisplayName,
            cancellationToken);

        await response.EnsureSuccessStatusCodeAsync();
    }
}
