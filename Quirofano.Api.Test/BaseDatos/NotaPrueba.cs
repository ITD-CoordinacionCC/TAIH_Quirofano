using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de la nota postoperatoria (QX-09), cada escenario con la suya, en la sala
/// SALA-T12. Todas tienen de equipo a un cirujano y a un anestesiólogo; las terminadas, su conteo
/// correcto (QX-07.6).
/// </summary>
public static class NotaPrueba
{
    public const string Sala = "SALA-T12";

    public const string Terminada = "QX-T-0901";
    public const string TerminadaSinPiezas = "QX-T-0902";
    public const string EnCurso = "QX-T-0903";

    /// <summary>Terminada: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-0904";

    /// <summary>Terminada: se registra dos veces (QX-09.3).</summary>
    public const string DosVeces = "QX-T-0905";

    public const string ExpedienteCaido = "QX-T-0906";

    /// <summary>Terminada: el guardado falla a mitad (rollback).</summary>
    public const string Rollback = "QX-T-0907";

    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000000901";
    public const string NombreCirujano = "Cirujano de la nota";
    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-000000000902";
    public const string Diagnostico = "Apendicitis aguda";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de la nota', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, coalesce(v.paciente::uuid, gen_random_uuid()), p.id,
               '{Diagnostico}', 'K35.8', 'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Terminada}', NULL), ('{TerminadaSinPiezas}', NULL), ('{EnCurso}', NULL), ('{SinCambios}', NULL),
                     ('{DosVeces}', NULL), ('{ExpedienteCaido}', '{ModulosFalsos.PacienteDocumentoCaido}'),
                     ('{Rollback}', NULL)) AS v (folio, paciente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-09T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-09T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES ('{Terminada}', 'TERMINADA', 0), ('{TerminadaSinPiezas}', 'TERMINADA', 1), ('{EnCurso}', 'EN_CURSO', 2),
                     ('{SinCambios}', 'TERMINADA', 3), ('{DosVeces}', 'TERMINADA', 4), ('{ExpedienteCaido}', 'TERMINADA', 5),
                     ('{Rollback}', 'TERMINADA', 6)) AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{CirujanoUuid}', 'CIRUJANO', '{NombreCirujano}'),
                           ('{AnestesiologoUuid}', 'ANESTESIOLOGO', 'Anestesiólogo de la nota')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-09%';
        INSERT INTO conteos_quirurgicos (cirugia_id, gasas_entregadas, gasas_contadas, instrumental_entregado,
            instrumental_contado, instrumental_no_utilizado, responsable, registrado_en)
        SELECT c.id, 20, 20, 40, 40, 6, 'prueba-conteo', '2026-12-09T23:30:00'
        FROM cirugias c
        WHERE c.folio LIKE 'QX-T-09%' AND c.estado = 'TERMINADA';
        """;
}
