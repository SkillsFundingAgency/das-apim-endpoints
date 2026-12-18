using System;
using System.Collections.Generic;

namespace SFA.DAS.Recruit.GraphQL.RecruitInner.Mappers;

public static class GqlTypeExtensions
{
    public static Contracts.ApiResponses.VacancyStatus FromQueryType(this VacancyStatus status)
    {
        return status switch
        {
            VacancyStatus.Draft => Contracts.ApiResponses.VacancyStatus.Draft,
            VacancyStatus.Review => Contracts.ApiResponses.VacancyStatus.Review,
            VacancyStatus.Rejected => Contracts.ApiResponses.VacancyStatus.Rejected,
            VacancyStatus.Submitted => Contracts.ApiResponses.VacancyStatus.Submitted,
            VacancyStatus.Referred => Contracts.ApiResponses.VacancyStatus.Referred,
            VacancyStatus.Live => Contracts.ApiResponses.VacancyStatus.Live,
            VacancyStatus.Closed => Contracts.ApiResponses.VacancyStatus.Closed,
            VacancyStatus.Approved => Contracts.ApiResponses.VacancyStatus.Approved,
            VacancyStatus.Archived => Contracts.ApiResponses.VacancyStatus.Archived,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }

    public static Contracts.ApiResponses.OwnerType? FromQueryType(this OwnerType? ownerType)
    {
        if (ownerType is null)
        {
            return null;
        }
        
        return ownerType switch
        {
            OwnerType.Employer => Contracts.ApiResponses.OwnerType.Employer,
            OwnerType.Provider => Contracts.ApiResponses.OwnerType.Provider,
            OwnerType.External => Contracts.ApiResponses.OwnerType.External,
            OwnerType.Unknown => Contracts.ApiResponses.OwnerType.Unknown,
            _ => throw new ArgumentOutOfRangeException(nameof(ownerType), ownerType, null)
        };
    }
    
    public static Contracts.ApiResponses.SourceOrigin? FromQueryType(this SourceOrigin? sourceOrigin)
    {
        return sourceOrigin switch
        {
            SourceOrigin.Api => Contracts.ApiResponses.SourceOrigin.Api,
            SourceOrigin.EmployerWeb => Contracts.ApiResponses.SourceOrigin.EmployerWeb,
            SourceOrigin.ProviderWeb => Contracts.ApiResponses.SourceOrigin.ProviderWeb,
            SourceOrigin.WebComplaint => Contracts.ApiResponses.SourceOrigin.WebComplaint,
            null => null,
            _ => throw new ArgumentOutOfRangeException(nameof(sourceOrigin), sourceOrigin, null)
        };
    }
    
    public static Contracts.ApiResponses.ApprenticeshipTypes? FromQueryType(this ApprenticeshipTypes? sourceOrigin)
    {
        return sourceOrigin switch
        {
            ApprenticeshipTypes.Standard => Contracts.ApiResponses.ApprenticeshipTypes.Standard,
            ApprenticeshipTypes.Foundation => Contracts.ApiResponses.ApprenticeshipTypes.Foundation,
            null => null,
            _ => throw new ArgumentOutOfRangeException(nameof(sourceOrigin), sourceOrigin, null)
        };
    }
    
    public static Contracts.ApiResponses.ApplicationMethod? FromQueryType(this ApplicationMethod? sourceOrigin)
    {
        return sourceOrigin switch
        {
            ApplicationMethod.ThroughFindAnApprenticeship => Contracts.ApiResponses.ApplicationMethod.ThroughFindAnApprenticeship, 
            ApplicationMethod.ThroughExternalApplicationSite => Contracts.ApiResponses.ApplicationMethod.ThroughExternalApplicationSite, 
            ApplicationMethod.ThroughFindATraineeship => Contracts.ApiResponses.ApplicationMethod.ThroughFindATraineeship, 
            ApplicationMethod.Unspecified => Contracts.ApiResponses.ApplicationMethod.Unspecified, 
            null => null,
            _ => throw new ArgumentOutOfRangeException(nameof(sourceOrigin), sourceOrigin, null)
        };
    }

    public static bool TryMapToGqlStatuses(
        Contracts.ApiResponses.VacancyStatus status,
        out VacancyStatus[] gqlStatuses)
        => Map.TryGetValue(status, out gqlStatuses);

    private static readonly IReadOnlyDictionary<Contracts.ApiResponses.VacancyStatus, VacancyStatus[]>
        Map = new Dictionary<Contracts.ApiResponses.VacancyStatus, VacancyStatus[]>
        {
            [Contracts.ApiResponses.VacancyStatus.Draft] = [VacancyStatus.Draft],
            [Contracts.ApiResponses.VacancyStatus.Review] = [VacancyStatus.Review],
            [Contracts.ApiResponses.VacancyStatus.Submitted] = [VacancyStatus.Submitted],
            [Contracts.ApiResponses.VacancyStatus.Approved] = [VacancyStatus.Approved],
            [Contracts.ApiResponses.VacancyStatus.Closed] = [VacancyStatus.Closed],
            [Contracts.ApiResponses.VacancyStatus.Live] = [VacancyStatus.Live],
            [Contracts.ApiResponses.VacancyStatus.Referred] = [VacancyStatus.Referred, VacancyStatus.Rejected],
            [Contracts.ApiResponses.VacancyStatus.Rejected] = [VacancyStatus.Referred, VacancyStatus.Rejected],
            [Contracts.ApiResponses.VacancyStatus.Archived] = [VacancyStatus.Archived],
        };
}