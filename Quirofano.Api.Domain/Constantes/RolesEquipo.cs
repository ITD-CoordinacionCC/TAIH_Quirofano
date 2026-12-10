namespace Quirofano.Api.Domain.Constantes;

/// <summary>Roles del equipo quirúrgico (QX-05.1).</summary>
public static class RolesEquipo
{
    public const string Cirujano = "CIRUJANO";
    public const string Ayudante = "AYUDANTE";
    public const string Anestesiologo = "ANESTESIOLOGO";
    public const string Instrumentista = "INSTRUMENTISTA";
    public const string Circulante = "CIRCULANTE";
    public const string Residente = "RESIDENTE";
    public const string Perfusionista = "PERFUSIONISTA";

    public static readonly List<string> Todos = [Cirujano, Ayudante, Anestesiologo, Instrumentista, Circulante, Residente, Perfusionista];

    /// <summary>Estados de la cirugía en los que se puede cambiar el equipo (QX-C.4: no si terminó, se suspendió o se canceló).</summary>
    public static readonly List<string> EstadosQuePermitenAsignar =
        [EstadosCirugia.Programada, EstadosCirugia.EnPreparacion, EstadosCirugia.EnCurso];
}
