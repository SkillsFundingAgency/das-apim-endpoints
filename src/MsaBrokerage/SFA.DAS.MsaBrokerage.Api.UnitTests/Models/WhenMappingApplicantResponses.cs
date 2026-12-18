using System;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.MsaBrokerage.Api.Models;
using SFA.DAS.MsaBrokerage.Application.Queries.GetApplicants;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.Api.UnitTests.Models;

public class WhenMappingApplicantResponses
{
    [Test, MoqAutoData]
    public void Then_The_Applicant_Fields_Are_Mapped(Candidate source)
    {
        source.DateOfBirth = new DateTime(2004, 3, 15, 0, 0, 0);

        var actual = ApplicantResponse.From(source);

        actual.ApplicantId.Should().Be(source.Id);
        actual.Email.Should().Be(source.Email);
        actual.FirstName.Should().Be(source.FirstName);
        actual.LastName.Should().Be(source.LastName);
        actual.DateOfBirth.Should().Be(new DateOnly(2004, 3, 15));
        actual.TelephoneNumber.Should().Be(source.PhoneNumber);
    }

    [Test, MoqAutoData]
    public void Then_The_Links_Are_Relative_To_The_Gateway_And_Point_At_The_Applicant_Its_Addresses_And_Its_Applications(Candidate source)
    {
        var actual = ApplicantResponse.From(source);

        actual.Links.Select(l => (l.Rel, l.Method, l.Href)).Should().Equal(
            ("self", "GET", $"/msabrokerage/apprenticeship/applicants/{source.Id}"),
            ("addresses", "GET", $"/msabrokerage/apprenticeship/applicants/{source.Id}/addresses"),
            ("applications", "GET", $"/msabrokerage/apprenticeship/applicants/{source.Id}/applications"));
    }

    [Test, MoqAutoData]
    public void Then_The_Address_Fields_Are_Mapped(Address source)
    {
        var actual = (AddressResponse)source;

        actual.AddressLine1.Should().Be(source.AddressLine1);
        actual.AddressLine2.Should().Be(source.AddressLine2);
        actual.Town.Should().Be(source.Town);
        actual.PostCode.Should().Be(source.Postcode);
    }

    [Test, MoqAutoData]
    public void Then_The_Application_Fields_Are_Mapped(CandidateApplication source)
    {
        var actual = (ApplicationResponse)source;

        actual.ApplicationId.Should().Be(source.Id);
        actual.ApplicantId.Should().Be(source.CandidateId);
        actual.Standard.Should().Be(source.Standard);
        actual.EmployerName.Should().Be(source.EmployerName);
        actual.ApplicationSubmissionDate.Should().Be(source.ApplicationSubmissionDate);
        actual.VacancyReferenceNumber.Should().Be(source.VacancyReferenceNumber);
        actual.Status.Should().Be(source.DisplayStatus);
    }

    [TestCase("VAC1000012345", 1000012345L)]
    [TestCase("vac1000012345", 1000012345L)]
    [TestCase("1000012345", 1000012345L)]
    [TestCase(" VAC1000012345 ", 1000012345L)]
    [TestCase("VACabc", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void Then_The_Vacancy_Reference_Number_Is_The_Numeric_Part_Of_The_Reference(string vacancyReference, long? expected)
    {
        var source = new CandidateApplication { VacancyReference = vacancyReference };

        var actual = (ApplicationResponse)source;

        actual.VacancyReferenceNumber.Should().Be(expected);
    }

    [Test, MoqAutoData]
    public void Then_The_Page_Info_Is_Mapped(GetApplicantsQueryResult source)
    {
        var actual = GetApplicantsResponse.From(source);

        actual.PageInfo.Page.Should().Be(source.PageNumber);
        actual.PageInfo.PageSize.Should().Be(source.PageSize);
        actual.PageInfo.TotalItems.Should().Be(source.TotalCount);
        actual.Applicants.Select(a => a.ApplicantId).Should().BeEquivalentTo(source.Applicants.Select(a => a.Id));
    }

    [Test, MoqAutoData]
    public void Then_The_Json_Matches_The_OpenApi_Spec(GetApplicantsQueryResult applicants, CandidateApplication application, Address address)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        using var applicantsJson = JsonDocument.Parse(JsonSerializer.Serialize(GetApplicantsResponse.From(applicants), options));
        Names(applicantsJson.RootElement).Should().Equal("applicants", "pageInfo");
        Names(applicantsJson.RootElement.GetProperty("pageInfo")).Should().Equal("page", "pageSize", "totalItems");
        var applicant = applicantsJson.RootElement.GetProperty("applicants")[0];
        Names(applicant).Should().Equal("applicantId", "email", "firstName", "lastName", "dateOfBirth", "telephoneNumber", "links");
        Names(applicant.GetProperty("links")[0]).Should().Equal("href", "rel", "method");

        using var addressJson = JsonDocument.Parse(JsonSerializer.Serialize((AddressResponse)address, options));
        Names(addressJson.RootElement).Should().Equal("addressLine1", "addressLine2", "town", "postCode");

        application.VacancyReference = "VAC1000012345";
        using var applicationJson = JsonDocument.Parse(JsonSerializer.Serialize((ApplicationResponse)application, options));
        Names(applicationJson.RootElement).Should().Equal(
            "applicationId", "vacancyReferenceNumber", "applicantId", "standard", "employerName", "applicationSubmissionDate", "status");
        applicationJson.RootElement.GetProperty("vacancyReferenceNumber").GetInt64().Should().Be(1000012345);
        applicationJson.RootElement.GetProperty("applicationSubmissionDate").GetString().Should().EndWith("Z");
    }

    [Test]
    public void Then_The_Date_Of_Birth_Is_An_Iso_Date()
    {
        var source = new Candidate { Id = Guid.NewGuid(), DateOfBirth = new DateTime(2004, 1, 1) };

        var json = JsonSerializer.Serialize(ApplicantResponse.From(source), new JsonSerializerOptions(JsonSerializerDefaults.Web));

        json.Should().Contain("\"dateOfBirth\":\"2004-01-01\"");
    }

    private static string[] Names(JsonElement element)
    {
        return element.EnumerateObject().Select(p => p.Name).ToArray();
    }
}
