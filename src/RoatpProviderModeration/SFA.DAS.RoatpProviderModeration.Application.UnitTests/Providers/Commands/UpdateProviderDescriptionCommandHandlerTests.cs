using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoFixture.NUnit4;
using Moq;
using NUnit.Framework;
using SFA.DAS.RoatpProviderModeration.Application.Infrastructure;
using SFA.DAS.RoatpProviderModeration.Application.InnerApi.Requests;
using SFA.DAS.RoatpProviderModeration.Application.Provider.Commands.UpdateProviderDescription;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.RoatpProviderModeration.Application.UnitTests.Providers.Commands;

[TestFixture]
public class UpdateProviderDescriptionCommandHandlerTests
{
    [Test, MoqAutoData]
    public async Task WhenUpdatingProviderDescription_ThenInvokesApiClient(
        [Frozen] Mock<IRoatpV2ApiClient> apiClientMock,
        UpdateProviderDescriptionCommandHandler sut,
        UpdateProviderDescriptionCommand command,
        CancellationToken cancellationToken)
    {
        apiClientMock.Setup(c => c.UpdateProviderDescription(
                command.Ukprn,
                It.IsAny<List<PatchOperation>>(),
                command.UserId,
                command.UserDisplayName,
                cancellationToken))
            .Returns(Task.CompletedTask);

        await sut.Handle(command, cancellationToken);

        apiClientMock.Verify(c => c.UpdateProviderDescription(
                command.Ukprn,
                It.Is<List<PatchOperation>>(operations =>
                    operations.Count == 1
                    && operations.Single().Path == "MarketingInfo"
                    && operations.Single().Op == "replace"
                    && operations.Single().Value.Equals(command.ProviderDescription)),
                command.UserId,
                command.UserDisplayName,
                cancellationToken),
            Times.Once);
    }
}
