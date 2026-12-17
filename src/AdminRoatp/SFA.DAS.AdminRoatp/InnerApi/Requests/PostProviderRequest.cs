using SFA.DAS.AdminRoatp.Application.Commands.CreateProvider;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.AdminRoatp.InnerApi.Requests;
public class PostProviderRequest : IPostApiRequest
{
    public string PostUrl => "providers";

    public object Data { get; set; }

    public PostProviderRequest(CreateProviderModel data)
    {
        Data = data;
    }
}
