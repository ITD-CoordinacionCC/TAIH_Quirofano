namespace Quirofano.Api.Domain.dtos.responses;

public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);
