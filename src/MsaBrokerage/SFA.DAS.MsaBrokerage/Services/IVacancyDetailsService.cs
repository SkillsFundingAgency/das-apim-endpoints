using System.Collections.Generic;
using System.Threading.Tasks;
using SFA.DAS.MsaBrokerage.Models;

namespace SFA.DAS.MsaBrokerage.Services;

public interface IVacancyDetailsService
{
    Task<Dictionary<string, VacancyDetails>> GetVacancyDetails(IEnumerable<string> vacancyReferences);

    Task AddVacancyDetails(IEnumerable<CandidateApplication> applications);
}
