global using NUnit.Framework;
global using SFA.DAS.Testing.AutoFixture;
global using AutoFixture.NUnit3;
global using FluentAssertions;
global using Moq;
global using MediatR;
global using System.Threading.Tasks;
global using System.Threading;
global using IRecruitApiClient = SFA.DAS.Recruit.Contracts.Client.IRecruitApiClient<SFA.DAS.Recruit.Contracts.Client.RecruitApiConfiguration>;