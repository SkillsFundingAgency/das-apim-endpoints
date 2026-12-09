using SFA.DAS.FindAnApprenticeship.Application.Queries.Apply.GetApplication;
using System;
using System.Collections.Generic;
using System.Linq;
using SFA.DAS.FindAnApprenticeship.InnerApi.CandidateApi.Shared;
using ApprenticeshipTypes = SFA.DAS.Recruit.Contracts.ApiResponses.ApprenticeshipTypes;


namespace SFA.DAS.FindAnApprenticeship.Api.Models.Applications;

public record GetApplicationApiResponse
{
    public ApprenticeshipTypes? ApprenticeshipType { get; set; } = ApprenticeshipTypes.Standard;
    public bool IsDisabilityConfident { get; set; }
    public bool IsApplicationComplete { get; set; }
    public DateTime ClosingDate { get; set; }
    public DateTime? ClosedDate { get; set; }
    public string VacancyTitle { get; set; }
    public string EmployerName { get; set; }
    public CandidateDetailsSection Candidate { get; set; }
    public AboutYouSection AboutYou { get; set; }
    public EducationHistorySection EducationHistory { get; set; }
    public WorkHistorySection WorkHistory { get; set; }
    public ApplicationQuestionsSection ApplicationQuestions { get; set; }
    public InterviewAdjustmentsSection InterviewAdjustments { get; set; }
    public DisabilityConfidenceSection DisabilityConfidence { get; set; }
    public WhatIsYourInterestSection WhatIsYourInterest { get; set; }
    public EmploymentLocationSection? EmploymentLocation { get; set; }

    public static implicit operator GetApplicationApiResponse(GetApplicationQueryResult source)
    {
        return new GetApplicationApiResponse
        {
            ClosedDate = source.ClosedDate,
            ClosingDate = source.ClosingDate,
            Candidate = source.CandidateDetails,
            DisabilityConfidence = source.DisabilityConfidence,
            ApplicationQuestions = source.ApplicationQuestions,
            EducationHistory = source.EducationHistory,
            EmploymentLocation = source.EmploymentLocation,
            InterviewAdjustments = source.InterviewAdjustments,
            IsDisabilityConfident = source.IsDisabilityConfident,
            IsApplicationComplete = source.IsApplicationComplete,
            WorkHistory = source.WorkHistory,
            WhatIsYourInterest = source.WhatIsYourInterest,
            AboutYou = source.AboutYou,
            EmployerName = source.EmployerName,
            VacancyTitle = source.VacancyTitle,
            ApprenticeshipType = source.ApprenticeshipType,
        };
    }

    public record CandidateDetailsSection
    {
        public Guid Id { get; set; }
        public string GovUkIdentifier { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? FirstName { get; set; }
        public string? MiddleName { get; set; }
        public string? LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public AddressDetailsSection Address { get; set; }

        public static implicit operator CandidateDetailsSection(GetApplicationQueryResult.Candidate source)
        {
            if (source is null) return null;

            return new CandidateDetailsSection
            {
                Id = source.Id,
                GovUkIdentifier = source.GovUkIdentifier,
                Email = source.Email,
                FirstName = source.FirstName,
                MiddleName = source.MiddleName,
                LastName = source.LastName,
                PhoneNumber = source.PhoneNumber,
                Address = source.Address
            };
        }
    }

    public record AddressDetailsSection
    {
        public string AddressLine1 { get; set; } = null!;
        public string? AddressLine2 { get; set; }
        public string? Town { get; set; }
        public string? County { get; set; }
        public string Postcode { get; set; } = null!;

        public static implicit operator AddressDetailsSection(GetApplicationQueryResult.CandidateAddress source)
        {
            if (source is null) return null;

            return new AddressDetailsSection
            {
                AddressLine1 = source.AddressLine1,
                AddressLine2 = source.AddressLine2,
                Town = source.Town,
                County = source.County,
                Postcode = source.Postcode,
            };
        }
    }

    public record EducationHistorySection
    {
        public string QualificationsStatus { get; set; }
        public string TrainingCoursesStatus { get; set; }
        public List<TrainingCourse> TrainingCourses { get; set; } = [];
        public List<Qualification> Qualifications { get; set; } = [];
        public List<QualificationReference> QualificationTypes { get; set; } = [];

