using MediatR;
using SFA.DAS.RoatpProviderModeration.Application.Infrastructure;

namespace SFA.DAS.RoatpProviderModeration.Application.Provider.Commands.UpdateProviderDescription;

public class UpdateProviderDescriptionCommandHandler(IRoatpV2ApiClient _innerApiClient) : IRequestHandler<UpdateProviderDescriptionCommand>
{
    public Task Handle(UpdateProviderDescriptionCommand command, CancellationToken cancellationToken)
    {
        return _innerApiClient.UpdateProviderDescription(
            command.Ukprn,
            command.GetPatchOperations(),
            command.UserId,
            command.UserDisplayName,
            cancellationToken);
    }
}
