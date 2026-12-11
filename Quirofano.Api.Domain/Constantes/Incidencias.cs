namespace Quirofano.Api.Domain.Constantes;

/// <summary>Incidencias y eventos adversos de una cirugía (QX-14, ENV-002).</summary>
public static class Incidencias
{
    public const string TipoDocumento = "INCIDENCIA_QUIRURGICA";
    public const string SufijoFolio = "-INC-";

    /// <summary>Tipos acordados en ENV-002. Iguales al CHECK de incidencias_cirugia.tipo.</summary>
    public static readonly List<string> Tipos =
        ["EVENTO_ADVERSO", "EVENTO_CENTINELA", "CUASIFALLA", "FALLA_EQUIPO", "SUSPENSION", "OTRA"];
}
