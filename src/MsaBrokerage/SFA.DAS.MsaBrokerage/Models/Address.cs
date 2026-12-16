using SFA.DAS.MsaBrokerage.InnerApi.Responses;

namespace SFA.DAS.MsaBrokerage.Models;

public class Address
{
    public string AddressLine1 { get; set; }
    public string AddressLine2 { get; set; }
    public string Town { get; set; }
    public string County { get; set; }
    public string Postcode { get; set; }

    public static implicit operator Address(AddressItem source)
    {
        if (source == null) return null;

        return new Address
        {
            AddressLine1 = source.AddressLine1,
            AddressLine2 = source.AddressLine2,
            Town = source.Town,
            County = source.County,
            Postcode = source.Postcode
        };
    }
}
