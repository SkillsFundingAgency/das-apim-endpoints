using System;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;

namespace SFA.DAS.MsaBrokerage.Models;

public class Candidate
{
    public Guid Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DateTime CreatedOn { get; set; }

    public Address Address { get; set; }

    public static implicit operator Candidate(CandidateItem source)
    {
        if (source == null) return null;

        return new Candidate
        {
            Id = source.Id,
            FirstName = source.FirstName,
            LastName = source.LastName,
            Email = source.Email,
            PhoneNumber = source.PhoneNumber,
            DateOfBirth = source.DateOfBirth,
            CreatedOn = source.CreatedOn
        };
    }

    public static implicit operator Candidate(GetCandidateResponse source)
    {
        if (source == null) return null;

        return new Candidate
        {
            Id = source.Id,
            FirstName = source.FirstName,
            LastName = source.LastName,
            Email = source.Email,
            PhoneNumber = source.PhoneNumber,
            DateOfBirth = source.DateOfBirth,
            CreatedOn = source.CreatedOn,
            Address = source.Address
        };
    }
}
