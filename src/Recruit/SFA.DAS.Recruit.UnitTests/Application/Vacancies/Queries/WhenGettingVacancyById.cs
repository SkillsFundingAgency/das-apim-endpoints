using System.Text.Json;
using AutoFixture;
using SFA.DAS.Recruit.Application.Vacancies.Queries.GetVacancyById;
using SFA.DAS.Recruit.Contracts.ApiResponses;
using SFA.DAS.Recruit.GraphQL;
using SFA.DAS.Recruit.GraphQL.RecruitInner.Mappers;
using StrawberryShake;
using Address = SFA.DAS.SharedOuterApi.Types.Models.Address;
using GetVacancyByIdQuery = SFA.DAS.Recruit.Application.Vacancies.Queries.GetVacancyById.GetVacancyByIdQuery;

namespace SFA.DAS.Recruit.UnitTests.Application.Vacancies.Queries;

public class WhenGettingVacancyById
{
    [Test, MoqAutoData]
    public async Task None_Is_Returned_When_Vacancy_Not_Found(
        GetVacancyByIdQuery query,
        Mock<IOperationResult<IGetVacancyByIdResult>> operationResult,
        [Frozen] Mock<IRecruitGqlClient> gqlClient,
        [Greedy] GetVacancyByIdQueryHandler sut)
    {
        // arrange
        operationResult.Setup(x => x.Errors).Returns([]);
        operationResult.Setup(x => x.Data.Vacancies).Returns([]);
        
        gqlClient
            .Setup(x => x.GetVacancyById.ExecuteAsync(query.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(operationResult.Object);

        // act
        var result = await sut.Handle(query, CancellationToken.None);

        // assert
        result.Should().Be(GetVacancyByIdQueryResult.None);
    }
    
    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Is_Returned(
        IFixture fixture,
        GetVacancyByIdQuery query,
        Mock<IGetVacancyById_Vacancies> gqlVacancy,
        Mock<IOperationResult<IGetVacancyByIdResult>> operationResult,
        [Frozen] Mock<IRecruitGqlClient> gqlClient,
        [Greedy] GetVacancyByIdQueryHandler sut)
    {
        // arrange
        gqlVacancy.Setup(x => x.EmployerLocations).Returns(JsonSerializer.Serialize(fixture.CreateMany<Address>(), Global.JsonSerializerOptions));
        gqlVacancy.Setup(x => x.EmployerReviewFieldIndicators).Returns(JsonSerializer.Serialize(fixture.CreateMany<ReviewFieldIndicator>(), Global.JsonSerializerOptions));
        gqlVacancy.Setup(x => x.ProviderReviewFieldIndicators).Returns(JsonSerializer.Serialize(fixture.CreateMany<ReviewFieldIndicator>(), Global.JsonSerializerOptions));
        gqlVacancy.Setup(x => x.Qualifications).Returns(JsonSerializer.Serialize(fixture.CreateMany<Qualification>(), Global.JsonSerializerOptions));
        gqlVacancy.Setup(x => x.Skills).Returns(JsonSerializer.Serialize(fixture.CreateMany<string>(), Global.JsonSerializerOptions));
        gqlVacancy.Setup(x => x.TrainingProvider_Address).Returns(JsonSerializer.Serialize(fixture.Create<Address>(), Global.JsonSerializerOptions));
        gqlVacancy.Setup(x => x.TransferInfo).Returns(JsonSerializer.Serialize(fixture.Create<TransferInfo>(), Global.JsonSerializerOptions));
        
        operationResult.Setup(x => x.Errors).Returns([]);
        operationResult.Setup(x => x.Data.Vacancies).Returns([gqlVacancy.Object]);
        
        gqlClient
            .Setup(x => x.GetVacancyById.ExecuteAsync(query.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(operationResult.Object);

        // act
        var result = await sut.Handle(query, CancellationToken.None);

        // assert
        result.Vacancy.Should().BeEquivalentTo(GqlVacancyMapper.From(gqlVacancy.Object));
    }
}