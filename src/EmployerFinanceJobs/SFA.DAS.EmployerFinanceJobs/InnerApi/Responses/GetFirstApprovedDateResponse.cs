namespace SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;

public sealed record GetFirstApprovedDateResponse
{
    public DateTime? FirstApprovedOn { get; set; }
}
