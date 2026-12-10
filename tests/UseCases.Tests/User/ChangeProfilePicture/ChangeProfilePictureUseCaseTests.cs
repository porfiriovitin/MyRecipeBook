using CommomTestsUtilities;
using CommomTestsUtilities.Entities;
using CommomTestsUtilities.Files;
using CommomTestsUtilities.Repositories;
using Moq;
using MyRecipeBook.Application.UseCases.User.ChangeProfilePicture;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions;
using MyRecipeBook.Exceptions.ExceptionsBase;
using Shouldly;

namespace UseCases.Tests.User.ChangeProfilePicture;

public class ChangeProfilePictureUseCaseTests
{
    [Theory]
    [InlineData("txt")]
    [InlineData("gif")]
    public async Task Validate_ShouldThrowException_WhenFileIsNotJpegOrPng(string format)
    {
        var (user, _) = UserBuilder.Build();
        var storage = new Mock<IStorageService>();
        var repository = IUserUpdateOnlyRepositoryBuilder.Build();
        var useCase = new ChangeProfilePictureUseCase(ILoggedUserBuilder.Build(user), storage.Object, repository);
        using var image = ImageStreamBuilder.Build(format);

        var exception = await useCase.Execute(image).ShouldThrowAsync<ErrorOnValidationException>();

        exception.GetErrorMessages().Count.ShouldBe(1);
        exception.GetErrorMessages().ShouldContain(ResourceMessagesException.VALIDATION_ONLY_IMAGES_ACCEPTED);
        storage.VerifyNoOtherCalls();
        Mock.Get(repository).VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("jpeg")]
    [InlineData("png")]
    public async Task ShouldUploadAndSetProfilePictureStatus_WhenImageIsValid(string format)
    {
        var (user, _) = UserBuilder.Build();
        var storage = new Mock<IStorageService>();
        var repository = IUserUpdateOnlyRepositoryBuilder.Build();
        var useCase = new ChangeProfilePictureUseCase(ILoggedUserBuilder.Build(user), storage.Object, repository);
        using var image = ImageStreamBuilder.Build(format);

        await useCase.Execute(image);

        storage.Verify(item => item.UploadProfilePicture(user, image, $"image/{format}"), Times.Once);
        Mock.Get(repository).Verify(item => item.UpdateProfilePictureStatus(user.Id, true), Times.Once);
        storage.VerifyNoOtherCalls();
        Mock.Get(repository).VerifyNoOtherCalls();
    }
}
