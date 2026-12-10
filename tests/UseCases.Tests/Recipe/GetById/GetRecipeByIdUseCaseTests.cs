using CommomTestsUtilities;
using CommomTestsUtilities.Entities;
using CommomTestsUtilities.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MyRecipeBook.Application;
using MyRecipeBook.Application.UseCases.Recipe.GetById;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions;
using MyRecipeBook.Exceptions.ExceptionsBase;
using Shouldly;
using DomainRecipe = MyRecipeBook.Domain.Entities.Recipe;
using DomainUser = MyRecipeBook.Domain.Entities.User;

namespace UseCases.Tests.Recipe.GetById;

public class GetRecipeByIdUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Success_WithOptionalImage(bool hasImage)
    {
        ConfigureMapster();

        var (user, _) = UserBuilder.Build();
        var recipe = RecipeBuilder.Build(user.Id);
        recipe.HasImage = hasImage;
        const string imageUrl = "https://storage.example/recipe.jpg";
        var storage = new Mock<IStorageService>();
        storage.Setup(item => item.GetIllustrationUrl(user.Id, recipe.Id)).Returns(imageUrl);
        var useCase = CreateUseCase(recipe, user, storage.Object);

        var result = await useCase.Execute(recipe.Id);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(recipe.Id);
        result.Title.ShouldBe(recipe.Title);
        result.ImageUrl.ShouldBe(hasImage ? imageUrl : string.Empty);
        storage.Verify(item => item.GetIllustrationUrl(user.Id, recipe.Id), hasImage ? Times.Once() : Times.Never());
        storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ShouldThrowNotFoundException_WhenRecipeIsNotFound()
    {
        var (user, _) = UserBuilder.Build();
        var storage = new Mock<IStorageService>();
        var useCase = CreateUseCase(null, user, storage.Object);

        var exception = await useCase.Execute(Guid.NewGuid()).ShouldThrowAsync<NotFoundException>();

        exception.GetErrorMessages().ShouldContain(ResourceMessagesException.VALIDATION_RECIPE_NOT_FOUND);
        storage.VerifyNoOtherCalls();
    }

    private static GetRecipeByIdUseCase CreateUseCase(DomainRecipe? recipe, DomainUser user, IStorageService storage)
    {
        var loggedUser = ILoggedUserBuilder.Build(user);
        var repositoryBuilder = new IRecipeReadOnlyRepositoryBuilder();

        if (recipe is not null)
            repositoryBuilder.GetById(recipe);

        return new GetRecipeByIdUseCase(repositoryBuilder.Build(), loggedUser, storage);
    }

    private static void ConfigureMapster()
    {
        var services = new ServiceCollection();
        services.AddApplication();
    }
}
