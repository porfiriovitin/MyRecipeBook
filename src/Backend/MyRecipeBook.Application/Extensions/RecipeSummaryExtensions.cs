using MyRecipeBook.Communication.Responses;
using MyRecipeBook.Domain.Dtos;
using MyRecipeBook.Domain.Storage;

namespace MyRecipeBook.Application.Extensions;

public static class RecipeSummaryExtensions
{
    public static IList<ResponseRecipeSummaryJson> ToResponseJson(this IEnumerable<RecipeSummaryDto> recipes, Guid userId, IStorageService storageService)
    {
        return [.. recipes
            .Select(recipe => new ResponseRecipeSummaryJson
            {
                Id = recipe.Id,
                Title = recipe.Title,
                ImageUrl = recipe.HasImage ? storageService.GetIllustrationUrl( userId: userId, recipeId: recipe.Id) : ""
            })];
    }
}
