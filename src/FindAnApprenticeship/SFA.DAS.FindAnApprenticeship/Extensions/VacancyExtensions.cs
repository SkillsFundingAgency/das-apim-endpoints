using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using System;
using System.Globalization;
using System.Linq;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using SFA.DAS.FindAnApprenticeship.InnerApi.FindApprenticeApi.Responses;
using Address = SFA.DAS.SharedOuterApi.Types.Models.Address;

namespace SFA.DAS.FindAnApprenticeship.Extensions;

public static class VacancyExtensions
{
    public static GetClosedVacancyResponse ToVacancy(this Vacancy vacancy)
    {
        var primaryLocation = vacancy.EmployerLocations?.FirstOrDefault();

        return new GetClosedVacancyResponse
        {
            VacancyReferenceNumeric = vacancy.VacancyReference.GetValueOrDefault(),
            EmployerName = vacancy.EmployerName,
            Title = vacancy.Title,
            ShortDescription = vacancy.ShortDescription,
            ClosingDate = Convert.ToDateTime(vacancy.ClosingDate, CultureInfo.InvariantCulture),
            ProgrammeId = vacancy.ProgrammeId,
            EmployerLocation = primaryLocation?.ToAddress(),
            EmployerLocations = vacancy.EmployerLocations?.Select(x => x.ToAddress()).ToList(),
            EmploymentLocationInformation = vacancy.EmployerLocationInformation,
            EmployerLocationOption = vacancy.EmployerLocationOption,
            TrainingProvider = new GetClosedVacancyResponse.TrainingProviderDetails
            {
                Name = vacancy.TrainingProvider?.Name,
                Ukprn = Convert.ToInt32(vacancy.TrainingProvider?.Ukprn),
            },
            AdditionalQuestion1 = vacancy.AdditionalQuestion1,
            AdditionalQuestion2 = vacancy.AdditionalQuestion2,
            IsDisabilityConfident = vacancy.DisabilityConfident != null && (bool)vacancy.DisabilityConfident,
            ClosedDate = vacancy.ClosedDate,
            AdditionalTrainingDescription = vacancy.AdditionalTrainingDescription,
            ApplicationInstructions = vacancy.ApplicationInstructions,
            ApplicationUrl = vacancy.ApplicationUrl,
            Description = vacancy.Description,
            EmployerContact = MapContact(vacancy.Contact),
            EmployerDescription = vacancy.EmployerDescription,
            EmployerWebsiteUrl = vacancy.EmployerWebsiteUrl,
            IsAnonymous = vacancy.IsAnonymous,
            LiveDate = Convert.ToDateTime(vacancy.LiveDate, CultureInfo.InvariantCulture),
            NumberOfPositions = vacancy.NumberOfPositions ?? 0,
            OutcomeDescription = vacancy.OutcomeDescription,
            ProviderContact = MapContact(vacancy.Contact),
            Qualifications = vacancy.Qualifications,
            Skills = vacancy.Skills,
            StartDate = Convert.ToDateTime(vacancy.StartDate, CultureInfo.InvariantCulture),
            ThingsToConsider = vacancy.ThingsToConsider,
            TrainingDescription = vacancy.TrainingDescription,
            Wage = vacancy.Wage,
            ApprenticeshipType = vacancy.ApprenticeshipType ?? ApprenticeshipTypes.Standard,
            VacancySource = VacancyDataSource.Raa,
            DisabilityConfident = vacancy.DisabilityConfident,
            VacancyLocationType = vacancy.EmployerLocationOption.ToVacancyLocationType(),
            Address = { },
            OtherAddresses = { }
        };
    }

    private static GetClosedVacancyResponse.ContactDetail? MapContact(ContactDetail? contact) =>
        contact is null ? null : new GetClosedVacancyResponse.ContactDetail
        {
            Name = contact.Name,
            Email = contact.Email,
            Phone = contact.Phone
        };

    private static Address ToAddress(this SFA.DAS.Recruit.Contracts.ApiResponses.Address loc) => new()
    {
        AddressLine1 = loc.AddressLine1,
        AddressLine2 = loc.AddressLine2,
        AddressLine3 = loc.AddressLine3,
        AddressLine4 = loc.AddressLine4,
        Postcode = loc.Postcode,
        Latitude = loc.Latitude,
        Longitude = loc.Longitude
    };

    private static VacancyLocationType ToVacancyLocationType(this AvailableWhere? availableWhere) => availableWhere switch
    {
        AvailableWhere.OneLocation => VacancyLocationType.NonNational,
        AvailableWhere.MultipleLocations => VacancyLocationType.NonNational,
        AvailableWhere.AcrossEngland => VacancyLocationType.National,
        _ => VacancyLocationType.Unknown
    };
}