        public static implicit operator EducationHistorySection(GetApplicationQueryResult.EducationHistorySection source)
        {
            return new EducationHistorySection
            {
                QualificationsStatus = source.QualificationsStatus,
                TrainingCoursesStatus = source.TrainingCoursesStatus,
                TrainingCourses = source.TrainingCourses.Select(x => (GetApplicationApiResponse.EducationHistorySection.TrainingCourse)x).ToList(),
                Qualifications = source.Qualifications.Select(x => (GetApplicationApiResponse.EducationHistorySection.Qualification)x).OrderBy(fil => fil.QualificationOrder).ToList(),
                QualificationTypes = source.QualificationTypes.Select(x => (GetApplicationApiResponse.EducationHistorySection.QualificationReference)x).ToList()
            };
        }
        
        public record TrainingCourse
        {
            public Guid Id { get; set; }
            public string CourseName { get; set; }
            public int YearAchieved { get; set; }
            public static implicit operator TrainingCourse(GetApplicationQueryResult.EducationHistorySection.TrainingCourse source)
            {
                return new TrainingCourse
                {
                    Id = source.Id,
                    CourseName = source.CourseName,
                    YearAchieved = source.YearAchieved
                };
            }
        }

        public record Qualification
        {
            public Guid Id { get; set; }
            public string? Subject { get; set; }
            public string? Grade { get; set; }
            public string? AdditionalInformation { get; set; }
            public bool? IsPredicted { get; set; }
            public short? QualificationOrder { get; set; }
            public Guid QualificationReferenceId { get; set; }
            public QualificationReference QualificationReference { get; set; }

            public static implicit operator Qualification(GetApplicationQueryResult.EducationHistorySection.Qualification source)
            {
                return new Qualification
                {
                    Id = source.Id,
                    Subject = source.Subject,
                    Grade = source.Grade,
                    AdditionalInformation = source.AdditionalInformation,
                    IsPredicted = source.IsPredicted,
                    QualificationOrder = source.QualificationOrder,
                    QualificationReference = source.QualificationReference,
                    QualificationReferenceId = source.QualificationReference.Id,
                };
            }
        }

        public record QualificationReference
        {
            public Guid Id { get; set; }
            public string Name { get; set; }

            public static implicit operator QualificationReference(GetApplicationQueryResult.EducationHistorySection.QualificationReference source)
            {
                return new QualificationReference
                {
                    Id = source.Id,
                    Name = source.Name
                };
            }
        }
    }

    public record WorkHistorySection
    {
        public string JobsStatus { get; set; }
        public string VolunteeringAndWorkExperienceStatus { get; set; }
        public List<Job> Jobs { get; set; } = [];
        public List<VolunteeringAndWorkExperience> VolunteeringAndWorkExperiences { get; set; } = [];

        public static implicit operator WorkHistorySection(GetApplicationQueryResult.WorkHistorySection source)
        {
            return new WorkHistorySection
            {
                JobsStatus = source.JobsStatus,
                VolunteeringAndWorkExperienceStatus = source.VolunteeringAndWorkExperienceStatus,
                Jobs = source.Jobs?.Select(x => (GetApplicationApiResponse.WorkHistorySection.Job)x).ToList() ?? [],
                VolunteeringAndWorkExperiences = source.VolunteeringAndWorkExperiences?.Select(x => (GetApplicationApiResponse.WorkHistorySection.VolunteeringAndWorkExperience)x).ToList() ?? []
            };
        }
        public record Job
        {
            public Guid Id { get; set; }
            public string Employer { get; set; }
            public string JobTitle { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string Description { get; set; }

            public static implicit operator Job(GetApplicationQueryResult.WorkHistorySection.Job source)
            {
                return new Job
                {
                    Id = source.Id,
                    Employer = source.Employer,
                    JobTitle = source.JobTitle,
                    StartDate = source.StartDate,
                    EndDate = source.EndDate,
                    Description = source.Description
                };
            }
        }
        public record VolunteeringAndWorkExperience
        {
            public Guid Id { get; set; }
            public string Employer { get; set; }
            public string JobTitle { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string Description { get; set; }

            public static implicit operator VolunteeringAndWorkExperience(GetApplicationQueryResult.WorkHistorySection.VolunteeringAndWorkExperience source)
            {
                return new VolunteeringAndWorkExperience
                {
                    Id = source.Id,
                    Employer = source.Employer,
                    JobTitle = source.JobTitle,
                    StartDate = source.StartDate,
                    EndDate = source.EndDate,
                    Description = source.Description
                };
            }
        }
    }

