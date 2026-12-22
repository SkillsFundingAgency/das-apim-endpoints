using MediatR;
using SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;

namespace SFA.DAS.EmployerFinanceJobs.Commands.ProcessAwaitingPayment;

public sealed record ProcessAwaitingPaymentCommand(
    long AccountId,
    DateOnly PaymentDate,
    List<ApprenticeshipPaymentSummaryResponse> Summaries) : IRequest<ImportLearnersBatchResult>;
