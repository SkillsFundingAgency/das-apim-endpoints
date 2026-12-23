using MediatR;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Requests;

namespace SFA.DAS.RoatpProviderModeration.Application.Provider.Commands.UpdateProviderDescription;

public class UpdateProviderDescriptionCommand : IRequest
{
    public int Ukprn { get; set; }
    public string UserId { get; set; }
    public string UserDisplayName { get; set; }
    public string ProviderDescription { get; set; }

    public List<PatchOperation> GetPatchOperations()
    {
        var operations = new List<PatchOperation>();

        if (ProviderDescription != null)
            operations.Add(new PatchOperation { Path = "MarketingInfo", Value = ProviderDescription, Op = "replace" });

        return operations;
    }
}
