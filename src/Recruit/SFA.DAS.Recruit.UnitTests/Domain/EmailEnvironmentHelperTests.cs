using System;
using SFA.DAS.Recruit.Domain;

namespace SFA.DAS.Recruit.UnitTests.Domain;

public class EmailEnvironmentHelperTests
{
    [Test]
    public void Then_The_TemplateIds_Are_Correctly_Set_For_Production()
    {
        var actual = new EmailEnvironmentHelper("PRd");
        var vacancyId = Guid.NewGuid();

        actual.CandidateApplicationUrl.Should().Be("https://findapprenticeship.service.gov.uk/applications");
        string.Format(actual.LiveVacancyUrl,"VAC1000001213").Should().Be("https://findapprenticeship.service.gov.uk/apprenticeship/VAC1000001213");
        string.Format(actual.NotificationsSettingsEmployerUrl,"ABC123").Should().Be("https://recruit.manage-apprenticeships.service.gov.uk/accounts/ABC123/notifications-manage/");
        string.Format(actual.NotificationsSettingsProviderUrl,"10000001").Should().Be("https://recruit.providers.apprenticeships.education.gov.uk/10000001/notifications-manage/");
        string.Format(actual.ReviewVacancyReviewInRecruitEmployerUrl,"ABC123", vacancyId).Should().Be($"https://recruit.manage-apprenticeships.service.gov.uk/accounts/ABC123/vacancies/{vacancyId}/check-answers/");
        string.Format(actual.ManageAdvertUrl,"ABC123", vacancyId).Should().Be($"https://recruit.manage-apprenticeships.service.gov.uk/accounts/ABC123/vacancies/{vacancyId}/manage/");
        string.Format(actual.ReviewVacancyReviewInRecruitProviderUrl,"10000001", vacancyId).Should().Be($"https://recruit.providers.apprenticeships.education.gov.uk/10000001/vacancies/{vacancyId}/check-your-answers/");
    }
    
    [Test]
    public void Then_The_TemplateIds_Are_Correctly_Set_For_Non_Production()
    {
        var actual = new EmailEnvironmentHelper("siT");
        var vacancyId = Guid.NewGuid();

        string.Format(actual.LiveVacancyUrl,"VAC1000001213").Should().Be("https://sit-findapprenticeship.apprenticeships.education.gov.uk/apprenticeship/VAC1000001213");
        actual.CandidateApplicationUrl.Should().Be("https://sit-findapprenticeship.apprenticeships.education.gov.uk/applications");
        string.Format(actual.NotificationsSettingsEmployerUrl,"ABC123").Should().Be("https://recruit.sit-eas.apprenticeships.education.gov.uk/accounts/ABC123/notifications-manage/");
        string.Format(actual.NotificationsSettingsProviderUrl,"10000001").Should().Be("https://recruit.sit-pas.apprenticeships.education.gov.uk/10000001/notifications-manage/");
        string.Format(actual.ReviewVacancyReviewInRecruitEmployerUrl,"ABC123", vacancyId).Should().Be($"https://recruit.sit-eas.apprenticeships.education.gov.uk/accounts/ABC123/vacancies/{vacancyId}/check-answers/");
        string.Format(actual.ManageAdvertUrl,"ABC123", vacancyId).Should().Be($"https://recruit.sit-eas.apprenticeships.education.gov.uk/accounts/ABC123/vacancies/{vacancyId}/manage/");
        string.Format(actual.ReviewVacancyReviewInRecruitProviderUrl,"10000001", vacancyId).Should().Be($"https://recruit.sit-pas.apprenticeships.education.gov.uk/10000001/vacancies/{vacancyId}/check-your-answers/");
    }
}