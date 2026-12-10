namespace Quirofano.Api.Domain.POCOS;

/// <summary>Módulos que acordaron el formato de errores anterior: { "errors": [ "texto" ] }.</summary>
public sealed class OpcionesFormatoErrores
{
    public const string Seccion = "FormatoErroresAnterior";

    public List<string> Modulos { get; set; } = [];
}
