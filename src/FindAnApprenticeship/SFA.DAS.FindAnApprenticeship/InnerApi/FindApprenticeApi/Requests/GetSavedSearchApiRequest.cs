using SFA.DAS.Apim.Shared.Interfaces;
using System;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Requests
{
    public record GetSavedSearchApiRequest (Guid SearchId) : IGetApiRequest
    {
        public string GetUrl => $"api/savedsearches/{SearchId}";
    }
}
