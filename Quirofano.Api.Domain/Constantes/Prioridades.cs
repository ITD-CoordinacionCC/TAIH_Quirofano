namespace Quirofano.Api.Domain.Constantes;

/// <summary>
/// Árbol de decisión de la prioridad de una cirugía (QX-21.1). El nivel 1 es el más alto. Primero
/// decide el tipo de cirugía; dentro de cada tipo va antes la paciente embarazada y después el
/// menor de edad o el adulto mayor. Una edad o un embarazo en null cuentan como "sin dato" (REC-005).
/// </summary>
public static class Prioridades
{
    /// <summary>Menos de 18 años: menor de edad.</summary>
    public const int EdadMenor = 18;

    /// <summary>65 años o más: adulto mayor.</summary>
    public const int EdadMayor = 65;

    /// <summary>Nivel de cada hoja; dentro de urgentes y electivas, embarazada, vulnerable y otro van seguidos.</summary>
    public const int NivelEmergenciaEmbarazada = 1;
    public const int NivelEmergencia = 2;
    public const int NivelUrgente = 3;
    public const int NivelElectiva = 6;

    public const string EmergenciaEmbarazada = "Emergencia con paciente embarazada";
    public const string Emergencia = "Emergencia";
    public const string UrgenteEmbarazada = "Urgente con paciente embarazada";
    public const string UrgenteVulnerable = "Urgente con paciente menor de edad o adulto mayor";
    public const string Urgente = "Urgente";
    public const string ElectivaEmbarazada = "Electiva con paciente embarazada";
    public const string ElectivaVulnerable = "Electiva con paciente menor de edad o adulto mayor";
    public const string Electiva = "Electiva";
}
