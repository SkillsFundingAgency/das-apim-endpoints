using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SFA.DAS.Apim.Shared.Extensions;
using SFA.DAS.Recruit.Contracts.ApiRequests;
using SFA.DAS.Recruit.Contracts.ApiResponses;

namespace SFA.DAS.Recruit.Application.Report.Command.PostCreateReport;

public class PostCreateReportCommandHandler(
    IRecruitApiClient recruitApiClient) : IRequestHandler<PostCreateReportCommand>
{
    public async Task Handle(PostCreateReportCommand command, CancellationToken cancellationToken)
    {
        var response = await recruitApiClient.PostWithResponseCode<Contracts.ApiResponses.Report>(new PostReportsApiRequest(
            new PostReportRequest
            {
                Id = command.Id,
                CreatedBy = command.CreatedBy,
                FromDate = command.FromDate,
                ToDate = command.ToDate,
                Name = command.Name,
                OwnerType = command.OwnerType,
                Ukprn = command.Ukprn,
                UserId = command.UserId
            }));

        response.EnsureSuccessStatusCode();
    }
}