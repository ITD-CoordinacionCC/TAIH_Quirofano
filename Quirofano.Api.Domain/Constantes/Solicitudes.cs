namespace Quirofano.Api.Domain.Constantes;

/// <summary>Catálogos de la solicitud de cirugía (REC-001, REC-005 y REC-008).</summary>
public static class Solicitudes
{
    public const string Solicitada = "SOLICITADA";
    public const string Programada = "PROGRAMADA";
    public const string Rechazada = "RECHAZADA";
    public const string Cancelada = "CANCELADA";

    /// <summary>Solicitudes que siguen vivas: con ellas se empalma una nueva (QX-02.2).</summary>
    public static readonly List<string> EstadosActivos = [Solicitada, Programada];

    public const string Electiva = "ELECTIVA";
    public const string Urgente = "URGENTE";
    public const string Emergencia = "EMERGENCIA";

    public static readonly List<string> TiposCirugia = [Electiva, Urgente, Emergencia];

    /// <summary>Módulos que mandan solicitudes. Piso usa PH o HOS (CONTRATO-HOSPITAL v0.2).</summary>
    public static readonly List<string> ModulosOrigen = ["CE", "URG", "PH", "HOS"];

    public static readonly List<string> CodigosPiso = ["PH", "HOS"];

    /// <summary>Catálogo de componentes de Banco de Sangre (REC-005).</summary>
    public static readonly List<string> ComponentesSangre =
        ["ERITROCITOS", "PLASMA_FRESCO_CONGELADO", "PLAQUETAS", "CRIOPRECIPITADO"];

    /// <summary>Nombres de REC-001 que se siguen aceptando y se convierten al catálogo de Banco de Sangre.</summary>
    public static readonly Dictionary<string, string> ComponentesAnteriores = new()
    {
        ["CONCENTRADO_ERITROCITARIO"] = "ERITROCITOS",
        ["CONCENTRADO_PLAQUETARIO"] = "PLAQUETAS",
    };

    public const int EdadMaxima = 130;
    public const int UnidadesMaximas = 20;
    public const string PrefijoFolio = "QX-SOL";
}
