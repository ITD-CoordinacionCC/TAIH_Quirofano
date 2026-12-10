namespace Quirofano.Api.Domain.POCOS;

/// <summary>Token de servicio que Quirófano presenta a otros módulos (equipo.md, "Token de servicio").</summary>
public sealed class OpcionesTokenServicio
{
    public const string Seccion = "TokenServicio";

    public string Emisor { get; init; } = string.Empty;

    public string Audiencia { get; init; } = string.Empty;

    public int VigenciaMinutos { get; init; }

    /// <summary>Solo en la variable de entorno QX_LLAVE_SERVICIO; distinta de Jwt:Llave.</summary>
    public string Llave { get; init; } = string.Empty;
}
