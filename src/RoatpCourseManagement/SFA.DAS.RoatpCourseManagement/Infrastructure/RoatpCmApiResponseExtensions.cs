using System.Diagnostics.CodeAnalysis;
using System.Net;
using Refit;
using SFA.DAS.Apim.Shared.Exceptions;

namespace SFA.DAS.RoatpCourseManagement.Infrastructure;

[ExcludeFromCodeCoverage]
public static class RoatpCmApiResponseExtensions
{
    public static void EnsureSuccessStatusCode(this IApiResponse response)
    {
        try
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            string errorContent = response.ReasonPhrase ?? response.StatusCode?.ToString() ?? string.Empty;
            if (response.HasResponseError(out ApiException apiException) && !string.IsNullOrEmpty(apiException.Content))
            {
                errorContent = apiException.Content;
            }

            throw new ApiResponseException(response.StatusCode ?? HttpStatusCode.InternalServerError, errorContent);
        }
        finally
        {
            (response as System.IDisposable)?.Dispose();
        }
    }
}
