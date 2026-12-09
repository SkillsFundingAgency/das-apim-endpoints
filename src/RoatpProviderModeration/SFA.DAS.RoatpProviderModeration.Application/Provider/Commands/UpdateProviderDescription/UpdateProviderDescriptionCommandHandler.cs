using System.Web;
using MediatR;
using SFA.DAS.RoatpProviderModeration.Application.Infrastructure;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Requests;


namespace SFA.DAS.RoatpProviderModeration.Application.Provider.Commands.UpdateProviderDescription;

public class UpdateProviderDescriptionCommandHandler : IRequestHandler<UpdateProviderDescriptionCommand>
{
    private readonly IRoatpV2ApiClient _innerApiClient;
    public UpdateProviderDescriptionCommandHandler(IRoatpV2ApiClient innerApiClient)
    {
        _innerApiClient = innerApiClient;
    }

    public async Task Handle(UpdateProviderDescriptionCommand command, CancellationToken cancellationToken)
    {
        var patchOperations = BuildDataPatchFromModel(command.ProviderDescription);

        await _innerApiClient.UpdateProviderDescription(
                command.Ukprn,
                HttpUtility.UrlEncode(command.UserId),
                HttpUtility.UrlEncode(command.UserDisplayName),
                patchOperations,
                cancellationToken);

    }

    private List<PatchOperation> BuildDataPatchFromModel(string providerDescription)
    {
        var data = new List<PatchOperation>();

        if (providerDescription != null)
            data.Add(new PatchOperation { Path = "MarketingInfo", Value = providerDescription, Op = "replace" });

        return data;
    }
}
