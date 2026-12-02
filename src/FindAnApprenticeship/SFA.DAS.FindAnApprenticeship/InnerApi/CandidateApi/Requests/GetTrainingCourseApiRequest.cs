using System;
using SFA.DAS.Apim.Shared.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class GetTrainingCourseApiRequest(Guid applicationId, Guid candidateId, Guid trainingCourseId)
    : IGetApiRequest
{
    public string GetUrl => $"api/candidates/{candidateId}/applications/{applicationId}/trainingcourses/{trainingCourseId}";
}
