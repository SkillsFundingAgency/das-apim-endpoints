using System.Net;
using FluentAssertions;
using TechTalk.SpecFlow;
using SFA.DAS.LearnerData.Api.AcceptanceTests.Bindings;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;

namespace SFA.DAS.LearnerData.Api.AcceptanceTests.Steps;

[Binding]
public class HealthCheckSteps(TestContext context)
{
    private HttpResponseMessage _response;

    [Given(@"the Earnings Inner Api status is (.*)")]
    public void GivenTheEmployerIncentivesInnerApiIs(HttpStatusCode status)
    {
        context.EarningsApi.MockServer
            .Given(
                Request.Create().WithPath($"/ping")
                    .UsingGet())
            .RespondWith(
                Response.Create()
                    .WithStatusCode(status)
            );
    }


    [Given(@"the Apprenticeships Inner Api status is (.*)")]
    public void GivenTheApprenticeshipsInnerApiIs(HttpStatusCode status)
    {
        context.ApprenticeshipsApi.MockServer
            .Given(
                Request.Create().WithPath($"/ping")
                    .UsingGet())
            .RespondWith(
                Response.Create()
                    .WithStatusCode(status)
            );
    }


    [Given(@"the Collection Calendar Api status is (.*)")]
    public void GivenTheCollectionCalendarApiIs(HttpStatusCode status)
    {
        context.CollectionCalendarApi.MockServer
            .Given(
                Request.Create().WithPath($"/ping")
                    .UsingGet())
            .RespondWith(
                Response.Create()
                    .WithStatusCode(status)
            );
    }


    [Given(@"the Courses Api status is (.*)")]
    public void GivenTheCoursesApiIs(HttpStatusCode status)
    {
        context.CoursesApi.MockServer
            .Given(
                Request.Create().WithPath($"/ping")
                    .UsingGet())
            .RespondWith(
                Response.Create()
                    .WithStatusCode(status)
            );
    }

    [Given(@"the SLD Data Api status is (.*)")]
    public void GivenTheSldDataApiIs(HttpStatusCode status)
    {
        var response = Response.Create().WithStatusCode(status);
        if (status == HttpStatusCode.OK)
        {
            response = response.WithBodyAsJson(InnerApis.DefaultEnglishAndMathsValue);
        }

        context.SldDataApi.MockServer
            .Given(
                Request.Create().WithPath("/api/v1.0/lars/get-em-value/60346498/2025-05-01")
                    .UsingGet())
            .RespondWith(response);
    }

    [When(@"I request the service status")]
    public async Task WhenIRequestServiceStatus()
    {
        _response = await context.OuterApiClient.GetAsync($"/health");
    }

    [Then(@"the result should be (.*)")]
    public void ThenTheResultShouldBe(string status)
    {
        if (status == "Healthy")
        {
            _response.IsSuccessStatusCode.Should().BeTrue();
        }
        else
        {
            _response.IsSuccessStatusCode.Should().BeFalse();
        }
    }
}
