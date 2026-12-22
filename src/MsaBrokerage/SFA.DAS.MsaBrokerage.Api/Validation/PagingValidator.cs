using Microsoft.AspNetCore.Mvc.ModelBinding;
using SFA.DAS.MsaBrokerage.Configuration;

namespace SFA.DAS.MsaBrokerage.Api.Validation;

public static class PagingValidator
{
    public static int Validate(ModelStateDictionary modelState, MsaBrokerageConfiguration configuration, int page, int? pageSize)
    {
        var size = pageSize ?? configuration.DefaultPageSize;

        if (page < 1)
        {
            modelState.AddModelError(nameof(page), "page must be 1 or greater");
        }
        else if (page > int.MaxValue / configuration.MaxPageSize)
        {
            modelState.AddModelError(nameof(page), "page is too large");
        }

        if (size < 1 || size > configuration.MaxPageSize)
        {
            modelState.AddModelError(nameof(pageSize), $"pageSize must be between 1 and {configuration.MaxPageSize}");
        }

        return size;
    }
}
