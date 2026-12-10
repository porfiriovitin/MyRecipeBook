using CommomTestsUtilities;
using CommomTestsUtilities.Entities;
using Moq;
using MyRecipeBook.Application.UseCases.User.Profile;
using MyRecipeBook.Domain.Storage;
using Shouldly;

namespace UseCases.Tests.User.Profile;

public class GetUserProfileUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Success_WithOptionalProfilePicture(bool hasImage)
    {
        var (user, _) = UserBuilder.Build();
        user.HasImage = hasImage;
        const string profilePictureUrl = "https://storage.example/profile.jpg";
        var storage = new Mock<IStorageService>();
        storage.Setup(item => item.GetProfilePictureUrl(user)).Returns(profilePictureUrl);
        var useCase = CreateUseCase(user, storage.Object);

        var result = await useCase.Execute();

        result.ShouldNotBeNull();
        result.Name.ShouldBe(user.Name);
        result.Email.ShouldBe(user.Email);
        result.ProfilePictureUrl.ShouldBe(hasImage ? profilePictureUrl : string.Empty);
        storage.Verify(item => item.GetProfilePictureUrl(user), hasImage ? Times.Once() : Times.Never());
        storage.VerifyNoOtherCalls();
    }


    private static GetUserProfileUseCase CreateUseCase(MyRecipeBook.Domain.Entities.User user, IStorageService storage)
    {
        var loggedUser = ILoggedUserBuilder.Build(user);

        return new GetUserProfileUseCase(loggedUser, storage);
    }
}
