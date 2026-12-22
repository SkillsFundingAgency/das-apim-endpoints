using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Requests;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Commands.Users.CandidatePreferences;
public class UpsertCandidatePreferencesCommandHandler(ICandidateApiClient<CandidateApiConfiguration> candidateApiClient)
    : IRequestHandler<UpsertCandidatePreferencesCommand, Unit>
{
    public async Task<Unit> Handle(UpsertCandidatePreferencesCommand request, CancellationToken cancellationToken)
    {
        var candidatePreferencesRequestData = new List<PutCandidatePreferencesRequestData.CandidatePreference>();
        candidatePreferencesRequestData = request.CandidatePreferences.Select(candidatePreference => candidatePreference.ContactMethodsAndStatus.Select(x => new PutCandidatePreferencesRequestData.CandidatePreference {PreferenceId = candidatePreference.PreferenceId, ContactMethod = x.ContactMethod, Status = x.Status}).ToList()).Aggregate(candidatePreferencesRequestData, (current, separatedCandidatePreferences) => current.Concat(separatedCandidatePreferences).ToList());

        var apiRequest = new PutCandidatePreferencesApiRequest(request.CandidateId, new PutCandidatePreferencesRequestData
        { CandidatePreferences = candidatePreferencesRequestData });

        await candidateApiClient.PutWithResponseCode<NullResponse>(apiRequest);
        return Unit.Value;
    }
}