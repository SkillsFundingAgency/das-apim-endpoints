using SFA.DAS.EmployerFinanceJobs.Domain.Enums;
using SFA.DAS.EmployerFinanceJobs.InnerApi.Responses;

namespace SFA.DAS.EmployerFinanceJobs.Commands.ImportLearners;

public static class ImportLearnersRules
{
    public const int MaxDegreeOfParallelism = 5;

    public static readonly ApprenticeshipStatus[] ActiveStatuses =
    [
        ApprenticeshipStatus.Live,
        ApprenticeshipStatus.Completed,
        ApprenticeshipStatus.Paused,
        ApprenticeshipStatus.Stopped,
        ApprenticeshipStatus.WaitingToStart,
        // ApprenticeshipStatus.Unknown --Ignored as this is not a valid status for an apprenticeship and will be filtered out by the API
    ];

    public static DateTime? GetLastUpdatedFilter(DateTime? lastSuccessfulImportDate) =>
        lastSuccessfulImportDate is null || lastSuccessfulImportDate.Value <= DateTime.MinValue.AddDays(1)
            ? null
            : lastSuccessfulImportDate.Value.AddDays(-1);

    public static DateOnly? GetLatestPeriodEndPaymentDate(List<GetPeriodEndResponse>? periodEnds)
    {
        var latestPeriodEnd = (periodEnds ?? [])
            .Where(p => p.CalendarPeriodYear is >= 1 and <= 9999 && p.CalendarPeriodMonth is >= 1 and <= 12)
            .OrderByDescending(p => p.CalendarPeriodYear)
            .ThenByDescending(p => p.CalendarPeriodMonth)
            .FirstOrDefault();

        // Payments land in the account the month after their collection period
        return latestPeriodEnd is null
            ? null
            : new DateOnly(latestPeriodEnd.CalendarPeriodYear, latestPeriodEnd.CalendarPeriodMonth, 1).AddMonths(1);
    }

    public static PaymentDetails GetPaymentDetails(
        List<GetApprenticeshipPaymentByAccountIdResponse>? apprenticeshipPayments,
        DateOnly startDate,
        DateOnly endDate,
        decimal totalCost,
        DateOnly? periodEndPaymentDate)
    {
        // No payments yet is a future committed cost, so the payment fields are left null.
        // Fully funded SFA payments only apply to non-levy accounts, so they never count towards the cost
        var payments = (apprenticeshipPayments ?? [])
            .Where(p => p.FundingSource != FundingSource.FullyFundedSfa)
            .ToList();

        var totalPaid = payments.Sum(p => p.Amount);

        var lastPayment = payments
            .OrderByDescending(p => p.CollectionPeriodYear)
            .ThenByDescending(p => p.CollectionPeriodMonth)
            .ThenByDescending(p => p.LastUpdatedDate)
            .FirstOrDefault();

        var lastPaymentDate = lastPayment is null ? null : GetPaymentDate(lastPayment);

        // A period end that should have paid the apprenticeship but did not is recorded as a zero payment for that month,
        // so the projection moves the missed amount onto the remaining months
        if (periodEndPaymentDate is { } dueDate
            && totalPaid < totalCost
            && IsInPaymentSchedule(startDate, endDate, dueDate)
            && (lastPayment is null || lastPaymentDate < dueDate))
        {
            return new PaymentDetails(totalPaid, 0, dueDate);
        }

        if (lastPayment is null)
            return new PaymentDetails(totalPaid, null, null);

        // A period can hold more than one payment (e.g. on-programme and completion), so the last payment is the sum of them
        var lastPaymentAmount = payments
            .Where(p => p.CollectionPeriodYear == lastPayment.CollectionPeriodYear
                        && p.CollectionPeriodMonth == lastPayment.CollectionPeriodMonth)
            .Sum(p => p.Amount);

        return new PaymentDetails(totalPaid, lastPaymentAmount, lastPaymentDate);
    }

    // Matches the projection, which schedules payments from the month after the start date to the month after the end date
    private static bool IsInPaymentSchedule(DateOnly startDate, DateOnly endDate, DateOnly paymentDate) =>
        paymentDate >= ToMonth(startDate).AddMonths(1) && paymentDate <= ToMonth(endDate).AddMonths(1);

    private static DateOnly ToMonth(DateOnly date) => new(date.Year, date.Month, 1);

    private static DateOnly? GetPaymentDate(GetApprenticeshipPaymentByAccountIdResponse apprenticeshipPayment)
    {
        var year = apprenticeshipPayment.CollectionPeriodYear;
        var month = apprenticeshipPayment.CollectionPeriodMonth;

        if (year is < 1 or > 9999 || month is < 1 or > 12)
            return null;

        // Payments land in the account the month after their collection period
        return new DateOnly(year, month, 1).AddMonths(1);
    }
}

public sealed record PaymentDetails(decimal TotalPaid, decimal? LastPaymentAmount, DateOnly? LastPaymentDate);
