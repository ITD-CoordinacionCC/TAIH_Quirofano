using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de la verificación preoperatoria (QX-06). Cada escenario usa su propia
/// cirugía, con su paciente y su sangre, en su propio horario de la sala SALA-T08.
/// </summary>
public static class VerificacionPrueba
{
    public const string Sala = "SALA-T08";

    public const string Apta = "QX-T-0601";
    public const string PuntoFallido = "QX-T-0602";
    public const string SinIdentidad = "QX-T-0603";
    public const string SinExpediente = "QX-T-0604";
    public const string IdentidadCaida = "QX-T-0605";
    public const string ExpedienteCaido = "QX-T-0606";
    public const string DisponibilidadCaida = "QX-T-0607";
    public const string CaidaConPuntoFallido = "QX-T-0608";
    public const string SinSangre = "QX-T-0609";
    public const string SangreEnCero = "QX-T-0610";
    public const string SinGrupo = "QX-T-0611";
    public const string EnCurso = "QX-T-0612";
    public const string Suspendida = "QX-T-0613";

    /// <summary>Programada, con encargado: rechazos y consulta de los otros módulos; nunca cambia.</summary>
    public const string SinCambios = "QX-T-0614";

    /// <summary>Programada, sin encargado.</summary>
    public const string SinEncargado = "QX-T-0615";

    /// <summary>Programada, sin encargado: se le asigna (QX-06.1).</summary>
    public const string ParaAsignar = "QX-T-0616";

    /// <summary>Programada, sin encargado: asignaciones inválidas.</summary>
    public const string EncargadoInvalido = "QX-T-0617";

    /// <summary>Programada, con encargado y un punto fallido: falla a mitad del guardado (rollback).</summary>
    public const string Rollback = "QX-T-0618";

    /// <summary>Programada, con encargado: el jefe cambia al encargado mientras responden los otros módulos.</summary>
    public const string CambiaDuranteLaConsulta = "QX-T-0619";

    public static readonly string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de verificación', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, coalesce(v.paciente::uuid, gen_random_uuid()), p.id,
               'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', v.componente IS NOT NULL, v.componente,
               CASE WHEN v.componente IS NULL THEN NULL ELSE 2 END, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES
            ('{Apta}', NULL, 'ERITROCITOS'),
            ('{PuntoFallido}', NULL, NULL),
            ('{SinIdentidad}', '{ModulosFalsos.PacienteSinIdentidad}', NULL),
            ('{SinExpediente}', '{ModulosFalsos.PacienteSinExpediente}', NULL),
            ('{IdentidadCaida}', '{ModulosFalsos.PacienteIdentidadCaida}', NULL),
            ('{ExpedienteCaido}', '{ModulosFalsos.PacienteExpedienteCaido}', NULL),
            ('{DisponibilidadCaida}', '{ModulosFalsos.PacienteDisponibilidadCaida}', 'PLAQUETAS'),
            ('{CaidaConPuntoFallido}', '{ModulosFalsos.PacienteIdentidadCaida}', NULL),
            ('{SinSangre}', NULL, NULL),
            ('{SangreEnCero}', '{ModulosFalsos.PacienteGrupoSinSangre}', 'ERITROCITOS'),
            ('{SinGrupo}', '{ModulosFalsos.PacienteSinGrupo}', 'PLASMA_FRESCO_CONGELADO'),
            ('{EnCurso}', NULL, NULL),
            ('{Suspendida}', NULL, NULL),
            ('{SinCambios}', NULL, 'ERITROCITOS'),
            ('{SinEncargado}', NULL, NULL),
            ('{ParaAsignar}', NULL, NULL),
            ('{EncargadoInvalido}', NULL, NULL),
            ('{Rollback}', NULL, NULL),
            ('{CambiaDuranteLaConsulta}', NULL, NULL)
        ) AS v (folio, paciente, componente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, encargado_verificacion)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-24T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-24T00:00:00'::timestamp + make_interval(hours => v.hora + 1),
               CASE WHEN v.con_encargado THEN '{TokenSeguridad.Personal(CuentasPrueba.VerificacionEnfermeria)}' END
        FROM (VALUES
            ('{Apta}', 'PROGRAMADA', 0, true), ('{PuntoFallido}', 'PROGRAMADA', 1, true),
            ('{SinIdentidad}', 'PROGRAMADA', 2, true), ('{SinExpediente}', 'PROGRAMADA', 3, true),
            ('{IdentidadCaida}', 'PROGRAMADA', 4, true), ('{ExpedienteCaido}', 'PROGRAMADA', 5, true),
            ('{DisponibilidadCaida}', 'PROGRAMADA', 6, true), ('{CaidaConPuntoFallido}', 'PROGRAMADA', 7, true),
            ('{SinSangre}', 'PROGRAMADA', 8, true), ('{SangreEnCero}', 'PROGRAMADA', 9, true),
            ('{SinGrupo}', 'PROGRAMADA', 10, true), ('{EnCurso}', 'EN_CURSO', 11, true),
            ('{Suspendida}', 'SUSPENDIDA', 12, true), ('{SinCambios}', 'PROGRAMADA', 13, true),
            ('{SinEncargado}', 'PROGRAMADA', 14, false), ('{ParaAsignar}', 'PROGRAMADA', 15, false),
            ('{EncargadoInvalido}', 'PROGRAMADA', 16, false), ('{Rollback}', 'PROGRAMADA', 17, true),
            ('{CambiaDuranteLaConsulta}', 'PROGRAMADA', 18, true)
        ) AS v (folio, estado, hora, con_encargado)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, i.persona::uuid, i.rol, i.nombre
        FROM cirugias c JOIN salas sa ON sa.id = c.sala_id AND sa.clave_sala = '{Sala}'
        CROSS JOIN (VALUES
            ('{TokenSeguridad.Personal(CuentasPrueba.Cirujano)}', 'CIRUJANO', 'Cirujano de prueba'),
            ('{TokenSeguridad.Personal(CuentasPrueba.VerificacionEnfermeria)}', 'CIRCULANTE', 'Circulante de prueba'),
            ('{TokenSeguridad.Personal(CuentasPrueba.VerificacionAnestesia)}', 'ANESTESIOLOGO', 'Anestesiólogo de prueba'),
            ('{TokenSeguridad.Personal(CuentasPrueba.SalasEnfermeria)}', 'INSTRUMENTISTA', 'Instrumentista de prueba')
        ) AS i (persona, rol, nombre);
        """;
}
