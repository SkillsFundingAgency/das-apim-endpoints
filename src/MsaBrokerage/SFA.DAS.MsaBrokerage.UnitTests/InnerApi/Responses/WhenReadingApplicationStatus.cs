using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.MsaBrokerage.InnerApi.Responses;

namespace SFA.DAS.MsaBrokerage.UnitTests.InnerApi.Responses;

public class WhenReadingApplicationStatus
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [TestCase("\"UnSuccessful\"", "UnSuccessful")]
    [TestCase("\"Successful\"", "Successful")]
    [TestCase("0", "Draft")]
    [TestCase("1", "Submitted")]
    [TestCase("2", "Withdrawn")]
    [TestCase("3", "Successful")]
    [TestCase("4", "UnSuccessful")]
    [TestCase("5", "Expired")]
    [TestCase("6", null)]
    [TestCase("-1", null)]
    [TestCase("true", null)]
    public void Then_The_Status_Is_Read_As_A_Name(string status, string expected)
    {
        var actual = JsonSerializer.Deserialize<ApplicationItem>($"{{\"status\":{status}}}", Options);

        actual.Status.Should().Be(expected);
    }

    [Test]
    public void Then_The_Status_Is_Written_As_A_Name()
    {
        var json = JsonSerializer.Serialize(new ApplicationItem { Status = "UnSuccessful" }, Options);

        json.Should().Contain("\"status\":\"UnSuccessful\"");
    }
}
