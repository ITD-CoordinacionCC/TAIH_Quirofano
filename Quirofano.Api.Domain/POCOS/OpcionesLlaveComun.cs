namespace Quirofano.Api.Domain.POCOS;

/// <summary>
/// Acuerdo provisional con Consulta Externa (REC-001 y REC-007): la API externa también acepta sus
/// tokens HS256 firmados con la llave común del hospital. Se quita cuando Seguridad publique sus
/// tokens RS256.
/// </summary>
public sealed class OpcionesLlaveComun
{
    public const string Seccion = "LlaveComun";
    public const string SeccionModulos = "ModulosLlaveComun";

    /// <summary>Variable de entorno con la llave; vacía, el acuerdo queda apagado.</summary>
    public const string VariableLlave = "QX_LLAVE_COMUN";

    public string Emisor { get; init; } = string.Empty;

    public string Audiencia { get; init; } = string.Empty;

    public string Llave { get; set; } = string.Empty;

    /// <summary>Módulos a los que se les aceptan tokens de la llave común.</summary>
    public List<string> Modulos { get; set; } = [];

    public bool Activa => Llave.Length > 0;
}
