using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Api.Models;

public class AddressResponse
{
    public string AddressLine1 { get; set; }
    public string AddressLine2 { get; set; }
    public string Town { get; set; }
    public string PostCode { get; set; }

    public static implicit operator AddressResponse(Address source)
    {
        if (source == null) return null;

        return new AddressResponse
        {
            AddressLine1 = source.AddressLine1,
            AddressLine2 = source.AddressLine2,
            Town = source.Town,
            PostCode = source.Postcode
        };
    }
}
