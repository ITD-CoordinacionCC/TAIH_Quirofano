namespace Quirofano.Api.Domain.POCOS;

/// <summary>La otra cirugía en la que ya está la persona en el mismo horario (QX-05.3).</summary>
public sealed class EmpalmePersonal
{
    public string Folio { get; init; } = string.Empty;

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }
}
