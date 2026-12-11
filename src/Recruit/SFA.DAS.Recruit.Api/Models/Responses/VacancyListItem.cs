using System;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.GraphQL;
using SFA.DAS.Recruit.GraphQL.RecruitInner.Mappers;
using SourceOrigin = SFA.DAS.Recruit.Contracts.ApiResponses.SourceOrigin;
using VacancyStatus = SFA.DAS.Recruit.Contracts.ApiResponses.VacancyStatus;
using ApprenticeshipTypes = SFA.DAS.Recruit.Contracts.ApiResponses.ApprenticeshipTypes;
using OwnerType = SFA.DAS.Recruit.Contracts.ApiResponses.OwnerType;
using ApplicationMethod = SFA.DAS.Recruit.Contracts.ApiResponses.ApplicationMethod;

namespace SFA.DAS.Recruit.Api.Models.Responses;

public record VacancyListItem(
    Guid Id,
    long? VacancyReference,
    string Title,
    string LegalEntityName,
    DateTime? ClosingDate,
    VacancyStatus Status,
    SourceOrigin? SourceOrigin,
    ApprenticeshipTypes? ApprenticeshipType,
    OwnerType? OwnerType,
    ApplicationMethod? ApplicationMethod,
    bool? HasSubmittedAdditionalQuestions,
    string TransferInfo,
    ApplicationReviewsStats Stats)
{
    public static VacancyListItem From(IGetPagedVacanciesList_PagedVacancies_Items source, ApplicationReviewsStats stats)
    {
        return new VacancyListItem(
            source.Id,
            source.VacancyReference,
            source.Title,
            source.LegalEntityName,
            source.ClosingDate?.UtcDateTime,
            source.Status.FromQueryType(),
            source.SourceOrigin.FromQueryType(),
            source.ApprenticeshipType.FromQueryType(),
            source.OwnerType.FromQueryType(),
            source.ApplicationMethod.FromQueryType(),
            source.HasSubmittedAdditionalQuestions,
            source.TransferInfo,
            stats
        );
    }
}