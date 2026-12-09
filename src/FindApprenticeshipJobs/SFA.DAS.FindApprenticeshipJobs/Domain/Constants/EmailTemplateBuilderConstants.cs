namespace SFA.DAS.FindApprenticeshipJobs.Domain.Constants
{
    public static class EmailTemplateBuilderConstants
    {
        public const string RecruitingNationally = "Recruiting nationally";
    }

    public static class EmailTemplate
    {
        public static readonly Guid ApplicationReminderEmailTemplateId = new("a0248572-0d33-46a3-8bb8-560a95cc6e69");
        public static readonly Guid SavedSearchEmailNotificationTemplateId = new("668d5683-1252-43ac-ba57-8023a97813a3");
    }
}