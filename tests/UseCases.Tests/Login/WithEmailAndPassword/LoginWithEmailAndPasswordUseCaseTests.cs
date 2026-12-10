using CommomTestsUtilities.Entities;
using CommomTestsUtilities.Repositories;
using CommomTestsUtilities.Requests;
using CommomTestsUtilities.Security;
using Mapster;
using Moq;
using MyRecipeBook.Application.UseCases.Login.WithEmailAndPassword;
using MyRecipeBook.Domain.Extensions;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions;
using MyRecipeBook.Exceptions.ExceptionsBase;
using Shouldly;

namespace UseCases.Tests.Login.WithEmailAndPassword;

public class LoginWithEmailAndPasswordUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Success_WithOptionalProfilePicture(bool hasImage)
    {
        var (user, _) = UserBuilder.Build();
        user.HasImage = hasImage;
        var request = RequestLoginJsonBuilder.Build();
        request.Email = user.Email;
        const string profilePictureUrl = "https://storage.example/profile.jpg";
        var storage = new Mock<IStorageService>();
        storage.Setup(item => item.GetProfilePictureUrl(user)).Returns(profilePictureUrl);

        var useCase = CreateUseCase(password: request.Password, user: user, storage: storage.Object);

        var result = await useCase.Execute(request);

        result.ShouldNotBeNull();
        result.Name.ShouldBe(user.Name);
        result.ProfilePictureUrl.ShouldBe(hasImage ? profilePictureUrl : string.Empty);
        result.Tokens.ShouldNotBeNull();

        /// :: NOT IMPLEMENTED YET.
        result.Tokens.AccessToken.ShouldNotBeNull();
        result.Tokens.RefreshToken.ShouldBeNullOrEmpty();
        storage.Verify(item => item.GetProfilePictureUrl(user), hasImage ? Times.Once() : Times.Never());
        storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ShouldThrowException_WhenUserDontExists()
    {
        var request = RequestLoginJsonBuilder.Build();

        var useCase = CreateUseCase();

        var exception = await useCase.Execute(request).ShouldThrowAsync<InvalidLoginException>();

        exception.GetErrorMessages().ShouldSatisfyAllConditions(errorMessages =>
        {
            errorMessages.Count.ShouldBe(1);
            errorMessages.ShouldContain(ResourceMessagesException.VALIDATION_LOGIN_INVALID);
        });
    }

    [Fact]
    public async Task ShouldThrowException_WhenPasswordIsIncorrect()
    {
        var (user, _) = UserBuilder.Build();
        var request = RequestLoginJsonBuilder.Build();
        request.Email = user.Email;

        var useCase = CreateUseCase(user: user);

        var exception = await useCase.Execute(request).ShouldThrowAsync<InvalidLoginException>();

        exception.GetErrorMessages().ShouldSatisfyAllConditions(errorMessages =>
        {
            errorMessages.Count.ShouldBe(1);
            errorMessages.ShouldContain(ResourceMessagesException.VALIDATION_LOGIN_INVALID);
        });
    }

    private static LoginWithEmailAndPasswordUseCase CreateUseCase(string? password = null,
        MyRecipeBook.Domain.Entities.User? user = null, IStorageService? storage = null)
    {
        var passwordHasherBuilder = new IPasswordHasherBuilder();
        var userReadOnlyRepositoryBuilder = new IUserReadOnlyRepositoryBuilder();
        var acessTokenGeneratorBuilder = IAcessTokenGeneratorBuilder.Build();

        if (user is not null)
            userReadOnlyRepositoryBuilder.GetByEmail(user);

        if(password.IsNotEmpty())
            passwordHasherBuilder.VerifyPassword(password);

        return new LoginWithEmailAndPasswordUseCase(passwordHasherBuilder.Build(), userReadOnlyRepositoryBuilder.Build(),
            acessTokenGeneratorBuilder, storage ?? Mock.Of<IStorageService>());
    }

}
