namespace Quirofano.Api.Domain.POCOS;

/// <summary>
/// Acuerdo provisional para la integración (REC-002, REC-004 y REC-006): el programa del día de la
/// API externa también se puede consultar sin token. Se quita cuando Seguridad emita sus tokens.
/// </summary>
public sealed class OpcionesProgramaSinToken
{
    /// <summary>Variable de entorno; solo "true" lo enciende.</summary>
    public const string Variable = "QX_PROGRAMA_SIN_TOKEN";

    public bool Activo { get; set; }
}
