namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Formato de error de CONTRATO-HOSPITAL v0.2: { "errors": [ { code, title, detail, status } ] }.</summary>
public sealed record ErroresResponse(List<ErrorResponse> Errors);

/// <summary>Formato anterior, acordado con TS, SEG, ALM y FAR: { "errors": [ "texto" ] }.</summary>
public sealed record ErroresAnteriorResponse(List<string> Errors);

/// <summary>
/// code: clave en MAYÚSCULAS; title: texto estándar del código HTTP; detail: explicación en
/// español; status: el código HTTP.
/// </summary>
public sealed record ErrorResponse(string Code, string Title, string Detail, int Status);
