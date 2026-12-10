using CommomTestsUtilities;
using CommomTestsUtilities.Entities;
using CommomTestsUtilities.Files;
using CommomTestsUtilities.Repositories;
using Moq;
using MyRecipeBook.Application.UseCases.Recipe.ChangeIllustration;
using MyRecipeBook.Domain.Cache;
using MyRecipeBook.Domain.Repositories;
using MyRecipeBook.Domain.Repositories.Recipe;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions;
using MyRecipeBook.Exceptions.ExceptionsBase;
using Shouldly;

namespace UseCases.Tests.Recipe.ChangeIllustration;

public class ChangeIllustrationUseCaseTests
{
    [Theory]
    [InlineData("jpeg")]
    [InlineData("png")]
    public async Task ShouldUploadIllustrationAndInvalidateCache(string format)
    {
        var (user, _) = UserBuilder.Build();
        var recipe = RecipeBuilder.Build(user.Id);
        var repository = new IRecipeUpdateOnlyRepositoryBuilder().GetById(recipe).Build();
        var storage = new Mock<IStorageService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var cache = new Mock<IRecipesCache>();
        using var image = ImageStreamBuilder.Build(format);
        var uploaded = false;
        storage.Setup(item => item.UploadIllustration(recipe, image, $"image/{format}"))
            .Callback(() => uploaded = true).Returns(Task.CompletedTask);
        var committed = false;
        unitOfWork.Setup(work => work.Commit()).Callback(() =>
        {
            uploaded.ShouldBeTrue();
            recipe.HasImage.ShouldBeTrue();
            committed = true;
        }).Returns(Task.CompletedTask);
        cache.Setup(item => item.RemoveRecent(user.Id)).Callback(() => committed.ShouldBeTrue());
        var useCase = new ChangeIllustrationUseCase(ILoggedUserBuilder.Build(user), storage.Object,
            repository, unitOfWork.Object, cache.Object);

        await useCase.Execute(recipe.Id, image);

        storage.Verify(item => item.UploadIllustration(recipe, image, $"image/{format}"), Times.Once);
        unitOfWork.Verify(work => work.Commit(), Times.Once);
        cache.Verify(item => item.RemoveRecent(user.Id), Times.Once);
    }

    [Theory]
    [InlineData("gif")]
    [InlineData("txt")]
    public async Task ShouldRejectInvalidImageBeforeQueryingRepository(string format)
    {
        var (user, _) = UserBuilder.Build();
        var repository = new Mock<IRecipeUpdateOnlyRepository>();
        var storage = new Mock<IStorageService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var cache = new Mock<IRecipesCache>();
        var useCase = new ChangeIllustrationUseCase(ILoggedUserBuilder.Build(user), storage.Object,
            repository.Object, unitOfWork.Object, cache.Object);
        using var image = ImageStreamBuilder.Build(format);

        var exception = await useCase.Execute(Guid.NewGuid(), image).ShouldThrowAsync<ErrorOnValidationException>();

        exception.GetErrorMessages().ShouldBe([ResourceMessagesException.VALIDATION_ONLY_IMAGES_ACCEPTED]);
        repository.VerifyNoOtherCalls();
        storage.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
        cache.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ShouldRejectIllustrationWhenRecipeDoesNotExist()
    {
        var (user, _) = UserBuilder.Build();
        var recipeId = Guid.NewGuid();
        var repository = new Mock<IRecipeUpdateOnlyRepository>();
        var storage = new Mock<IStorageService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var cache = new Mock<IRecipesCache>();
        var useCase = new ChangeIllustrationUseCase(ILoggedUserBuilder.Build(user), storage.Object,
            repository.Object, unitOfWork.Object, cache.Object);
        using var image = ImageStreamBuilder.Build("png");

        var exception = await useCase.Execute(recipeId, image).ShouldThrowAsync<ErrorOnValidationException>();

        exception.GetErrorMessages().ShouldBe([ResourceMessagesException.VALIDATION_RECIPE_NOT_FOUND]);
        repository.Verify(item => item.GetByIdAsync(recipeId, user.Id), Times.Once);
        storage.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
        cache.VerifyNoOtherCalls();
    }
}
