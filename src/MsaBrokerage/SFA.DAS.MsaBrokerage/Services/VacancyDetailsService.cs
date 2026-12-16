using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.MsaBrokerage.InnerApi.Requests;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;
using SFA.DAS.MsaBrokerage.Models;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.MsaBrokerage.Services;

public class VacancyDetailsService(
    IFindApprenticeshipApiClient<FindApprenticeshipApiConfiguration> findApprenticeshipApiClient,
    IRecruitApiClient<RecruitApiV2Configuration> recruitApiClient,
    ICourseService courseService,
    ILogger<VacancyDetailsService> logger) : IVacancyDetailsService
{
    public const int BatchSize = 100;
    private const string VacancyPrefix = "VAC";

    public async Task<Dictionary<string, VacancyDetails>> GetVacancyDetails(IEnumerable<string> vacancyReferences)
    {
        var references = (vacancyReferences ?? [])
            .Select(NormaliseReference)
            .Where(reference => !string.IsNullOrEmpty(reference))
            .Distinct()
            .ToList();

        var found = new Dictionary<string, (string EmployerName, string LarsCode)>();

        foreach (var batch in references.Chunk(BatchSize))
        {
            await AddLiveVacancies(batch, found);

            var notFound = batch.Where(reference => !found.ContainsKey(reference)).ToList();
            if (notFound.Count > 0)
            {
                await AddClosedVacancies(notFound, found);
            }
        }

        var standards = await GetStandardTitles(found.Values.Select(value => value.LarsCode));

        return found.ToDictionary(
            item => item.Key,
            item => new VacancyDetails
            {
                EmployerName = item.Value.EmployerName,
                Standard = string.IsNullOrEmpty(item.Value.LarsCode)
                    ? null
                    : standards.GetValueOrDefault(item.Value.LarsCode, item.Value.LarsCode)
            });
    }

    public async Task AddVacancyDetails(IEnumerable<CandidateApplication> applications)
    {
        var list = (applications ?? []).Where(application => application != null).ToList();
        if (list.Count == 0) return;

        var details = await GetVacancyDetails(list.Select(application => application.VacancyReference));

        foreach (var application in list)
        {
            var reference = NormaliseReference(application.VacancyReference);
            if (reference != null && details.TryGetValue(reference, out var vacancy))
            {
                application.EmployerName = vacancy.EmployerName;
                application.Standard = vacancy.Standard;
            }
            else
            {
                logger.LogWarning("No vacancy details found for application {ApplicationId}", application.Id);
            }
        }
    }

    public static string NormaliseReference(string vacancyReference)
    {
        if (string.IsNullOrWhiteSpace(vacancyReference)) return null;

        var trimmed = vacancyReference.Trim();
        return trimmed.StartsWith(VacancyPrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed[VacancyPrefix.Length..]
            : trimmed;
    }

    private async Task AddLiveVacancies(IEnumerable<string> references, Dictionary<string, (string, string)> found)
    {
        var request = new PostGetLiveVacanciesByReferenceRequest(new PostGetLiveVacanciesByReferenceRequestBody
        {
            VacancyReferences = references.Select(reference => $"{VacancyPrefix}{reference}").ToList()
        });

        var response = await findApprenticeshipApiClient.PostWithResponseCode<PostGetLiveVacanciesByReferenceResponse>(request);

        if (response.StatusCode == HttpStatusCode.NotFound) return;
        response.EnsureSuccessStatusCode();

        foreach (var vacancy in response.Body?.ApprenticeshipVacancies ?? [])
        {
            var reference = NormaliseReference(vacancy.VacancyReference);
            if (reference == null) continue;

            found[reference] = (vacancy.EmployerName,
                vacancy.CourseId > 0 ? vacancy.CourseId.ToString(CultureInfo.InvariantCulture) : null);
        }
    }

    private async Task AddClosedVacancies(IEnumerable<string> references, Dictionary<string, (string, string)> found)
    {
        var numericReferences = references
            .Select(reference => long.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : (long?)null)
            .Where(value => value.HasValue)
            .Select(value => value.Value)
            .ToList();

        if (numericReferences.Count == 0) return;

        var request = new PostGetClosedVacanciesByReferenceRequest(new PostGetClosedVacanciesByReferenceRequestBody
        {
            VacancyReferences = numericReferences
        });

        var response = await recruitApiClient.PostWithResponseCode<List<ClosedVacancyItem>>(request);

        if (response.StatusCode == HttpStatusCode.NotFound) return;
        response.EnsureSuccessStatusCode();

        foreach (var vacancy in response.Body ?? [])
        {
            found[vacancy.VacancyReference.ToString(CultureInfo.InvariantCulture)] =
                (vacancy.EmployerName, string.IsNullOrWhiteSpace(vacancy.ProgrammeId) ? null : vacancy.ProgrammeId.Trim());
        }
    }

    private async Task<Dictionary<string, string>> GetStandardTitles(IEnumerable<string> larsCodes)
    {
        var lookups = larsCodes
            .Where(code => !string.IsNullOrEmpty(code))
            .Distinct()
            .Select(async larsCode => (LarsCode: larsCode, Result: await courseService.GetCourseLookupDetailsById(larsCode)))
            .ToList();

        var titles = new Dictionary<string, string>();

        foreach (var (larsCode, result) in await Task.WhenAll(lookups))
        {
            if (result?.Status == CourseLookupStatus.Found && !string.IsNullOrWhiteSpace(result.Course?.Title))
            {
                titles[larsCode] = result.Course.Title;
            }
            else
            {
                logger.LogWarning("Standard title not found for LARS code {LarsCode} ({Status}), returning the code instead", larsCode, result?.Status);
            }
        }

        return titles;
    }
}
