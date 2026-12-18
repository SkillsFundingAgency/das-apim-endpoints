using SFA.DAS.Apim.Shared.Interfaces;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Requests;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;
using SFA.DAS.FindAnApprenticeship.Interfaces;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;

namespace SFA.DAS.FindAnApprenticeship.Services;

public class TotalPositionsAvailableService(IRecruitApiClient recruitApiClient,
    IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration> findApprenticeshipApiClient,
    ICacheStorageService cacheStorageService) : ITotalPositionsAvailableService
{
    public async Task<long> GetTotalPositionsAvailable()
    {
        var cachedValue = await cacheStorageService.RetrieveFromCache<long?>(nameof(GetVacanciesTotalPositionsAvailableApiRequest));

        if (cachedValue.HasValue)
        {
            return cachedValue.Value;
        }

        var raaVacanciesCountTask = recruitApiClient.Get<TotalPositionsAvailableResponse>(new GetVacanciesTotalPositionsAvailableApiRequest());
        var externalVacanciesCountTask = findApprenticeshipApiClient.Get<GetApprenticeshipCountResponse>(
            new GetApprenticeshipCountRequest(null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                false,
                new List<VacancyDataSource>
                {
                    VacancyDataSource.Nhs,
                    VacancyDataSource.Csj,
                },
                null,
                null));

        await Task.WhenAll(raaVacanciesCountTask, externalVacanciesCountTask);
            
        var totalPositionsAvailable = raaVacanciesCountTask.Result.TotalPositionsAvailable + externalVacanciesCountTask.Result.TotalVacancies;

        await cacheStorageService.SaveToCache(nameof(GetVacanciesTotalPositionsAvailableApiRequest), totalPositionsAvailable,
            TimeSpan.FromHours(1));

        return totalPositionsAvailable;
    }
}