using System;

namespace SFA.DAS.Recruit.Domain.Constants;

public static class EmailTemplate
{
    public static readonly Guid SuccessfulApplicationEmailTemplateId = new("b648c047-b2e3-4ebe-b9b4-a6cc59c2af94");
    public static readonly Guid UnsuccessfulApplicationEmailTemplateId = new("8387c857-b4f9-4cfb-8c44-df4c2560e446");
    public static readonly Guid ApplicationReviewSharedEmailTemplatedId = new("53058846-e369-4396-87b2-015c9d16360a");
    public static readonly Guid ApplicationSubmittedTemplateId = new("e07a6992-4d17-4167-b526-2ead6fe9ad4d");
}