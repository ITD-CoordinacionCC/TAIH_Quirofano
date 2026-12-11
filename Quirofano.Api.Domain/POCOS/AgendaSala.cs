namespace Quirofano.Api.Domain.POCOS;

/// <summary>Un horario de inicio a fin, sin incluir el fin: una cirugía que termina a las 10 no choca con la que empieza a las 10.</summary>
public sealed record Intervalo(DateTime Inicio, DateTime Fin)
{
    public bool Traslapa(Intervalo otro) => Inicio < otro.Fin && otro.Inicio < Fin;
}

/// <summary>La sala donde queda una cirugía: la elegida o, si está ocupada ante una emergencia, otra libre (QX-21.2).</summary>
public sealed class SalaDestino
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string ClaveSala { get; init; } = string.Empty;
}

/// <summary>Dónde entra la cirugía y qué cirugías se recorren para ello; Retrasos va en null si no hay forma de que entre.</summary>
public sealed record LugarCirugia(SalaDestino Sala, List<RetrasoCirugia>? Retrasos);

/// <summary>Una cirugía activa de la sala donde entra la emergencia, con lo que decide su prioridad (QX-21.2).</summary>
public sealed class CirugiaEnAgenda
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }

    public string TipoCirugia { get; init; } = string.Empty;

    public short? EdadPaciente { get; init; }

    public bool? PacienteEmbarazada { get; init; }
}

/// <summary>Las cirugías activas de una sala, desde la hora de la emergencia.</summary>
public sealed record AgendaDeSala(long SalaId, List<CirugiaEnAgenda> Cirugias);

/// <summary>Otra cirugía, en otra sala, de alguien del equipo de una cirugía de la agenda (QX-21.3).</summary>
public sealed class CompromisoEquipo
{
    /// <summary>Interno: la cirugía de la agenda cuyo equipo tiene este compromiso.</summary>
    public long CirugiaId { get; init; }

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }
}

/// <summary>Una cirugía que se recorre por la emergencia, con su nuevo horario (QX-21.2 y QX-21.3).</summary>
public sealed record RetrasoCirugia(long CirugiaId, string Folio, DateTime InicioProgramado, DateTime FinProgramado);
