namespace Quirofano.Web.Models;

/// <summary>La ficha de una cirugía (QX-19): sus datos, su avance y los folios de los otros módulos.</summary>
public sealed record FichaCirugiaModel(
    string FolioCirugia,
    Guid PacienteUuid,
    string ClaveSala,
    string Procedimiento,
    string TipoCirugia,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string Estado,
    string? Motivo,
    AvanceCirugiaModel Avance,
    FoliosCirugiaModel Folios)
{
    /// <summary>El color de Bootstrap de la etiqueta del estado.</summary>
    public string Color => Constantes.ColoresEstado.GetValueOrDefault(Estado, "secondary");

    /// <summary>El motivo para leerse; null si la cirugía no está suspendida ni cancelada.</summary>
    public string? TextoMotivo => Motivo is null ? null : Constantes.TextosMotivo.GetValueOrDefault(Motivo, Motivo);

    /// <summary>"2026-12-10 22:00 a 23:00".</summary>
    public string Horario => FormattableString.Invariant($"{InicioProgramado:yyyy-MM-dd HH:mm} a {FinProgramado:HH:mm}");
}

public sealed record AvanceCirugiaModel(
    List<string> RolesEquipo,
    string? Encargado,
    string? ResultadoVerificacion,
    List<string> Fases,
    bool ConteoRegistrado,
    bool AnestesiaRegistrada,
    bool NotaRegistrada,
    bool EntregaRegistrada);

public sealed record FoliosCirugiaModel(
    string FolioSolicitud,
    string ModuloOrigen,
    string FolioReferencia,
    string? FolioReservaCama,
    string? FolioIngreso,
    List<string> Sangre,
    List<string> Despachos,
    List<string> EstudiosImagen,
    string? DocumentoNotaPostoperatoria,
    string? DocumentoNotaAnestesica,
    List<string> DocumentosIncidencias);
