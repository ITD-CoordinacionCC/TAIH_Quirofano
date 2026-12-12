namespace Quirofano.Web.Models;

/// <summary>El inicio de sesión único de Seguridad Informática (v1.3, sección 11).</summary>
public sealed class OpcionesSeguridad
{
    public const string Seccion = "Seguridad";

    /// <summary>QX_SEGURIDAD_URL.</summary>
    public string Url { get; init; } = string.Empty;

    public string ClientId { get; init; } = string.Empty;

    /// <summary>Solo por variable de entorno (QX_SEGURIDAD_CLIENT_SECRET).</summary>
    public string ClientSecret { get; init; } = string.Empty;

    /// <summary>En false solo para la red de pruebas, que usa HTTP.</summary>
    public bool RequiereHttps { get; init; } = true;
}