    public record ApplicationQuestionsSection
    {
        public string SkillsAndStrengthsStatus { get; set; }
        public string WhatInterestsYouStatus { get; set; }
        public Question? AdditionalQuestion1 { get; set; }
        public Question? AdditionalQuestion2 { get; set; }

        public record Question
        {
            public Guid Id { get; set; }
            public string Status { get; set; }
            public string QuestionLabel { get; set; }
            public string Answer { get; set; }

            public static implicit operator Question(GetApplicationQueryResult.ApplicationQuestionsSection.Question source)
            {
                if (source == null)
                {
                    return null;
                }
                return new Question
                {
                    Id = source.Id,
                    Answer = source.Answer,
                    QuestionLabel = source.QuestionLabel,
                    Status = source.Status,
                };
            }
        }

        public static implicit operator ApplicationQuestionsSection(GetApplicationQueryResult.ApplicationQuestionsSection source)
        {
            return new ApplicationQuestionsSection
            {
                SkillsAndStrengthsStatus = source.SkillsAndStrengthsStatus,
                WhatInterestsYouStatus = source.WhatInterestsYouStatus,
                AdditionalQuestion1 = source.AdditionalQuestion1,
                AdditionalQuestion2 = source.AdditionalQuestion2,
            };
        }
    }

    public record InterviewAdjustmentsSection
    {
        public string RequestAdjustmentsStatus { get; set; }
        public string InterviewAdjustmentsDescription { get; set; }

        public static implicit operator InterviewAdjustmentsSection(GetApplicationQueryResult.InterviewAdjustmentsSection source)
        {
            return new InterviewAdjustmentsSection
            {
                RequestAdjustmentsStatus = source.RequestAdjustmentsStatus,
                InterviewAdjustmentsDescription = source.InterviewAdjustmentsDescription
            };
        }
    }

    public record DisabilityConfidenceSection
    {
        public string InterviewUnderDisabilityConfidentStatus { get; set; }
        public bool? ApplyUnderDisabilityConfidentScheme { get; set; }

        public static implicit operator DisabilityConfidenceSection(GetApplicationQueryResult.DisabilityConfidenceSection source)
        {
            return new DisabilityConfidenceSection
            {
                InterviewUnderDisabilityConfidentStatus = source.InterviewUnderDisabilityConfidentStatus,
                ApplyUnderDisabilityConfidentScheme = source.ApplyUnderDisabilityConfidentScheme
            };
        }
    }

    public record WhatIsYourInterestSection
    {
        public string WhatIsYourInterest { get; set; }
        public static implicit operator WhatIsYourInterestSection(GetApplicationQueryResult.WhatIsYourInterestSection source)
        {
            return new WhatIsYourInterestSection
            {
                WhatIsYourInterest = source.WhatIsYourInterest
            };
        }
    }
    
    public record EmploymentLocationSection : LocationDto
    {
        public string EmploymentLocationStatus { get; set; }

        public static implicit operator EmploymentLocationSection(GetApplicationQueryResult.EmploymentLocationSection? source)
        {
            if (source is null) return null;
            return new EmploymentLocationSection
            {
                Id = source.Id,
                EmploymentLocationStatus = source.EmploymentLocationStatus,
                EmploymentLocationInformation = source.EmploymentLocationInformation,
                Addresses = source.Addresses,
                EmployerLocationOption = source.EmployerLocationOption,
            };
        }
    }

    public record AboutYouSection
    {
        public string SkillsAndStrengths { get; set; }
        public string Support { get; set; }

        public static implicit operator AboutYouSection(GetApplicationQueryResult.AboutYouSection source)
        {
            return new AboutYouSection
            {
                Support = source.Support,
                SkillsAndStrengths = source.SkillsAndStrengths
            };
        }
    }
}