namespace Quirofano.Api.Domain.dtos.responses;

public sealed record DataResponse<T>(DatosResponse<T> Data);

public sealed record DatosResponse<T>(string Type, T Attributes);
