using SFA.DAS.FindAnApprenticeship.Application.Queries.BrowseByInterestsLocation;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.SharedOuterApi.Types.Models;

namespace SFA.DAS.FindAnApprenticeship.UnitTests.Application.Queries
{
    public class WhenHandlingBrowseByInterestsLocationQuery
    {
        [Test, MoqAutoData]
        public async Task Then_The_Service_Is_Called_And_Location_Returned(
            BrowseByInterestsLocationQuery query,
            LocationItem locationServiceResponse,
            [Frozen] Mock<ILocationLookupService> locationService,
            BrowseByInterestsLocationQueryHandler handler)
        {
            locationService.Setup(x => x.GetLocationInformation(query.LocationSearchTerm, 0, 0, false))
                .ReturnsAsync(locationServiceResponse);
            
            var actual = await handler.Handle(query, CancellationToken.None);

            actual.LocationItem.Should().BeEquivalentTo(locationServiceResponse);
        }

        [Test, MoqAutoData]
        public async Task Then_If_No_Match_Null_Returned(
            BrowseByInterestsLocationQuery query,
            [Frozen] Mock<ILocationLookupService> locationService,
            BrowseByInterestsLocationQueryHandler handler)
        {
            locationService.Setup(x => x.GetLocationInformation(query.LocationSearchTerm, 0, 0, false))
                .ReturnsAsync((LocationItem)null);
            
            var actual = await handler.Handle(query, CancellationToken.None);

            actual.LocationItem.Should().BeNull();
        }
    }
}