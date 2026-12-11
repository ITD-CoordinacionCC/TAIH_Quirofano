using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de las incidencias (QX-14), cada escenario con la suya, en la sala SALA-INC.
/// Todas tienen de equipo a un cirujano y a un ayudante.
/// </summary>
public static class IncidenciasPrueba
{
    public const string Sala = "SALA-INC";

    public const string EnCurso = "QX-T-1401";
    public const string Suspendida = "QX-T-1402";
    public const string Terminada = "QX-T-1403";

    /// <summary>Los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-1404";

    /// <summary>Expediente no recibe sus documentos.</summary>
    public const string ExpedienteNoRecibe = "QX-T-1405";

    /// <summary>Se le registran dos incidencias.</summary>
    public const string DosIncidencias = "QX-T-1406";

    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000001401";
    public const string AyudanteUuid = "0193a5b0-0000-7000-8000-000000001402";
    public const string FueraDelEquipoUuid = "0193a5b0-0000-7000-8000-000000001499";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de las incidencias', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, coalesce(v.paciente::uuid, gen_random_uuid()), p.id,
               'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{EnCurso}', NULL), ('{Suspendida}', NULL), ('{Terminada}', NULL), ('{SinCambios}', NULL),
                     ('{ExpedienteNoRecibe}', '{ModulosFalsos.PacienteDocumentoCaido}'), ('{DosIncidencias}', NULL)) AS v (folio, paciente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2027-05-01T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2027-05-01T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES ('{EnCurso}', 'EN_CURSO', 0), ('{Suspendida}', 'SUSPENDIDA', 1), ('{Terminada}', 'TERMINADA', 2),
                     ('{SinCambios}', 'EN_CURSO', 3), ('{ExpedienteNoRecibe}', 'EN_CURSO', 4),
                     ('{DosIncidencias}', 'EN_CURSO', 5)) AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano de las incidencias'),
                           ('{AyudanteUuid}', 'AYUDANTE', 'Ayudante de las incidencias')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-14%';
        """;
}
