using System;

namespace SFA.DAS.FindAnApprenticeship.Domain.Models;

public class EmailEnvironmentHelper(string environmentName)
{
    public string CandidateApplicationUrl { get; } = environmentName.Equals("PRD", StringComparison.CurrentCultureIgnoreCase) 
        ? "https://findapprenticeship.service.gov.uk/applications" : $"https://{environmentName.ToLower()}-findapprenticeship.apprenticeships.education.gov.uk/applications";
}