using Mapster;
using MyRecipeBook.Communication.Responses;
using MyRecipeBook.Domain.Identity;
using MyRecipeBook.Domain.Repositories.Recipe;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions;
using MyRecipeBook.Exceptions.ExceptionsBase;

namespace MyRecipeBook.Application.UseCases.Recipe.GetById;

public class GetRecipeByIdUseCase : IGetRecipeByIdUseCase
{
    private readonly IRecipeReadOnlyRepository _repository;
    private readonly ILoggedUser _loggedUser;
    private readonly IStorageService _storageService;

    public GetRecipeByIdUseCase(IRecipeReadOnlyRepository recipeReadOnlyRepository, ILoggedUser loggedUser, IStorageService storageService)
    {
        _repository = recipeReadOnlyRepository;
        _loggedUser = loggedUser;
        _storageService = storageService;
    }

    public async Task<ResponseRecipeJson> Execute(Guid RecipeId)
    {
        var recipe = await _repository.GetByIdAsync(RecipeId, _loggedUser.GetUserId());
        if (recipe is null)
            throw new NotFoundException(ResourceMessagesException.VALIDATION_RECIPE_NOT_FOUND);

        var response = recipe.Adapt<ResponseRecipeJson>();
        response.ImageUrl = recipe.HasImage ? _storageService.GetIllustrationUrl(userId: recipe.UserId!.Value, recipe.Id) : "";

        return response;

    }
}
