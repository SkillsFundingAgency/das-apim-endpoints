using System;
using System.Collections.Generic;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class PutCandidatePreferencesApiRequest(Guid candidateId, PutCandidatePreferencesRequestData data)
    : IPutApiRequest
{
    public object Data { get; set; } = data;

    public string PutUrl => $"api/candidates/{candidateId}/NotificationPreferences/";
}

public class PutCandidatePreferencesRequestData
{
    public List<CandidatePreference> CandidatePreferences { get; set; }

    public class CandidatePreference
    {
        public Guid PreferenceId { get; set; }
        public string ContactMethod { get; set; }
        public bool Status { get; set; }
    }
}
