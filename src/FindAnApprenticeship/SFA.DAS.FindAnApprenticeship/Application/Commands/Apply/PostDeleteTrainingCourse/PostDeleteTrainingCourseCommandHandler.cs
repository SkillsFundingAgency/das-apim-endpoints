using MediatR;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System.Threading;
using System.Threading.Tasks;


namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Apply.PostDeleteTrainingCourse
{
    public class PostDeleteTrainingCourseCommandHandler(
        ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
        : IRequestHandler<PostDeleteTrainingCourseCommand, Unit>
    {
        public async Task<Unit> Handle(PostDeleteTrainingCourseCommand command, CancellationToken cancellationToken)
        {
            var request = new DeleteTrainingCourseRequest(command.ApplicationId, command.CandidateId, command.TrainingCourseId);

            await candidateApiClient.Delete(request);
            return Unit.Value;
        }
    }

}
