## ⛔Never push sensitive information such as client id's, secrets or keys into repositories including in the README file⛔

# _MSA Brokerage Outer API_

<img src="https://avatars.githubusercontent.com/u/9841374?s=200&v=4" align="right" alt="UK Government logo">

[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=SkillsFundingAgency_das-apim-endpoints_MsaBrokerage&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=SkillsFundingAgency_das-apim-endpoints_MsaBrokerage)
[![License](https://img.shields.io/badge/license-MIT-lightgrey.svg?longCache=true&style=flat-square)](https://en.wikipedia.org/wiki/MIT_License)

Outer API for the Mayoral Strategic Authority (MSA) Brokerage pilot. It allows JUDE to get FAA applicants and their applications through APIM.

## 🚀 Installation

### Pre-Requisites
* A clone of this repository
* A storage emulator like Azurite

### Dependencies
* [Candidate Account API](https://github.com/SkillsFundingAgency/das-candidate-account-api)
* [Find an Apprenticeship API](https://github.com/SkillsFundingAgency/das-findapprenticeship-api)
* [Recruit API](https://github.com/SkillsFundingAgency/das-recruit-api)
* [Courses API](https://github.com/SkillsFundingAgency/das-courses-api)

If you don't want to run these locally, run the SFA.DAS.MsaBrokerage.MockApis project and point the inner API urls in your local config at http://localhost:59031/.

### Config

You can find the latest config file in [das-employer-config](https://github.com/SkillsFundingAgency/das-employer-config/blob/master/das-apim-endpoints/SFA.DAS.MsaBrokerage.OuterApi.json) repository.

In the SFA.DAS.MsaBrokerage.Api project, if not exist already, add appSettings.Development.json file with following content:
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
  "ConfigNames": "SFA.DAS.MsaBrokerage.OuterApi",
  "Environment": "LOCAL",
  "Version": "1.0"
}
```

## Technologies
* .Net 10
* Azure Table Storage
* NUnit
* Moq
* FluentAssertions
