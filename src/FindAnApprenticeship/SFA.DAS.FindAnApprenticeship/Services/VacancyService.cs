using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Extensions;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SFA.DAS.FindAnApprenticeship.Extensions;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Requests;
using Address = SFA.DAS.SharedOuterApi.Types.Models.Address;
using AvailableWhere = SFA.DAS.Recruit.Contracts.ApiResponses.AvailableWhere;
using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;
using SFA.DAS.FindAnApprenticeship.Interfaces;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;

namespace SFA.DAS.FindAnApprenticeship.Services
{
    public class VacancyService(IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration> findApprenticeshipApiClient,
        IRecruitApiClient recruitApiClient) : IVacancyService
    {
        public async Task<IVacancy> GetVacancy(string vacancyReference)
        {
            return await findApprenticeshipApiClient.Get<GetApprenticeshipVacancyItemResponse>(new GetVacancyRequest(vacancyReference));
        }

        public async Task<IVacancy> GetClosedVacancy(string vacancyReference)
        {
            var response = await recruitApiClient.Get<Vacancy>(new GetVacanciesByVacancyReferenceClosedApiRequest(vacancyReference.ConvertVacancyReferenceToLong()));
            return response is null ? null : AnonymizeClosedVacancy(response.ToVacancy());
        }

        public async Task<List<IVacancy>> GetVacancies(List<string> vacancyReferences)
        {
            var vacanciesRequest = new PostGetVacanciesByReferenceApiRequest(new PostGetVacanciesByReferenceApiRequestBody
            {
                VacancyReferences = [.. vacancyReferences.Select(x => $"VAC{x}")]
            });

            var vacancies = await findApprenticeshipApiClient.PostWithResponseCode<PostGetVacanciesByReferenceApiResponse>(vacanciesRequest);

            if (vacancies?.Body?.ApprenticeshipVacancies == null) return [];
            
            var result = vacancies.Body.ApprenticeshipVacancies.Select(IVacancy (x) => x).ToList();

            var notFoundVacancies = vacancyReferences.Where(x => result.All(y => y.VacancyReference != $"VAC{x}")).ToList();

            if (notFoundVacancies.Count == 0) return result;
            
            var recruitRequest = new PostVacanciesClosedApiRequest(
                new PostClosedVacanciesRequest
                {
                    VacancyReferences = [.. notFoundVacancies.Select(x => Convert.ToInt64(x))]
                });

            var recruitResponse =
                await recruitApiClient.PostWithResponseCode<List<Vacancy>>(recruitRequest);

            result.AddRange(recruitResponse.Body.Select(x => AnonymizeClosedVacancy(x.ToVacancy())));

            return result;
        }

        private static IVacancy AnonymizeClosedVacancy(GetClosedVacancyResponse response)
        {
            if (response is not { IsAnonymous: true }) return response;

            switch (response.EmployerLocationOption)
            {
                case AvailableWhere.OneLocation:
                case AvailableWhere.MultipleLocations:
                    response.EmployerLocations?.ForEach(x => x.Anonymise());
                    break;
                case AvailableWhere.AcrossEngland:
                    break;
                default:
                    response.EmployerLocation.Anonymise();
                    break;
            }

            return response;
        }

        public string GetVacancyWorkLocation(IVacancy vacancy, bool cityNamesOnly = false)
        {
            switch (vacancy.EmployerLocationOption)
            {
                case AvailableWhere.AcrossEngland:
                    return "Recruiting nationally";
                case AvailableWhere.MultipleLocations:
                {
                    var addresses = new List<Address> { vacancy.Address };
                    if (vacancy.OtherAddresses != null) addresses.AddRange(vacancy.OtherAddresses);
                    return cityNamesOnly 
                        ? EmailTemplateAddressExtension.GetEmploymentLocationCityNames(addresses)
                        : EmailTemplateAddressExtension.GetEmploymentLocations(addresses);
                }
                case null:
                case AvailableWhere.OneLocation:
                default:
                    return EmailTemplateAddressExtension.GetOneLocationCityName(vacancy.Address);
            }
        }
    }
}