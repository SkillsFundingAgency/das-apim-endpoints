using System;
using System.Collections.Generic;
using SFA.DAS.SharedOuterApi.Types.Models.Messages;

namespace SFA.DAS.FindAnApprenticeship.Domain.EmailTemplates;

public class SubmitApplicationEmail : EmailTemplateArguments
{
    public SubmitApplicationEmail(Guid templateId, string recipientEmail, string firstName, string vacancy, string employer, string location, string applicationUrl)
    {
        TemplateId = templateId.ToString();
        RecipientAddress = recipientEmail;
        Tokens = new Dictionary<string, string>
        {
            {"firstName", firstName },
            {"vacancy", vacancy },
            {"employer", employer },
            {"location", location },
            {"yourApplicationsURL", applicationUrl }
        };
    }
}