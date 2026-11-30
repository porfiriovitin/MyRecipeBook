namespace MyRecipeBook.Communication.Responses;

public class ResponseRegisteredUserJson
{
    public string Name { get; set; } = string.Empty;
    public ResponseTokensJson Tokens { get; set; } = new();

    public string ProfilePictureUrl { get; set; } = string.Empty;
}
