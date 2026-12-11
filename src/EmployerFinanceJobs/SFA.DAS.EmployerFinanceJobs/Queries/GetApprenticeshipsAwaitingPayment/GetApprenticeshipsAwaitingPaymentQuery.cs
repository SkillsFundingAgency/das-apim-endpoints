using MediatR;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;

namespace SFA.DAS.EmployerFinanceJobs.Queries.GetApprenticeshipsAwaitingPayment;

public sealed record GetApprenticeshipsAwaitingPaymentQuery(long AccountId, DateOnly PaymentDate)
    : IRequest<List<ApprenticeshipPaymentSummaryResponse>>;
