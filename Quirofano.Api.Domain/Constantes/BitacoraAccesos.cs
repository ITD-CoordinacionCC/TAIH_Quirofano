namespace Quirofano.Api.Domain.Constantes;

/// <summary>Bitácora de accesos a la API para Seguridad Informática (REC-003).</summary>
public static class BitacoraAccesos
{
    /// <summary>desde y hasta van como fecha y hora local, al segundo: 2026-12-10T09:15:02.</summary>
    public const string FormatoFechaHora = "yyyy-MM-dd'T'HH:mm:ss";

    /// <summary>Solo la cuenta de servicio de Seguridad Informática consulta la bitácora.</summary>
    public const string ModuloSeguridad = "SEG";
}
