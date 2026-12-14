namespace Quirofano.Api.Domain.POCOS;

/// <summary>Los datos de una cirugía para su ficha (QX-19), sin contenido clínico.</summary>
public sealed class FichaDeCirugia
{
    public string Folio { get; init; } = string.Empty;

    public Guid PacienteUuid { get; init; }

    public string ClaveSala { get; init; } = string.Empty;

    public string Procedimiento { get; init; } = string.Empty;

    public string TipoCirugia { get; init; } = string.Empty;

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }

    public string Estado { get; init; } = string.Empty;

    public string? MotivoCancelacion { get; init; }

    public string? MotivoSuspension { get; init; }

    public string? Encargado { get; init; }

    public string? ResultadoVerificacion { get; init; }

    public bool ConteoRegistrado { get; init; }

    public bool AnestesiaRegistrada { get; init; }

    public bool NotaRegistrada { get; init; }

    public string FolioSolicitud { get; init; } = string.Empty;

    public string ModuloOrigen { get; init; } = string.Empty;

    public string FolioReferencia { get; init; } = string.Empty;

    public string? FolioReservaCama { get; init; }

    public string? FolioIngreso { get; init; }

    public string? DocumentoNota { get; init; }

    public string? DocumentoAnestesia { get; init; }

    /// <summary>Se llenan con las listas de la cirugía.</summary>
    public List<string> RolesEquipo { get; set; } = [];

    public List<string> Fases { get; set; } = [];

    public List<string> Sangre { get; set; } = [];

    public List<string> Despachos { get; set; } = [];

    public List<string> EstudiosImagen { get; set; } = [];

    public List<string> DocumentosIncidencias { get; set; } = [];
}
