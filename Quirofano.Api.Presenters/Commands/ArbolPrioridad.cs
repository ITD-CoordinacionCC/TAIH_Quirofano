using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>
/// QX-21.1: árbol de decisión que calcula la prioridad de una cirugía. Cada nodo hace una pregunta
/// sobre el tipo de cirugía o el paciente y baja por el sí o por el no hasta una hoja con el nivel
/// (1 es el más alto) y el criterio. Un dato en null responde que no, así que sin edad ni embarazo
/// decide solo el tipo de cirugía (REC-005).
/// </summary>
public static class ArbolPrioridad
{
    private static readonly Nodo Raiz = new Pregunta(
        d => d.TipoCirugia == Solicitudes.Emergencia,
        Si: new Pregunta(
            EsEmbarazada,
            new Hoja(Prioridades.NivelEmergenciaEmbarazada, Prioridades.EmergenciaEmbarazada),
            new Hoja(Prioridades.NivelEmergencia, Prioridades.Emergencia)),
        No: new Pregunta(
            d => d.TipoCirugia == Solicitudes.Urgente,
            Si: PorPaciente(Prioridades.NivelUrgente, Prioridades.UrgenteEmbarazada, Prioridades.UrgenteVulnerable, Prioridades.Urgente),
            No: PorPaciente(Prioridades.NivelElectiva, Prioridades.ElectivaEmbarazada, Prioridades.ElectivaVulnerable, Prioridades.Electiva)));

    public static Prioridad Calcular(DatosPrioridad datos) => Evaluar(Raiz, datos);

    private static Prioridad Evaluar(Nodo nodo, DatosPrioridad datos) => nodo switch
    {
        Pregunta pregunta => Evaluar(pregunta.Condicion(datos) ? pregunta.Si : pregunta.No, datos),
        _ => ((Hoja)nodo).Prioridad,
    };

    /// <summary>Dentro de un tipo: embarazada, después menor de edad o adulto mayor, después los demás.</summary>
    private static Pregunta PorPaciente(int nivel, string embarazada, string vulnerable, string otro) =>
        new(EsEmbarazada,
            new Hoja(nivel, embarazada),
            new Pregunta(EsVulnerable, new Hoja(nivel + 1, vulnerable), new Hoja(nivel + 2, otro)));

    private static bool EsEmbarazada(DatosPrioridad datos) => datos.PacienteEmbarazada == true;

    private static bool EsVulnerable(DatosPrioridad datos) =>
        datos.EdadPaciente is < Prioridades.EdadMenor or >= Prioridades.EdadMayor;

    private abstract record Nodo;

    private sealed record Pregunta(Func<DatosPrioridad, bool> Condicion, Nodo Si, Nodo No) : Nodo;

    private sealed record Hoja(int Nivel, string Criterio) : Nodo
    {
        public Prioridad Prioridad => new(Nivel, Criterio);
    }
}
