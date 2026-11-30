## ⛔Never push sensitive information such as client id's, secrets or keys into repositories including in the README file⛔

# _EPAO Register Outer API_

<img src="https://avatars.githubusercontent.com/u/9841374?s=200&v=4" align="right" alt="UK Government logo">

[![License](https://img.shields.io/badge/license-MIT-lightgrey.svg?longCache=true&style=flat-square)](https://en.wikipedia.org/wiki/MIT_License)

The EPAO Register Outer API is a read-only API that exposes the register of End-Point Assessment Organisations (EPAOs) and the apprenticeship standards (courses) they can assess. It brings together data from the Assessors inner API and the Courses inner API.

### Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| GET | `/epaos` | Lists all EPAOs with a status of `Live` |
| GET | `/epaos/{epaoId}` | Gets a single EPAO (e.g. `EPA0001`) |
| GET | `/epaos/{epaoId}/courses` | Gets the active standards the EPAO can assess |

## 🚀 Installation

### Pre-Requisites
* A clone of this repository
* .NET 10 SDK
* Visual Studio 2022 
* A storage emulator like Azurite
* Azure Storage Explorer (to load the config)

### Dependencies
* Assessors Api (`SFA.DAS.AssessorService.Application.Api`): https://github.com/SkillsFundingAgency/das-assessor-service
* Courses Api: https://github.com/SkillsFundingAgency/das-courses-api

Both inner APIs must be running locally, or you can point the config at a shared environment.

### Config

You can find the latest config file in the [das-employer-config](https://github.com/SkillsFundingAgency/das-employer-config/tree/master/das-apim-endpoints) repository (`SFA.DAS.EpaoRegister.OuterApi.json`).

In Azurite, add a row to the `Configuration` table:
* PartitionKey: `LOCAL`
* RowKey: `SFA.DAS.EpaoRegister.OuterApi_1.0`
* Data: the JSON config, with the inner API urls set to your local instances. The ports below are the defaults from each API's `launchSettings.json`; check they match what you're running locally, e.g.
```json
{
  "AssessorsApiConfiguration": {
    "Url": "https://localhost:59023/",
    "Identifier": ""
  },
  "CoursesApiConfiguration": {
    "Url": "https://localhost:5011/",
    "Identifier": ""
  },
  "EpaoRegisterConfiguration": {
    "ApimEndpointsRedisConnectionString": ""
  }
}
```

Leave `ApimEndpointsRedisConnectionString` empty locally (see *Running locally* below).

To run against the AT environment instead of local inner APIs, take the `Url` and `Identifier` values for `AssessorsApiConfiguration` and `CoursesApiConfiguration` from the AT config in [das-employer-config](https://github.com/SkillsFundingAgency/das-employer-config). You must be signed in to Visual Studio / Azure CLI with an account that has access to the AT inner APIs.

In the SFA.DAS.EpaoRegister.Api project, if not exist already, add appSettings.Development.json file with following content:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConfigurationStorageConnectionString": "UseDevelopmentStorage=true;",
  "ConfigNames": "SFA.DAS.EpaoRegister.OuterApi",
  "Environment": "LOCAL",
  "Version": "1.0",
  "APPLICATIONINSIGHTS_CONNECTION_STRING": ""
}
```

### Running locally

* Start Azurite.
* Start the Assessors and Courses inner APIs (or point the config at AT, as described above).
* Set `SFA.DAS.EpaoRegister.Api` as the startup project and run the `SFA.DAS.EpaoRegister.Api` profile, or run `dotnet run --project SFA.DAS.EpaoRegister.Api`.
* Swagger UI opens at the root: https://localhost:5009/

Notes for local running:
* When `Environment` is `LOCAL` or `DEV`, Azure AD authentication is switched off and an in-memory cache is used, so you don't need Redis or a bearer token.
* Health checks for the Assessors and Courses APIs are registered for every environment except `DEV`, so they will try to reach the inner APIs when you run locally.

### Tests

```
dotnet test SFA.DAS.EpaoRegister.sln
```

## Technologies
* .Net 10.0
* MediatR
* Azure Table Storage
* Redis (deployed environments only)
* Swagger (Swashbuckle)
* NUnit
* Moq
* AutoFixture
* FluentAssertions