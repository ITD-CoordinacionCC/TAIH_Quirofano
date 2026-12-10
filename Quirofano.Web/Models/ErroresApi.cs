namespace Quirofano.Web.Models;

/// <summary>Formato de error de la API (CONTRATO-HOSPITAL v0.2): { "errors": [ { code, title, detail, status } ] }.</summary>
public sealed record ErroresApi(List<ErrorApi> Errors);

public sealed record ErrorApi(string Code, string Title, string Detail, int Status);
