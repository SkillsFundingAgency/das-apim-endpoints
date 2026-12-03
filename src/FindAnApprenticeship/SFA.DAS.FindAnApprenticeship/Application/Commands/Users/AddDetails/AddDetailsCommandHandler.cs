using MediatR;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Infrastructure;
using System;
using System.Threading;
using System.Threading.Tasks;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Users.AddDetails
{
    public class AddDetailsCommandHandler(ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
        : IRequestHandler<AddDetailsCommand, Unit>
    {
        public async Task<Unit> Handle(AddDetailsCommand command, CancellationToken cancellationToken)
        {
            var putData = new PutCandidateApiRequestData
            {
                FirstName = command.FirstName,
                LastName = command.LastName,
                Email = command.Email
            };

            var putRequest = new PutCandidateApiRequest(command.CandidateId, putData);

            var response = await candidateApiClient.PutWithResponseCode<NullResponse>(putRequest);

            if ((int)response.StatusCode > 300)
            {
                throw new InvalidOperationException();
            }

            return Unit.Value;

        }

    }
}
