namespace Quirofano.Api.Domain.POCOS;

/// <summary>URL y tiempo de espera de un módulo consumido (Modulos:&lt;Modulo&gt;).</summary>
public sealed class OpcionesModulo
{
    public const string Seccion = "Modulos";
    public const string BancoSangre = "BancoSangre";
    public const string Piso = "Piso";
    public const string TrabajoSocial = "TrabajoSocial";
    public const string Expediente = "Expediente";
    public const string Imagenologia = "Imagenologia";
    public const string Almacen = "Almacen";
    public const string Farmacia = "Farmacia";

    public string Url { get; init; } = string.Empty;

    public int TimeoutSegundos { get; init; }
}
