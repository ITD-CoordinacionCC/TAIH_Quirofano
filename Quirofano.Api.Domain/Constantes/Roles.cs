namespace Quirofano.Api.Domain.Constantes;

public static class Roles
{
    public const string Jefe = "QX_JEFE";
    public const string Cirujano = "QX_CIRUJANO";
    public const string Anestesiologo = "QX_ANESTESIOLOGO";
    public const string Enfermeria = "QX_ENFERMERIA";
    public const string Apoyo = "QX_APOYO";
    public const string Limpieza = "QX_LIMPIEZA";
    public const string Servicio = "SERVICIO";

    public static readonly List<string> Personal = [Jefe, Cirujano, Anestesiologo, Enfermeria, Apoyo, Limpieza];

    /// <summary>Roles que registran salas y cambian su estado (QX-01, equipo.md "Roles").</summary>
    public static readonly List<string> AdministranSalas = [Jefe, Cirujano, Anestesiologo];

    /// <summary>Roles que ven las solicitudes pendientes y las rechazan (QX-02.5, equipo.md "Roles").</summary>
    public static readonly List<string> GestionanSolicitudes = [Jefe, Cirujano];

    /// <summary>Roles que programan una solicitud (QX-03, equipo.md "Roles").</summary>
    public static readonly List<string> ProgramanCirugias = [Cirujano];

    /// <summary>Enfermería quirúrgica (la circulante) aplica la cirugía segura y termina la cirugía (QX-07, equipo.md "Roles").</summary>
    public static readonly List<string> AplicanCirugiaSegura = [Enfermeria];

    /// <summary>La circulante entrega al paciente a Piso (QX-13, equipo.md "Roles").</summary>
    public static readonly List<string> EntreganPaciente = [Enfermeria];

    /// <summary>El anestesiólogo registra la anestesia (QX-08, equipo.md "Roles").</summary>
    public static readonly List<string> RegistranAnestesia = [Anestesiologo];

    /// <summary>El cirujano registra la nota postoperatoria (QX-09, equipo.md "Roles").</summary>
    public static readonly List<string> RegistranNotaPostoperatoria = [Cirujano];

    /// <summary>El jefe de quirófano reprograma, suspende o cancela (QX-04, equipo.md "Roles").</summary>
    public static readonly List<string> ModificanProgramacion = [Jefe];

    /// <summary>El anestesiólogo pide sangre durante la cirugía (QX-11, equipo.md "Roles").</summary>
    public static readonly List<string> PidenSangre = [Anestesiologo];

    /// <summary>QX-22: los medicamentos a Farmacia los pide el anestesiólogo.</summary>
    public static readonly List<string> PidenMedicamentos = [Anestesiologo];

    /// <summary>QX-14: las incidencias las registra el equipo quirúrgico.</summary>
    public static readonly List<string> RegistranIncidencias = [Cirujano, Anestesiologo, Enfermeria, Apoyo];

    /// <summary>El cirujano pide estudios de imagen durante la cirugía (QX-12, equipo.md "Roles").</summary>
    public static readonly List<string> PidenEstudiosImagen = [Cirujano];

    /// <summary>La circulante (enfermería) registra los consumos de la cirugía (QX-10, equipo.md "Roles").</summary>
    public static readonly List<string> RegistranConsumos = [Enfermeria];

    /// <summary>El jefe de quirófano asigna el equipo quirúrgico (QX-05) y al encargado de la verificación (QX-06.1), equipo.md "Roles".</summary>
    public static readonly List<string> AsignanEquipo = [Jefe];

    /// <summary>La verificación la hace enfermería o anestesiología si es la encargada; el jefe la consulta (QX-06).</summary>
    public static readonly List<string> RealizanVerificacion = [Enfermeria, Anestesiologo];

    public static readonly List<string> ConsultanVerificacion = [Jefe, Enfermeria, Anestesiologo];

    /// <summary>La bitácora la llevan el jefe, enfermería (esterilización) y limpieza (QX-15, equipo.md "Roles").</summary>
    public static readonly List<string> RegistranBitacora = [Jefe, Enfermeria, Limpieza];

    /// <summary>El jefe de quirófano pide la reposición a Almacén (QX-18, equipo.md "Roles").</summary>
    public static readonly List<string> PidenReposicion = [Jefe];
}
