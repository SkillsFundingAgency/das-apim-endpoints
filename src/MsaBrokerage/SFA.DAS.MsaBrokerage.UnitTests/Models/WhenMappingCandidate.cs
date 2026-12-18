using System;
using System.Text.Json;
using AutoFixture.NUnit3;
using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.MsaBrokerage.UnitTests.TestHelpers;

namespace SFA.DAS.MsaBrokerage.UnitTests.Models;

public class WhenMappingCandidate
{
    [Test, AutoData]
    public void Then_The_Candidate_Fields_Are_Mapped(CandidateItem source)
    {
        var actual = (Candidate)source;

        actual.Id.Should().Be(source.Id);
        actual.FirstName.Should().Be(source.FirstName);
        actual.LastName.Should().Be(source.LastName);
        actual.Email.Should().Be(source.Email);
        actual.PhoneNumber.Should().Be(source.PhoneNumber);
        actual.DateOfBirth.Should().Be(source.DateOfBirth);
        actual.CreatedOn.Should().Be(source.CreatedOn);
        actual.Address.Should().BeNull();
    }

    [Test, AutoData]
    public void Then_The_Single_Candidate_Response_Is_Mapped_With_Its_Address(Guid id)
    {
        var source = CandidateResponseBuilder.Build(id);

        var actual = (Candidate)source;

        actual.Id.Should().Be(id);
        actual.FirstName.Should().Be(source.FirstName);
        actual.LastName.Should().Be(source.LastName);
        actual.Email.Should().Be(source.Email);
        actual.PhoneNumber.Should().Be(source.PhoneNumber);
        actual.DateOfBirth.Should().Be(source.DateOfBirth);
        actual.Address.Should().BeEquivalentTo(source.Address);
    }

    [TestCase("3", true)]
    [TestCase("\"Deleted\"", true)]
    [TestCase("\"deleted\"", true)]
    [TestCase("1", false)]
    [TestCase("\"Completed\"", false)]
    [TestCase("null", false)]
    public void Then_IsDeleted_Handles_Numeric_And_Named_Statuses(string statusJson, bool expected)
    {
        var source = JsonSerializer.Deserialize<GetCandidateResponse>($"{{\"status\":{statusJson}}}",
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        source.IsDeleted.Should().Be(expected);
    }

    [Test, AutoData]
    public void Then_A_Missing_Address_Is_Null(Guid id)
    {
        var source = CandidateResponseBuilder.Build(id);
        source.Address = null;

        var actual = (Candidate)source;

        actual.Address.Should().BeNull();
    }

    [Test, AutoData]
    public void Then_The_Application_Fields_Are_Mapped(ApplicationItem source)
    {
        var actual = (CandidateApplication)source;

        actual.Id.Should().Be(source.Id);
        actual.CandidateId.Should().Be(source.CandidateId);
        actual.VacancyReference.Should().Be(source.VacancyReference);
        actual.Status.Should().Be(source.Status);
        actual.CreatedDate.Should().Be(source.CreatedDate);
        actual.SubmittedDate.Should().Be(source.SubmittedDate);
        actual.ResponseDate.Should().Be(source.ResponseDate);
        actual.Standard.Should().BeNull();
        actual.EmployerName.Should().BeNull();
    }

    [Test, AutoData]
    public void Then_ApplicationSubmissionDate_Is_The_Submitted_Date_When_Present(ApplicationItem source, DateTime submittedDate)
    {
        source.SubmittedDate = submittedDate;

        var actual = (CandidateApplication)source;

        actual.ApplicationSubmissionDate.Should().Be(submittedDate);
        actual.ApplicationSubmissionDate.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Test, AutoData]
    public void Then_ApplicationSubmissionDate_Falls_Back_To_The_Created_Date(ApplicationItem source)
    {
        source.SubmittedDate = null;

        var actual = (CandidateApplication)source;

        actual.ApplicationSubmissionDate.Should().Be(source.CreatedDate);
    }

    [TestCase("VAC1000000001", "VAC1000000001")]
    [TestCase("vac1000000001", "VAC1000000001")]
    [TestCase("1000000001", "VAC1000000001")]
    [TestCase(" 1000000001 ", "VAC1000000001")]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void Then_The_Vacancy_Reference_Is_Formatted_With_The_VAC_Prefix(string stored, string expected)
    {
        var application = new CandidateApplication { VacancyReference = stored };

        application.FormattedVacancyReference.Should().Be(expected);
    }

    [TestCase("UnSuccessful", "Unsuccessful", false)]
    [TestCase("Successful", "Successful", false)]
    [TestCase("Withdrawn", "Withdrawn", false)]
    [TestCase("Draft", "Draft", true)]
    [TestCase("draft", "draft", true)]
    public void Then_The_Status_Is_Shown_For_JUDE_And_Drafts_Are_Spotted(string status, string expectedDisplay, bool expectedDraft)
    {
        var application = new CandidateApplication { Status = status };

        application.DisplayStatus.Should().Be(expectedDisplay);
        application.IsDraft.Should().Be(expectedDraft);
    }

    [TestCase("\"UnSuccessful\"", "UnSuccessful")]
    [TestCase("4", "UnSuccessful")]
    [TestCase("0", "Draft")]
    [TestCase("3", "Successful")]
    [TestCase("null", null)]
    public void Then_The_Status_Is_Read_As_A_Name_Or_A_Number(string statusJson, string expected)
    {
        var item = JsonSerializer.Deserialize<ApplicationItem>($"{{\"status\":{statusJson}}}",
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        item.Status.Should().Be(expected);
    }

    [Test]
    public void Then_Null_Sources_Map_To_Null()
    {
        ((Candidate)(CandidateItem)null).Should().BeNull();
        ((Candidate)(GetCandidateResponse)null).Should().BeNull();
        ((Address)(AddressItem)null).Should().BeNull();
        ((CandidateApplication)(ApplicationItem)null).Should().BeNull();
    }
}
