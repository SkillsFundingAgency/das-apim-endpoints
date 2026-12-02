using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.FindAnApprenticeship.Application.Commands.Users.Address;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Responses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Users.SelectedAddress;
public class CreateAddressCommandHandler(
    ICandidateApiClient<CandidateApiConfiguration> candidateApiClient,
    ILocationLookupService locationLookupService)
    : IRequestHandler<CreateAddressCommand, Unit>
{
    public async Task<Unit> Handle(CreateAddressCommand request, CancellationToken cancellationToken)
    {
        var geoPoint = await locationLookupService.GetLocationInformation(request.Postcode, default, default);

        var postData = new PutCandidateAddressApiRequestData
        {
            Uprn = request.Uprn,
            Email = request.Email,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            AddressLine3 = request.AddressLine3,
            AddressLine4 = request.AddressLine4,
            Latitude = geoPoint is not null ? geoPoint.GeoPoint[0] : 0,
            Longitude = geoPoint is not null ? geoPoint.GeoPoint[1] : 0,
            Postcode = request.Postcode
        };

        var postRequest = new PutCandidateAddressApiRequest(request.CandidateId, postData);

        var response = await candidateApiClient.PutWithResponseCode<PostCandidateAddressApiResponse>(postRequest);

        if ((int)response.StatusCode > 300)
        {
            throw new InvalidOperationException();
        }

        return Unit.Value;
    }
}
