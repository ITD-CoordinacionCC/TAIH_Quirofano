namespace Quirofano.Api.Domain.Constantes;

/// <summary>Estudios de imagen durante la cirugía (QX-12, ENV-016 y ENV-017).</summary>
public static class EstudiosImagen
{
    public const string Fluoroscopia = "FLUOROSCOPIA";
    public const string RadiografiaPortatil = "RADIOGRAFIA_PORTATIL";

    public static readonly List<string> Catalogo = [Fluoroscopia, RadiografiaPortatil];

    /// <summary>"Durante la cirugía": mientras se prepara o está en curso.</summary>
    public static readonly List<string> EstadosQuePermitenPedir = [EstadosCirugia.EnPreparacion, EstadosCirugia.EnCurso];

    public const string Prioridad = "URGENTE";

    public const int IndicacionesMaximas = 250;

    /// <summary>Folio de Imagenología: el que dan ellos, de hasta 40 caracteres.</summary>
    public const int FolioMaximo = 40;

    /// <summary>ENV-016 acordado: las indicaciones empiezan con la sala. {0}: la sala; {1}: lo que escribió el cirujano.</summary>
    public const string FormatoIndicaciones = "Sala {0}. {1}";
}
