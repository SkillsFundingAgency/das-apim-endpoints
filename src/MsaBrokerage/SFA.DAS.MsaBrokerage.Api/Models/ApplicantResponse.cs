using System;
using System.Collections.Generic;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Api.Models;

public class ApplicantResponse
{
    public Guid ApplicantId { get; set; }
    public string Email { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string TelephoneNumber { get; set; }
    public List<LinkResponse> Links { get; set; } = [];

    public static ApplicantResponse From(Candidate source)
    {
        if (source == null) return null;

        return new ApplicantResponse
        {
            ApplicantId = source.Id,
            Email = source.Email,
            FirstName = source.FirstName,
            LastName = source.LastName,
            DateOfBirth = source.DateOfBirth.HasValue ? DateOnly.FromDateTime(source.DateOfBirth.Value) : null,
            TelephoneNumber = source.PhoneNumber,
            Links = ApplicantLinks.For(source.Id)
        };
    }
}
