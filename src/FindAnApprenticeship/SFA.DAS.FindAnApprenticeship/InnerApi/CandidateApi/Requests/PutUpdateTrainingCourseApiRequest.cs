using SFA.DAS.Apim.Shared.Interfaces;
using System;

namespace SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
public class PutUpdateTrainingCourseApiRequest(
    Guid applicationId,
    Guid candidateId,
    Guid id,
    PutUpdateTrainingCourseApiRequest.PutUpdateTrainingCourseApiRequestData data)
    : IPutApiRequest
{
    public string PutUrl => $"api/candidates/{candidateId}/applications/{applicationId}/trainingcourses/{id}";
    public object Data { get; set; } = data;

    public class PutUpdateTrainingCourseApiRequestData
    {
        public string CourseName { get; set; }
        public int YearAchieved { get; set; }
    }
}
