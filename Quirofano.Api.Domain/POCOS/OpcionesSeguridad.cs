namespace Quirofano.Api.Domain.POCOS;

/// <summary>Dónde está Seguridad Informática y cómo se presenta Quirófano ante ella.</summary>
public sealed class OpcionesSeguridad
{
    public const string Seccion = "Seguridad";

    /// <summary>QX_SEGURIDAD_URL. De ahí se descargan las llaves públicas.</summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>La aplicación de Quirófano registrada en Seguridad (qx-web).</summary>
    public string ClientId { get; init; } = string.Empty;

    /// <summary>Solo por variable de entorno (QX_SEGURIDAD_CLIENT_SECRET).</summary>
    public string ClientSecret { get; init; } = string.Empty;

    public int TimeoutSegundos { get; init; } = 5;

    /// <summary>En false solo para la red de pruebas, que usa HTTP.</summary>
    public bool RequiereHttps { get; init; } = true;
}
