namespace Quirofano.Web.Models;

public sealed record TokenModel(string AccessToken, string TokenType, int ExpiresIn);
