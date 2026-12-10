using CommomTestsUtilities.Entities;
using CommomTestsUtilities.Files;
using Microsoft.EntityFrameworkCore;
using Moq;
using MyRecipeBook.Communication.Enums;
using MyRecipeBook.Communication.Requests;
using MyRecipeBook.Exceptions;
using Shouldly;
using System.Globalization;
using System.Net;
using System.Text.Json;
using WebApi.Tests.Resources;
using DomainRecipe = MyRecipeBook.Domain.Entities.Recipe;

namespace WebApi.Tests.Recipe.ChangeIllustration;

public class ChangeIllustrationTests : BaseIntegrationTest
{
    private readonly MyRecipeBookApplicationFactory _factory;
    private readonly UserIdentityManager _user;

    public ChangeIllustrationTests(MyRecipeBookApplicationFactory factory) : base(factory)
    {
        _factory = factory;
        _user = factory.FirstUser;
    }

    [Fact]
    public async Task ShouldExposeNewIllustrationInRecipeResponses()
    {
        var recipeId = await CreateRecipe();
        var token = _user.GetAcessToken();
        var userId = _user.GetId();
        var expectedUrl = $"https://storage.example/{userId}/{recipeId}";
        using var cachedRecent = await Get("recipe/recent", token);
        (await GetSummaryImageUrl(cachedRecent, recipeId)).ShouldBe(string.Empty);
        using var form = CreateIllustrationForm("png");

        using var response = await PutForm($"recipe/{recipeId}/illustration", form, token);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var storedRecipe = await DbContext.Recipes.AsNoTracking().SingleAsync(recipe => recipe.Id == recipeId);
        storedRecipe.HasImage.ShouldBeTrue();
        _factory.Storage.Verify(item => item.UploadIllustration(
            It.Is<DomainRecipe>(recipe => recipe.Id == recipeId && recipe.UserId == userId),
            It.IsAny<Stream>(), "image/png"), Times.Once);

        using var detail = await Get($"recipe/{recipeId}", token);
        var detailData = await ReadRecipeData(detail);
        detailData.GetProperty("imageUrl").GetString().ShouldBe(expectedUrl);

        using var recent = await Get("recipe/recent", token);
        (await GetSummaryImageUrl(recent, recipeId)).ShouldBe(expectedUrl);

        using var filtered = await Post("recipe/filter", new RequestFilterRecipesJson(), token);
        (await GetSummaryImageUrl(filtered, recipeId)).ShouldBe(expectedUrl);
    }

    [Fact]
    public async Task ShouldRejectInvalidIllustration()
    {
        var recipeId = await CreateRecipe();
        using var form = CreateIllustrationForm("gif");

        using var response = await PutForm($"recipe/{recipeId}/illustration", form, _user.GetAcessToken());

        await AssertBadRequest(response, nameof(ResourceMessagesException.VALIDATION_ONLY_IMAGES_ACCEPTED));
        var storedRecipe = await DbContext.Recipes.AsNoTracking().SingleAsync(recipe => recipe.Id == recipeId);
        storedRecipe.HasImage.ShouldBeFalse();
        _factory.Storage.Verify(item => item.UploadIllustration(
            It.Is<DomainRecipe>(recipe => recipe.Id == recipeId), It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ShouldReturnBadRequestWhenRecipeDoesNotExist()
    {
        var recipeId = Guid.NewGuid();
        using var form = CreateIllustrationForm("jpeg");

        using var response = await PutForm($"recipe/{recipeId}/illustration", form, _user.GetAcessToken());

        await AssertBadRequest(response, nameof(ResourceMessagesException.VALIDATION_RECIPE_NOT_FOUND));
        _factory.Storage.Verify(item => item.UploadIllustration(
            It.Is<DomainRecipe>(recipe => recipe.Id == recipeId), It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid_token")]
    public async Task ShouldRequireValidAccessToken(string token)
    {
        var recipeId = _user.GetRecipe().Id;
        using var form = CreateIllustrationForm("png");

        using var response = await PutForm($"recipe/{recipeId}/illustration", form, token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        _factory.Storage.Verify(item => item.UploadIllustration(
            It.Is<DomainRecipe>(recipe => recipe.Id == recipeId), It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    private async Task<Guid> CreateRecipe()
    {
        var recipe = RecipeBuilder.Build(_user.GetId());
        DbContext.Recipes.Add(recipe);
        await DbContext.SaveChangesAsync();
        return recipe.Id;
    }

    private static MultipartFormDataContent CreateIllustrationForm(string format)
    {
        return new MultipartFormDataContent
        {
            { new StreamContent(ImageStreamBuilder.Build(format)), "recipeIllustration", $"illustration.{format}" }
        };
    }

    private static async Task<JsonElement> ReadRecipeData(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var content = await response.Content.ReadAsStreamAsync();
        using var payload = await JsonDocument.ParseAsync(content);
        return payload.RootElement.GetProperty("data").Clone();
    }

    private static async Task<string?> GetSummaryImageUrl(HttpResponseMessage response, Guid recipeId)
    {
        var data = await ReadRecipeData(response);
        return data.GetProperty("recipes").EnumerateArray()
            .Single(recipe => recipe.GetProperty("id").GetGuid() == recipeId)
            .GetProperty("imageUrl").GetString();
    }

    private static async Task AssertBadRequest(HttpResponseMessage response, string resourceName)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await using var content = await response.Content.ReadAsStreamAsync();
        using var payload = await JsonDocument.ParseAsync(content);
        var expectedMessage = ResourceMessagesException.ResourceManager.GetString(resourceName, CultureInfo.GetCultureInfo("pt-BR"));
        payload.RootElement.GetProperty("status").GetString().ShouldBe(nameof(ResponseStatus.Error));
        payload.RootElement.GetProperty("message").GetString().ShouldBe(expectedMessage);
    }
}
