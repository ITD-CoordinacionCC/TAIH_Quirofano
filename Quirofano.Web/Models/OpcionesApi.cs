namespace Quirofano.Web.Models;

public sealed class OpcionesApi
{
    public const string Seccion = "Api";

    public string Url { get; init; } = string.Empty;

    public int TimeoutSegundos { get; init; }
}
