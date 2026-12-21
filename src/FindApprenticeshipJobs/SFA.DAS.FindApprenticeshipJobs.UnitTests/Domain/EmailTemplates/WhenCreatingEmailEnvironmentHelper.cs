using SFA.DAS.FindApprenticeshipJobs.Domain.EmailTemplates;

namespace SFA.DAS.FindApprenticeshipJobs.UnitTests.Domain.EmailTemplates;

public class WhenCreatingEmailEnvironmentHelper
{
    [Test]
    public void Then_When_Prod_Environment_Template_And_ApplicationUrl_Are_Set()
    {
        var actual = new EmailEnvironmentHelper("PRd");

        actual.CandidateApplicationUrl.Should().Be("https://findapprenticeship.service.gov.uk/applications");
        actual.VacancyUrl.Should().Be("https://findapprenticeship.service.gov.uk/vacancies");
        actual.SettingsUrl.Should().Be("https://findapprenticeship.service.gov.uk/settings");
    }
    [Test]
    public void Then_When_Non_Prod_Environment_Template_And_ApplicationUrl_Are_Set()
    {
        var actual = new EmailEnvironmentHelper("TEST");

        actual.CandidateApplicationUrl.Should().Be("https://test-findapprenticeship.apprenticeships.education.gov.uk/applications");
        actual.VacancyUrl.Should().Be("https://test-findapprenticeship.apprenticeships.education.gov.uk/vacancies");
        actual.SettingsUrl.Should().Be("https://test-findapprenticeship.apprenticeships.education.gov.uk/settings");
    }
}