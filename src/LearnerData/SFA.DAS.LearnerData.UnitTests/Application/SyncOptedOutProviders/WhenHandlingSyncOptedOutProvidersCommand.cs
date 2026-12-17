using AutoFixture;
using Microsoft.Extensions.Logging;
using SFA.DAS.Apim.Shared.Models;
using SFA.DAS.LearnerData.Application.SyncOptedOutProviders;
using SFA.DAS.LearnerData.Requests.EarningsInner;
using SFA.DAS.LearnerData.Requests.LearningInner;
using SFA.DAS.LearnerData.Responses.LearningInner;
using SFA.DAS.SharedOuterApi.Types.Configuration;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using System.Net;

namespace SFA.DAS.LearnerData.UnitTests.Application.SyncOptedOutProviders;

public class WhenHandlingSyncOptedOutProvidersCommand
{
    private Fixture _fixture;

#pragma warning disable CS8618
    private Mock<ILearningApiClient<LearningApiConfiguration>> _learningApiClient;
    private Mock<IEarningsApiClient<EarningsApiConfiguration>> _earningsApiClient;
    private SyncOptedOutProvidersCommandHandler _sut;
#pragma warning restore CS8618

    [SetUp]
    public void Setup()
    {
        _fixture = new Fixture();
        _learningApiClient = new Mock<ILearningApiClient<LearningApiConfiguration>>();
        _earningsApiClient = new Mock<IEarningsApiClient<EarningsApiConfiguration>>();
        _sut = new SyncOptedOutProvidersCommandHandler(
            Mock.Of<ILogger<SyncOptedOutProvidersCommandHandler>>(),
            _learningApiClient.Object,
            _earningsApiClient.Object);

        _learningApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<OptOutProviderApiPostRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.NoContent, ""));
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<OptOutLearningApiPostRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.OK, ""));
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<RecordProviderOptOutApiPostRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.OK, ""));
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<CompleteProviderOptOutApiPostRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.NoContent, ""));
    }

    private List<LearningForOptOutResponse> SetupProvider(long ukprn, int learningCount = 2)
    {
        var learnings = _fixture.CreateMany<LearningForOptOutResponse>(learningCount).ToList();
        _learningApiClient.Setup(x => x.Get<List<LearningForOptOutResponse>>(It.Is<GetLearningsForOptOutRequest>(r => r.GetUrl == $"{ukprn}/opt-out/learnings")))
            .ReturnsAsync(learnings);
        return learnings;
    }

    [Test]
    public async Task Then_Each_Opted_Out_Provider_Is_Opted_Out_In_Earnings_Then_Learning()
    {
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync([111, 222]);
        var learnings111 = SetupProvider(111);
        SetupProvider(222);

        var result = await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None);

        result.Should().BeEquivalentTo(new List<long> { 111, 222 });
        foreach (var learning in learnings111)
        {
            _earningsApiClient.Verify(x => x.PostWithResponseCode<object>(
                It.Is<OptOutLearningApiPostRequest>(r =>
                    r.PostUrl == $"learning/{learning.LearningKey}/opt-out" &&
                    ((OptOutLearningRequest)r.Data).Ukprn == 111 &&
                    ((OptOutLearningRequest)r.Data).LearnerKey == learning.LearnerKey &&
                    ((OptOutLearningRequest)r.Data).LearnerRef == learning.LearnerRef),
                It.IsAny<bool>()), Times.Once);
        }
        _learningApiClient.Verify(x => x.PostWithResponseCode<object>(It.Is<OptOutProviderApiPostRequest>(r => r.PostUrl == "111/opt-out"), It.IsAny<bool>()), Times.Once);
        _learningApiClient.Verify(x => x.PostWithResponseCode<object>(It.Is<OptOutProviderApiPostRequest>(r => r.PostUrl == "222/opt-out"), It.IsAny<bool>()), Times.Once);
    }

    [Test]
    public async Task Then_Nothing_Happens_When_No_Providers_Are_Opted_Out()
    {
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync([]);

        var result = await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None);

        result.Should().BeEmpty();
        _learningApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<OptOutProviderApiPostRequest>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public void Then_Learning_Is_Not_Updated_For_A_Provider_If_Earnings_Fails_But_Other_Providers_Still_Run()
    {
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync([111, 222]);
        var failing = SetupProvider(111, 1);
        SetupProvider(222);
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(
                It.Is<OptOutLearningApiPostRequest>(r => r.PostUrl == $"learning/{failing[0].LearningKey}/opt-out"), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(null, HttpStatusCode.InternalServerError, ""));

        Assert.ThrowsAsync<AggregateException>(async () => await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None));

        _learningApiClient.Verify(x => x.PostWithResponseCode<object>(It.Is<OptOutProviderApiPostRequest>(r => r.PostUrl == "111/opt-out"), It.IsAny<bool>()), Times.Never);
        _learningApiClient.Verify(x => x.PostWithResponseCode<object>(It.Is<OptOutProviderApiPostRequest>(r => r.PostUrl == "222/opt-out"), It.IsAny<bool>()), Times.Once);
    }

    [Test]
    public async Task Then_The_Opt_Out_Is_Recorded_First_And_Completed_Last()
    {
        var calls = new List<string>();
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync([111]);
        SetupProvider(111, 1);
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<RecordProviderOptOutApiPostRequest>(), It.IsAny<bool>()))
            .Callback(() => calls.Add("record")).ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.OK, ""));
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<OptOutLearningApiPostRequest>(), It.IsAny<bool>()))
            .Callback(() => calls.Add("learning")).ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.OK, ""));
        _learningApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<OptOutProviderApiPostRequest>(), It.IsAny<bool>()))
            .Callback(() => calls.Add("flip")).ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.NoContent, ""));
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.Is<CompleteProviderOptOutApiPostRequest>(r => r.PostUrl == "111/opt-out/complete"), It.IsAny<bool>()))
            .Callback(() => calls.Add("complete")).ReturnsAsync(new ApiResponse<object>(new object(), HttpStatusCode.NoContent, ""));

        await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None);

        calls.Should().Equal("record", "learning", "flip", "complete");
        _earningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.Is<RecordProviderOptOutApiPostRequest>(r => r.PostUrl == "111/opt-out"), It.IsAny<bool>()), Times.Once);
    }

    [Test]
    public void Then_The_Opt_Out_Is_Not_Completed_If_Learning_Fails()
    {
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync([111]);
        SetupProvider(111, 1);
        _learningApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<OptOutProviderApiPostRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(null, HttpStatusCode.InternalServerError, ""));

        Assert.ThrowsAsync<AggregateException>(async () => await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None));

        _earningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<CompleteProviderOptOutApiPostRequest>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public void Then_Learnings_Are_Not_Opted_Out_If_Recording_The_Opt_Out_Fails()
    {
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync([111]);
        SetupProvider(111);
        _earningsApiClient.Setup(x => x.PostWithResponseCode<object>(It.IsAny<RecordProviderOptOutApiPostRequest>(), It.IsAny<bool>()))
            .ReturnsAsync(new ApiResponse<object>(null, HttpStatusCode.InternalServerError, ""));

        Assert.ThrowsAsync<AggregateException>(async () => await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None));

        _earningsApiClient.Verify(x => x.PostWithResponseCode<object>(It.IsAny<OptOutLearningApiPostRequest>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public void Then_Throws_If_Earnings_Provider_List_Is_Null()
    {
        _earningsApiClient.Setup(x => x.Get<List<long>>(It.IsAny<GetOptedOutProvidersRequest>())).ReturnsAsync((List<long>?)null);

        Assert.ThrowsAsync<Exception>(async () => await _sut.Handle(new SyncOptedOutProvidersCommand(), CancellationToken.None));
    }
}
