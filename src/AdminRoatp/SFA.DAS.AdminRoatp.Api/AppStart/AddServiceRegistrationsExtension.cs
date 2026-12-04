using System.Diagnostics.CodeAnalysis;
using Refit;
using RestEase.HttpClientFactory;
using SFA.DAS.AdminRoatp.Application.Queries.GetOrganisations;
using SFA.DAS.AdminRoatp.Infrastructure;
using SFA.DAS.Api.Common.Infrastructure;
using SFA.DAS.Api.Common.Interfaces;
using SFA.DAS.SharedOuterApi.Types.Configuration;

using SFA.DAS.Apim.Shared.Infrastructure;
using SFA.DAS.SharedOuterApi.Types.Interfaces;
using SFA.DAS.Apim.Shared.Interfaces;

using SFA.DAS.SharedOuterApi.Types.Services;

namespace SFA.DAS.AdminRoatp.Api.AppStart;
[ExcludeFromCodeCoverage]
public static class AddServiceRegistrationsExtension
{
    public static IServiceCollection AddServiceRegistrations(this IServiceCollection services)
    {
        services.AddMediatR(c => c.RegisterServicesFromAssembly(typeof(GetOrganisationsQuery).Assembly));
        services.AddHttpClient();
        services.AddSingleton<IAzureClientCredentialHelper, AzureClientCredentialHelper>();
        services.AddTransient(typeof(IInternalApiClient<>), typeof(InternalApiClient<>));

        services.AddTransient<IRoatpServiceApiClient<RoatpConfiguration>, RoatpServiceApiClient>();
        services.AddTransient<IRoatpCourseManagementApiClient<RoatpV2ApiConfiguration>, RoatpCourseManagementApiClient>();
        services.AddTransient<IApplyApiClient<ApplyApiConfiguration>, ApplyApiClient>();

        return services;
    }

    public static IServiceCollection AddRoatpServiceApiClient(this IServiceCollection services, IConfiguration configuration)
    {
        var apiConfig = GetApiConfiguration(configuration, "RoatpApiConfiguration");

        services.AddRestEaseClient<IRoatpServiceRestApiClient>(apiConfig.Url)
            .AddHttpMessageHandler(() => new InnerApiAuthenticationHeaderHandler(new AzureClientCredentialHelper(configuration), apiConfig.Identifier));
        return services;
    }

    public static IServiceCollection AddRoatpCourseManagementApiClient(this IServiceCollection services, IConfiguration configuration)
    {
        InnerApiConfiguration apiConfig = GetApiConfiguration(configuration, "RoatpV2ApiConfiguration");
        string baseUrl = apiConfig.Url.EndsWith('/') ? apiConfig.Url : $"{apiConfig.Url}/";

        services.AddRefitClient<IRoatpCMApiRestClient>()
            .ConfigureHttpClient(client => client.BaseAddress = new Uri(baseUrl))
            .AddHttpMessageHandler(() => new InnerApiAuthenticationHeaderHandler(new AzureClientCredentialHelper(configuration), apiConfig.Identifier));

        return services;
    }

    private static InnerApiConfiguration GetApiConfiguration(IConfiguration configuration, string configurationName)
        => configuration.GetSection(configurationName).Get<InnerApiConfiguration>()!;
}
