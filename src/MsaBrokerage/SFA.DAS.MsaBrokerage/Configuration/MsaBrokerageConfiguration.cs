using System.Diagnostics.CodeAnalysis;

namespace SFA.DAS.MsaBrokerage.Configuration;

[ExcludeFromCodeCoverage]
public class MsaBrokerageConfiguration
{
    public const int DefaultPageSizeValue = 50;
    public const int MaxPageSizeValue = 100;

    public int DefaultPageSize { get; set; } = DefaultPageSizeValue;

    public int MaxPageSize { get; set; } = MaxPageSizeValue;

    public string ApiBaseUrl { get; set; }

    public string ApimEndpointsRedisConnectionString { get; set; }
}
