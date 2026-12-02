using SFA.DAS.FindAnApprenticeship.InnerApi.RecruitApi.Responses;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using System;
using System.Globalization;
using System.Linq;
using SFA.DAS.FindAnApprenticeship.Domain.Models;
using Address = SFA.DAS.SharedOuterApi.Types.Models.Address;

namespace SFA.DAS.FindAnApprenticeship.Extensions;

public static class VacancyExtensions
{
    public static GetClosedVacancyResponse ToVacancy(this Vacancy vacancy)
    {
        return new GetClosedVacancyResponse
        {
            VacancyReferenceNumeric = vacancy.VacancyReference.GetValueOrDefault(),
            EmployerName = vacancy.EmployerName,
            Title = vacancy.Title,
            ShortDescription = vacancy.ShortDescription,
            ClosingDate = Convert.ToDateTime(vacancy.ClosingDate, CultureInfo.InvariantCulture),
            ProgrammeId = vacancy.ProgrammeId,
            EmployerLocation = new Address
            {
                AddressLine1 = vacancy.EmployerLocations?.FirstOrDefault()?.AddressLine1,
                AddressLine2 = vacancy.EmployerLocations?.FirstOrDefault()?.AddressLine2,
                AddressLine3 = vacancy.EmployerLocations?.FirstOrDefault()?.AddressLine3,
                AddressLine4 = vacancy.EmployerLocations?.FirstOrDefault()?.AddressLine4,
                Postcode = vacancy.EmployerLocations?.FirstOrDefault()?.Postcode,
                Latitude = vacancy.EmployerLocations?.FirstOrDefault()?.Latitude,
                Longitude = vacancy.EmployerLocations?.FirstOrDefault()?.Longitude
            },
            EmployerLocations = vacancy.EmployerLocations?.Select(x => new Address
            {
                AddressLine1 = x.AddressLine1,
                AddressLine2 = x.AddressLine2,
                AddressLine3 = x.AddressLine3,
                AddressLine4 = x.AddressLine4,
                Postcode = x.Postcode,
                Latitude = x.Latitude,
                Longitude = x.Longitude
            }).ToList(),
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
            EmployerContact = new GetClosedVacancyResponse.ContactDetail
            {
                Email = vacancy.Contact?.Email,
                Name = vacancy.Contact?.Name,
                Phone = vacancy.Contact?.Phone
            },
            EmployerDescription = vacancy.EmployerDescription,
            EmployerWebsiteUrl = vacancy.EmployerWebsiteUrl,
            IsAnonymous = vacancy.IsAnonymous,
            LiveDate = Convert.ToDateTime(vacancy.LiveDate, CultureInfo.InvariantCulture),
            NumberOfPositions = vacancy.NumberOfPositions ?? 0,
            OutcomeDescription = vacancy.OutcomeDescription,
            ProviderContact = new GetClosedVacancyResponse.ContactDetail
            {
                Name = vacancy.Contact?.Name,
                Email = vacancy.Contact?.Email,
                Phone = vacancy.Contact?.Phone
            },
            Qualifications = vacancy.Qualifications,
            Skills = vacancy.Skills,
            StartDate = Convert.ToDateTime(vacancy.StartDate, CultureInfo.InvariantCulture),
            ThingsToConsider = vacancy.ThingsToConsider,
            TrainingDescription = vacancy.TrainingDescription,
            Wage = vacancy.Wage,
            ApprenticeshipType = vacancy.ApprenticeshipType ?? ApprenticeshipTypes.Standard,
            VacancySource = VacancyDataSource.Raa,
            
        };
    }
}