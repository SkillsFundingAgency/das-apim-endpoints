using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class GetCandidateDateOfBirthApiRequest(string govUkIdentifier) : IGetApiRequest
{
    public string GetUrl => $"api/candidates/{govUkIdentifier}";
}
