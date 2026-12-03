# MSA Brokerage outer API

Outer API for the **Mayoral Strategic Authority (MSA) Brokerage Pilot**. JUDE (central government data platform)
calls it through APIM to retrieve FAA applicants and their applications. It has no data of its own and reads
from the [Candidate Account inner API](https://github.com/SkillsFundingAgency/das-candidate-account-api).

```
JUDE ──(APIM)──▶ SFA.DAS.MsaBrokerage.Api ──▶ das-candidate-account-api   (applicants, addresses, applications)
                                          ├─▶ das-findapprenticeship-api  (live vacancies: employer, LARS code)
                                          ├─▶ das-recruit (v2 / "alt")     (closed vacancies: employer, LARS code)
                                          └─▶ das-courses-api              (standard title for the LARS code, cached)
```

An **applicant** is any FAA candidate whose account isn't deleted, whatever the outcome of their applications
(confirmed by the TA, 28 Oct). Applications are returned through their own endpoints, all except drafts.
A filter on candidates having accepted the updated T&Cs is still to be defined.

## Endpoints (MSA Brokerage OpenAPI spec v0.3, 23 Nov)

| Method | Route | Returns |
|---|---|---|
| GET | `apprenticeship/applicants?page=&pageSize=&addedFrom=` | `{ applicants[], pageInfo{page, pageSize, totalItems} }`. `addedFrom` filters on candidate account creation date (inclusive) |
| GET | `apprenticeship/applicants/{applicantId}` | One applicant. 404 if not found or deleted |
| GET | `apprenticeship/applicants/{applicantId}/addresses` | `[{addressLine1, addressLine2, town, postCode}]`. 404 if not found, deleted or no address |
| GET | `apprenticeship/applicants/{applicantId}/applications` | `[application]`, drafts excluded. 404 if not found, deleted or no applications |
| GET | `apprenticeship/applications?page=&pageSize=&appliedFromDate=` | `[application]` (any outcome, drafts excluded). Empty list = no more pages. `appliedFromDate` filters on application created date (inclusive) |

- Applicant: `applicantId, email, firstName, lastName, dateOfBirth (yyyy-MM-dd), telephoneNumber, links[{href, rel, method}]`.
  `links` are `self`, `addresses` and `applications`, relative to the APIM gateway (`/msabrokerage/apprenticeship/applicants/{id}`...).
- Application: `applicationId`, `vacancyReferenceNumber` (numeric, no `VAC` prefix), `applicantId, standard, employerName, applicationSubmissionDate`
  (UTC, submitted date falling back to created date), plus `status`, which isn't in the spec yet.
- `applicantId` that isn't a GUID gives 400. Errors give 500 with `{code, description}`.
- `pageSize` defaults to `MsaBrokerageConfiguration.DefaultPageSize` (50) and is capped at `MaxPageSize` (100), as in the OpenAPI spec.
- The spec's query parameter is `appliedfromDate`; ASP.NET binds query names case-insensitively, so that works too.
- The yaml names the applicant field `dateofBirth` (lower-case o); we return `dateOfBirth`, as in every earlier version of the spec. Raised with the TA as a likely typo.
- The yaml's `security` refers to `SubscriptionKey`, but the scheme is defined as `subscriptionKeyAuth` (header `Ocp-Apim-Subscription-Key`). Raised with the TA.
- `Then_The_Json_Matches_The_OpenApi_Spec` guards the field names. The APIM subscription key is handled by APIM, not this API.

## Inner API calls

| Outer request | Inner API |
|---|---|
| `GetPagedCandidatesRequest` | Candidate Account `GET api/candidates?pageNumber=&pageSize=&addedSince=` (new) |
| `GetCandidateRequest` | Candidate Account `GET api/candidates/{id}` (existing; also gives the address) |
| `GetCandidateApplicationsRequest` | Candidate Account `GET api/candidates/{id}/applications` (existing; drafts dropped by the outer API) |
| `GetPagedApplicationsRequest` | Candidate Account `GET api/applications?pageNumber=&pageSize=&addedAfter=` (new) |
| `PostGetLiveVacanciesByReferenceRequest` | FAA `POST /api/vacancies` (v2.0, same as FAA's `VacancyService`) |
| `PostGetClosedVacanciesByReferenceRequest` | Recruit v2 `POST api/vacancies/closed` (only for references not found as live) |
| `ICourseService.GetCourseLookupDetailsById` | Courses `GET api/courses/lookup/{larsCode}` (cached 4 hours) |

Employer and standard are only looked up for the two applications endpoints. Vacancy references are sent in batches of 100 (`VacancyDetailsService.BatchSize`).

## Configuration (das-employer-config: `SFA.DAS.MsaBrokerage.OuterApi`)

Local, everything pointing at `SFA.DAS.MsaBrokerage.MockApis`:

```json
{
  "CandidateApiConfiguration": { "Url": "http://localhost:59031/", "Identifier": "" },
  "FindApprenticeshipApiConfiguration": { "Url": "http://localhost:59031/", "Identifier": "" },
  "RecruitAltApiConfiguration": { "Url": "http://localhost:59031/", "Identifier": "" },
  "CoursesApiConfiguration": { "Url": "http://localhost:59031/", "Identifier": "" },
  "MsaBrokerageConfiguration": { "DefaultPageSize": 50, "MaxPageSize": 100, "ApiBaseUrl": "", "ApimEndpointsRedisConnectionString": "" },
  "AzureAd": { "Tenant": "", "Identifier": "" }
}
```

`RecruitAltApiConfiguration` is the same section name FAA uses for `RecruitApiV2Configuration`.
LOCAL/DEV caches course lookups in memory; other environments use Redis (`ApimEndpointsRedisConnectionString`), as FAA does.

The mock (`SFA.DAS.MsaBrokerage.MockApis`, http://localhost:59031) serves every inner endpoint above for the fake applicant
`11111111-1111-1111-1111-111111111111`: one unsuccessful application on a live vacancy (`VAC1000000001`) and one successful application on a closed vacancy (`VAC1000000002`).

Platform engineering will need to add the `MsaBrokerage*` pipeline variables (app service name, APIM path, product ID and so on)
to the `das-apim-endpoints` variable groups, set up the APIM product for JUDE, and give the outer API's identity access to the
Candidate Account, FAA, Recruit v2 and Courses inner APIs.
