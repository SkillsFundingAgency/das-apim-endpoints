using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.SharedOuterApi.Types.Interfaces;

namespace SFA.DAS.FindAnApprenticeship.Application.Queries.BrowseByInterests
{
    public class BrowseByInterestsQueryHandler(ICourseService courseService)
        : IRequestHandler<BrowseByInterestsQuery, BrowseByInterestsResult>
    {
        public async Task<BrowseByInterestsResult> Handle(BrowseByInterestsQuery request, CancellationToken cancellationToken)
        {
            var result = await courseService.GetRoutes();

            return new BrowseByInterestsResult
            {
                Routes = result.Routes.ToList()
            };
        }

    }
}