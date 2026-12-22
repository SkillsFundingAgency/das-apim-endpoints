using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using AutoFixture.NUnit3;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using SFA.DAS.Apim.Shared.Exceptions;
using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.MsaBrokerage.Services;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.InnerApi.Responses.Courses;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.MsaBrokerage.UnitTests.Services;

public class WhenGettingVacancyDetails
{
    [TestCase("VAC1000000001", "1000000001")]
    [TestCase("vac1000000001", "1000000001")]
    [TestCase(" 1000000001 ", "1000000001")]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void Then_References_Are_Normalised(string reference, string expected)
    {
        VacancyDetailsService.NormaliseReference(reference).Should().Be(expected);
    }

    [Test, MoqAutoData]
    public async Task Then_Live_Vacancies_Are_Used_And_Recruit_Is_Not_Called_When_All_Are_Found(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> recruitApiClient,
        [Frozen] Mock<ICourseService> courseService,
        VacancyDetailsService service)
    {
        // Arrange
        SetUpLiveVacancies(findApprenticeshipApiClient, new LiveVacancyItem
        {
            VacancyReference = "VAC1000000001", EmployerName = "Employer A", CourseId = 91
        });
        SetUpCourse(courseService, "91", "Software developer");

        // Act
        var actual = await service.GetVacancyDetails(["VAC1000000001"]);

        // Assert
        actual.Should().ContainKey("1000000001");
        actual["1000000001"].EmployerName.Should().Be("Employer A");
        actual["1000000001"].Standard.Should().Be("Software developer");

        findApprenticeshipApiClient.Verify(x => x.PostWithResponseCode<PostGetLiveVacanciesByReferenceResponse>(
            It.Is<PostGetLiveVacanciesByReferenceRequest>(r =>
                ((PostGetLiveVacanciesByReferenceRequestBody)r.Data).VacancyReferences.SequenceEqual(new[] { "VAC1000000001" })),
            It.IsAny<bool>()), Times.Once);
        recruitApiClient.Verify(x => x.PostWithResponseCode<List<ClosedVacancyItem>>(It.IsAny<IPostApiRequest>(), It.IsAny<bool>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_Vacancies_Not_Found_As_Live_Are_Looked_Up_As_Closed(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> recruitApiClient,
        [Frozen] Mock<ICourseService> courseService,
        VacancyDetailsService service)
    {
        // Arrange
        SetUpLiveVacancies(findApprenticeshipApiClient, new LiveVacancyItem
        {
            VacancyReference = "VAC1000000001", EmployerName = "Employer A", CourseId = 91
        });
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<ClosedVacancyItem>>(
                It.Is<PostGetClosedVacanciesByReferenceRequest>(r =>
                    ((PostGetClosedVacanciesByReferenceRequestBody)r.Data).VacancyReferences.SequenceEqual(new[] { 1000000002L })),
                It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<List<ClosedVacancyItem>>(
                [new ClosedVacancyItem { VacancyReference = 1000000002, EmployerName = "Employer B", ProgrammeId = "274" }],
                HttpStatusCode.OK, string.Empty));
        SetUpCourse(courseService, "91", "Software developer");
        SetUpCourse(courseService, "274", "Data technician");

        // Act
        var actual = await service.GetVacancyDetails(["VAC1000000001", "1000000002"]);

        // Assert
        actual.Should().HaveCount(2);
        actual["1000000002"].EmployerName.Should().Be("Employer B");
        actual["1000000002"].Standard.Should().Be("Data technician");
    }

    [Test, MoqAutoData]
    public async Task Then_The_Lars_Code_Is_Returned_When_The_Standard_Title_Is_Not_Found(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        [Frozen] Mock<ICourseService> courseService,
        VacancyDetailsService service)
    {
        // Arrange
        SetUpLiveVacancies(findApprenticeshipApiClient, new LiveVacancyItem
        {
            VacancyReference = "VAC1000000001", EmployerName = "Employer A", CourseId = 91
        });
        courseService
            .Setup(x => x.GetCourseLookupDetailsById("91"))
            .ReturnsAsync(new CourseLookupResult(CourseLookupStatus.NotFound, null));

        // Act
        var actual = await service.GetVacancyDetails(["VAC1000000001"]);

        // Assert
        actual["1000000001"].Standard.Should().Be("91");
    }

    [Test, MoqAutoData]
    public async Task Then_Each_Standard_Is_Only_Looked_Up_Once(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        [Frozen] Mock<ICourseService> courseService,
        VacancyDetailsService service)
    {
        // Arrange
        SetUpLiveVacancies(findApprenticeshipApiClient,
            new LiveVacancyItem { VacancyReference = "VAC1000000001", EmployerName = "Employer A", CourseId = 91 },
            new LiveVacancyItem { VacancyReference = "VAC1000000003", EmployerName = "Employer C", CourseId = 91 });
        SetUpCourse(courseService, "91", "Software developer");

        // Act
        await service.GetVacancyDetails(["VAC1000000001", "VAC1000000003", "VAC1000000001"]);

        // Assert
        courseService.Verify(x => x.GetCourseLookupDetailsById("91"), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_References_Are_Sent_In_Batches(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> recruitApiClient,
        VacancyDetailsService service)
    {
        // Arrange
        var references = Enumerable.Range(1, VacancyDetailsService.BatchSize + 1).Select(i => $"VAC{1000000000 + i}").ToList();
        SetUpLiveVacancies(findApprenticeshipApiClient);
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<ClosedVacancyItem>>(It.IsAny<IPostApiRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<List<ClosedVacancyItem>>([], HttpStatusCode.OK, string.Empty));

        // Act
        await service.GetVacancyDetails(references);

        // Assert
        findApprenticeshipApiClient.Verify(x => x.PostWithResponseCode<PostGetLiveVacanciesByReferenceResponse>(
            It.IsAny<IPostApiRequest>(), It.IsAny<bool>()), Times.Exactly(2));
        recruitApiClient.Verify(x => x.PostWithResponseCode<List<ClosedVacancyItem>>(
            It.IsAny<IPostApiRequest>(), It.IsAny<bool>()), Times.Exactly(2));
    }

    [Test, MoqAutoData]
    public async Task Then_An_Exception_Is_Thrown_If_The_Find_Apprenticeship_Api_Fails(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        VacancyDetailsService service)
    {
        // Arrange
        findApprenticeshipApiClient
            .Setup(x => x.PostWithResponseCode<PostGetLiveVacanciesByReferenceResponse>(It.IsAny<IPostApiRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<PostGetLiveVacanciesByReferenceResponse>(null, HttpStatusCode.InternalServerError, "error"));

        // Act
        Func<Task> act = async () => await service.GetVacancyDetails(["VAC1000000001"]);

        // Assert
        await act.Should().ThrowAsync<ApiResponseException>();
    }

    [Test, MoqAutoData]
    public async Task Then_No_Calls_Are_Made_When_There_Are_No_References(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        VacancyDetailsService service)
    {
        // Act
        var actual = await service.GetVacancyDetails([]);

        // Assert
        actual.Should().BeEmpty();
        findApprenticeshipApiClient.Verify(x => x.PostWithResponseCode<PostGetLiveVacanciesByReferenceResponse>(
            It.IsAny<IPostApiRequest>(), It.IsAny<bool>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_Applications_Are_Given_Employer_And_Standard(
        [Frozen] Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> findApprenticeshipApiClient,
        [Frozen] Mock<IRecruitApiClient<RecruitApiV2Configuration>> recruitApiClient,
        [Frozen] Mock<ICourseService> courseService,
        VacancyDetailsService service)
    {
        // Arrange
        SetUpLiveVacancies(findApprenticeshipApiClient, new LiveVacancyItem
        {
            VacancyReference = "VAC1000000001", EmployerName = "Employer A", CourseId = 91
        });
        recruitApiClient
            .Setup(x => x.PostWithResponseCode<List<ClosedVacancyItem>>(It.IsAny<IPostApiRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<List<ClosedVacancyItem>>([], HttpStatusCode.OK, string.Empty));
        SetUpCourse(courseService, "91", "Software developer");
        var found = new CandidateApplication { VacancyReference = "VAC1000000001" };
        var notFound = new CandidateApplication { VacancyReference = "VAC1000000009" };

        // Act
        await service.AddVacancyDetails([found, notFound]);

        // Assert
        found.EmployerName.Should().Be("Employer A");
        found.Standard.Should().Be("Software developer");
        notFound.EmployerName.Should().BeNull();
        notFound.Standard.Should().BeNull();
    }

    private static void SetUpLiveVacancies(
        Mock<IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration>> client,
        params LiveVacancyItem[] vacancies)
    {
        client
            .Setup(x => x.PostWithResponseCode<PostGetLiveVacanciesByReferenceResponse>(It.IsAny<IPostApiRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<PostGetLiveVacanciesByReferenceResponse>(
                new PostGetLiveVacanciesByReferenceResponse { ApprenticeshipVacancies = vacancies.ToList() },
                HttpStatusCode.OK, string.Empty));
    }

    private static void SetUpCourse(Mock<ICourseService> courseService, string larsCode, string title)
    {
        courseService
            .Setup(x => x.GetCourseLookupDetailsById(larsCode))
            .ReturnsAsync(new CourseLookupResult(CourseLookupStatus.Found,
                new CourseLookupDetailResponse { LarsCode = larsCode, Title = title }));
    }
}
