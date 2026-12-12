namespace Quirofano.Api.Domain.POCOS;

/// <summary>
/// Acuerdo provisional para la integración (REC-001 y REC-007) con la llave común del hospital: la
/// API externa acepta los tokens HS256 de Consulta Externa.
/// Se quita cuando Seguridad publique sus tokens RS256.
/// </summary>
public sealed class OpcionesLlaveComun
{
    public const string Seccion = "LlaveComun";
    public const string SeccionModulos = "ModulosLlaveComun";

    /// <summary>Variables de entorno que cambian las listas, separadas por comas; vacías, vale appsettings.</summary>
    public const string VariableModulos = "QX_MODULOS_LLAVE_COMUN";

    /// <summary>Variable de entorno con la llave; vacía, el acuerdo queda apagado.</summary>
    public const string VariableLlave = "QX_LLAVE_COMUN";

    public string Emisor { get; init; } = string.Empty;

    public string Audiencia { get; init; } = string.Empty;

    public string Llave { get; set; } = string.Empty;

    /// <summary>Módulos a los que se les aceptan tokens de la llave común.</summary>
    public List<string> Modulos { get; set; } = [];

    public bool Activa => Llave.Length > 0;

}
