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

namespace SFA.DAS.AdminRoatp.Application.Commands.AddProviderRestrictedApprenticeship;

public class AddProviderRestrictedApprenticeshipCommandHandler(
    IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration> _courseManagementApiClient,
    IRoatpCMApiRestClient _roatpCmApiRestClient) : IRequestHandler<AddProviderRestrictedApprenticeshipCommand>
{
    private static readonly DateTime StartRestrictedDate = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public async Task Handle(AddProviderRestrictedApprenticeshipCommand command, CancellationToken cancellationToken)
    {
        var providerAllowedCourseResponse = await _courseManagementApiClient.GetWithResponseCode<GetProviderAllowedCourseDetailsResponse?>(new GetProviderAllowedCourseDetailsRequest(command.Ukprn, command.LarsCode));

        providerAllowedCourseResponse.EnsureSuccessStatusCode();

        var providerCourseResponse = await _courseManagementApiClient.GetWithResponseCode<GetProviderCourseResponse>(new GetProviderCourseRequest(command.Ukprn, command.LarsCode));

        switch (providerAllowedCourseResponse, providerCourseResponse)
        {
            case ({ StatusCode: HttpStatusCode.NoContent }, { StatusCode: HttpStatusCode.BadRequest }):
                await CreateProviderAllowedCourse(command, false);
                return;

            case ({ StatusCode: HttpStatusCode.NoContent }, { StatusCode: HttpStatusCode.OK }):
                await CreateProviderAllowedCourse(command, true);
                return;

            case ({ StatusCode: HttpStatusCode.OK, Body.IsCourseRestricted: false }, { StatusCode: HttpStatusCode.BadRequest }):
                await UpdateProviderAllowedCourse(command, false);
                return;

            case ({ StatusCode: HttpStatusCode.OK, Body.IsCourseRestricted: true }, { StatusCode: HttpStatusCode.BadRequest }):
                await DeleteProviderAllowedCourse(command, cancellationToken);
                return;

            case ({ StatusCode: HttpStatusCode.OK }, { StatusCode: HttpStatusCode.OK }):
                await UpdateProviderAllowedCourse(command, true);
                return;
        }

        providerCourseResponse.EnsureSuccessStatusCode();
    }

    private async Task CreateProviderAllowedCourse(AddProviderRestrictedApprenticeshipCommand command, bool providerCourseExists)
    {
        var model = new AddProviderAllowedCourseModel
        {
            UserId = command.UserId,
            UserDisplayName = command.UserDisplayName,
            LastDateStarts = !providerCourseExists ? null : command.LastDateStarts,
            IsStartRestricted = !providerCourseExists
        };

        var request = new AddProviderAllowedCourseRequest(command.Ukprn, command.LarsCode, model);

        ApiResponse<Unit> response = await _courseManagementApiClient.PostWithResponseCode<Unit>(request);

        response.EnsureSuccessStatusCode();
    }

    private async Task UpdateProviderAllowedCourse(AddProviderRestrictedApprenticeshipCommand command, bool providerCourseExists)
    {
        DateTime? lastDateStarts = providerCourseExists ? command.LastDateStarts : StartRestrictedDate;
        PutProviderAllowedCourseModel model = new(lastDateStarts, command.UserId, command.UserDisplayName);
        var request = new PutProviderAllowedCourseRequest(command.Ukprn, command.LarsCode, model);

        await _courseManagementApiClient.Put(request);
    }

    private async Task DeleteProviderAllowedCourse(AddProviderRestrictedApprenticeshipCommand command, CancellationToken cancellationToken)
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
