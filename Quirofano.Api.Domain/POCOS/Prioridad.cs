namespace Quirofano.Api.Domain.POCOS;

/// <summary>Lo que el árbol de prioridades pregunta de una cirugía (QX-21.1).</summary>
public sealed record DatosPrioridad(string TipoCirugia, short? EdadPaciente, bool? PacienteEmbarazada);

/// <summary>La hoja del árbol: el nivel (1 es el más alto) y el criterio que lo decidió.</summary>
public sealed record Prioridad(int Nivel, string Criterio);
