using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using MyRecipeBook.Domain.Entities;
using MyRecipeBook.Domain.Storage;
using MyRecipeBook.Exceptions.ExceptionsBase;

namespace MyRecipeBook.Infraestructure.Storage;

public class AzureStorageService : IStorageService
{
    private const string ProfilePictureContainerName = "profile-picture";
    private const uint ProfilePictureExpirationInMinutes = 60;
    private const uint IllustrationExpirationInMinutes = 60;

    private readonly BlobServiceClient _blobServiceClient;

    public AzureStorageService(BlobServiceClient blobServiceClient)
    {
        _blobServiceClient = blobServiceClient;
    }

    public async Task UploadProfilePicture(User user, Stream file, string contentType)
    {
        await Upload(user.Id, file, ProfilePictureContainerName, contentType);
    }

    public async Task UploadIllustration(Recipe recipe, Stream file, string contentType)
    {
        if (recipe.UserId is not Guid userId)
            throw new ErrorOnValidationException(["Recipe has no user."]);

        await Upload(userId, file, recipe.Id.ToString(), contentType);
    }

    public string GetProfilePictureUrl(User user)
    {
      return GenerateReadUrl(user.Id, ProfilePictureContainerName, ProfilePictureExpirationInMinutes);
    }

    public string GetIllustrationUrl(Guid userId, Guid recipeId)
    {
        return GenerateReadUrl(userId, recipeId.ToString(), IllustrationExpirationInMinutes);
    }

    private async Task Upload(Guid userId, Stream file, string blobName, string contentType)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(userId.ToString());

        await containerClient.CreateIfNotExistsAsync();

        var blobclient = containerClient.GetBlobClient(blobName);

        await blobclient.UploadAsync(file, new BlobHttpHeaders
        {
            ContentType = contentType
        });
    }

    private string GenerateReadUrl(Guid userId, string blobName, uint expirationInMinutes)
    {
        var blob = _blobServiceClient.GetBlobContainerClient(userId.ToString()).GetBlobClient(blobName);

        return blob.GenerateSasUri(Azure.Storage.Sas.BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddMinutes(expirationInMinutes)).ToString();
    }

    public async Task DeleteUserFiles(User user)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(user.Id.ToString());

        await containerClient.DeleteIfExistsAsync();
    }

    public async Task DeleteRecipeIllustration(Guid userId, Guid recipeId)
    {
        var blob = _blobServiceClient.GetBlobContainerClient(userId.ToString()).GetBlobClient(recipeId.ToString());

        await blob.DeleteIfExistsAsync();

    }
}
