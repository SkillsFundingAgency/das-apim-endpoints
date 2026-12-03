using System.Threading.Tasks;

namespace SFA.DAS.FindAnApprenticeship.Interfaces;

public interface ITotalPositionsAvailableService
{
    Task<long> GetTotalPositionsAvailable();
}