using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SFA.DAS.MsaBrokerage.InnerApi.Responses;

public class GetCandidateResponse
{
    private const int DeletedStatus = 3;

    public Guid Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DateTime CreatedOn { get; set; }
    public AddressItem Address { get; set; }

    public JsonElement Status { get; set; }

    [JsonIgnore]
    public bool IsDeleted => Status.ValueKind switch
    {
        JsonValueKind.Number => Status.TryGetInt32(out var value) && value == DeletedStatus,
        JsonValueKind.String => string.Equals(Status.GetString(), "Deleted", StringComparison.OrdinalIgnoreCase),
        _ => false
    };
}
