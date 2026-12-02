using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.BrowseByInterestsLocation
{
    public class BrowseByInterestsLocationQueryHandler(ILocationLookupService locationLookupService)
        : IRequestHandler<BrowseByInterestsLocationQuery, BrowseByInterestsLocationQueryResult>
    {
        public async Task<BrowseByInterestsLocationQueryResult> Handle(BrowseByInterestsLocationQuery request, CancellationToken cancellationToken)
        {
            var result = await locationLookupService.GetLocationInformation(request.LocationSearchTerm, 0, 0, false);

            return new BrowseByInterestsLocationQueryResult
            {
                LocationItem = result
            };
        }
    }
}