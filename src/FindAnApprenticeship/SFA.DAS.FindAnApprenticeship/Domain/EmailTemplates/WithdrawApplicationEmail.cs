using System;
using System.Collections.Generic;
using SFA.DAS.SharedOuterApi.Types.Models.Messages;

namespace SFA.DAS.FindAnApprenticeship.Domain.EmailTemplates;

public class WithdrawApplicationEmail : EmailTemplateArguments
{
    public WithdrawApplicationEmail(Guid templateId, string recipientEmail, string firstName, string vacancy, string employer, string location)
    {
        TemplateId = templateId.ToString();
        RecipientAddress = recipientEmail;
        Tokens = new Dictionary<string, string>
        {
            {"firstName", firstName },
            {"vacancy", vacancy },
            {"employer", employer },
            {"location", location }
        };
    }
}