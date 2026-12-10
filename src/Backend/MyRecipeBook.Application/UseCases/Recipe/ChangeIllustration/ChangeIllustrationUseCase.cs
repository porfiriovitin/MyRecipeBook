using MyRecipeBook.Application.Extensions;
using MyRecipeBook.Domain.Cache;
using MyRecipeBook.Domain.Extensions;
using MyRecipeBook.Domain.Identity;
using MyRecipeBook.Domain.Repositories;
using MyRecipeBook.Domain.Repositories.Recipe;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions;
using MyRecipeBook.Exceptions.ExceptionsBase;

namespace MyRecipeBook.Application.UseCases.Recipe.ChangeIllustration;

public class ChangeIllustrationUseCase : IChangeIllustrationUseCase
{
    private readonly ILoggedUser _loggedUser;
    private readonly IStorageService _storageService;
    private readonly IRecipeUpdateOnlyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRecipesCache _cache;

    public ChangeIllustrationUseCase(ILoggedUser loggedUser, IStorageService storageService, IRecipeUpdateOnlyRepository repository, IUnitOfWork unitOfWork, IRecipesCache cache)
    {
        _loggedUser = loggedUser;
        _storageService = storageService;
        _repository = repository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task Execute(Guid recipeId, Stream imageStream)
    {
        var contentType = imageStream.DetectImageContentType();
        if(contentType.IsEmpty())
            throw new ErrorOnValidationException([ResourceMessagesException.VALIDATION_ONLY_IMAGES_ACCEPTED]);

        var userId = _loggedUser.GetUserId();

        var recipe = await _repository.GetByIdAsync(recipeId, userId);
        if (recipe is null)
            throw new ErrorOnValidationException([ResourceMessagesException.VALIDATION_RECIPE_NOT_FOUND]);

        await _storageService.UploadIllustration(recipe, imageStream, contentType);

        recipe.HasImage = true;

        await _unitOfWork.Commit();

        _cache.RemoveRecent(userId);
    }
}
