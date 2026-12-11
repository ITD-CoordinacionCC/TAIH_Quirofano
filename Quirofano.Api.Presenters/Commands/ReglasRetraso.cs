using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas para hacer lugar a una emergencia en una sala ocupada (QX-21.2, QX-21.3 y QX-21.5).</summary>
public static class ReglasRetraso
{
    /// <summary>
    /// Las cirugías de la sala que hay que recorrer para que entre la emergencia; null si choca con
    /// una que no se puede retrasar. Solo se recorre una cirugía programada (no en preparación ni en
    /// curso, QX-21.5) y de menor prioridad que la emergencia. Se revisan en orden de inicio: cada
    /// una se queda en su horario o pasa al primer hueco en que no choca con la sala ni con otra
    /// cirugía de alguien de su equipo (QX-21.3). Las demás de la sala no se mueven.
    /// </summary>
    public static List<RetrasoCirugia>? Planear(
        Intervalo emergencia, Prioridad prioridad, List<CirugiaEnAgenda> agenda, List<CompromisoEquipo> compromisos)
    {
        var movibles = agenda.Where(c => SePuedeRetrasar(c, prioridad))
            .OrderBy(c => c.InicioProgramado).ThenBy(c => c.Id).ToList();
        var ocupadas = agenda.Except(movibles).Select(c => new Intervalo(c.InicioProgramado, c.FinProgramado)).ToList();
        if (ocupadas.Exists(emergencia.Traslapa))
        {
            return null;
        }

        ocupadas.Add(emergencia);
        var retrasos = new List<RetrasoCirugia>();
        foreach (var cirugia in movibles)
        {
            var duracion = cirugia.FinProgramado - cirugia.InicioProgramado;
            var equipo = compromisos.Where(k => k.CirugiaId == cirugia.Id).Select(k => new Intervalo(k.InicioProgramado, k.FinProgramado));
            var inicio = PrimerHueco(cirugia.InicioProgramado, duracion, [.. ocupadas, .. equipo]);
            ocupadas.Add(new Intervalo(inicio, inicio + duracion));
            if (inicio != cirugia.InicioProgramado)
            {
                retrasos.Add(new RetrasoCirugia(cirugia.Id, cirugia.Folio, inicio, inicio + duracion));
            }
        }

        return retrasos;
    }

    private static bool SePuedeRetrasar(CirugiaEnAgenda cirugia, Prioridad emergencia) =>
        cirugia.Estado == EstadosCirugia.Programada
        && ArbolPrioridad.Calcular(new DatosPrioridad(cirugia.TipoCirugia, cirugia.EdadPaciente, cirugia.PacienteEmbarazada)).Nivel
            > emergencia.Nivel;

    /// <summary>El primer inicio, desde el original, en que la cirugía no choca con nada: salta al fin del choque que termina más tarde.</summary>
    private static DateTime PrimerHueco(DateTime inicio, TimeSpan duracion, List<Intervalo> ocupadas)
    {
        var choque = Choque(inicio, duracion, ocupadas);
        while (choque is not null)
        {
            inicio = choque.Fin;
            choque = Choque(inicio, duracion, ocupadas);
        }

        return inicio;
    }

    private static Intervalo? Choque(DateTime inicio, TimeSpan duracion, List<Intervalo> ocupadas) =>
        ocupadas.Where(new Intervalo(inicio, inicio + duracion).Traslapa).MaxBy(o => o.Fin);
}
