using System.Collections.Generic;
using ApprenticeshipTypes = SFA.DAS.Recruit.Contracts.ApiResponses.ApprenticeshipTypes;

namespace SFA.DAS.FindAnApprenticeship.Api.Models.SavedSearches;

public record PostSaveSearchApiRequest(
    bool DisabilityConfident,
    bool? ExcludeNational,
    int? Distance,
    string? Location,
    string? SearchTerm,
    List<int>? SelectedLevelIds,
    List<int>? SelectedRouteIds,
    string UnSubscribeToken,
    List<ApprenticeshipTypes>? ApprenticeshipTypes);