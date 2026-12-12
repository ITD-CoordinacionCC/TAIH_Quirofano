namespace Quirofano.Api.Domain.POCOS;

/// <summary>Dónde está Seguridad Informática y cómo se presenta Quirófano ante ella.</summary>
public sealed class OpcionesSeguridad
{
    public const string Seccion = "Seguridad";

    /// <summary>QX_SEGURIDAD_URL. De ahí se descargan las llaves públicas.</summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>En false solo para la red de pruebas, que usa HTTP.</summary>
    public bool RequiereHttps { get; init; } = true;
}
