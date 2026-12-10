namespace Quirofano.Api.Domain.Constantes;

/// <summary>Programa quirúrgico del día (QX-19, REC-002, REC-004 y REC-006).</summary>
public static class ProgramaQuirurgico
{
    /// <summary>La fecha va como yyyy-MM-dd en el query string.</summary>
    public const string FormatoFecha = "yyyy-MM-dd";

    /// <summary>Módulos con cuenta de servicio que consultan el programa: Farmacia, Almacén y Trabajo Social.</summary>
    public static readonly List<string> ModulosQueConsultan = ["FAR", "ALM", "TS"];
}
