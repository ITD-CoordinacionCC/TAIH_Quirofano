using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba del registro anestésico (QX-08), cada escenario con la suya, en la sala
/// SALA-T09. Todas tienen de equipo a un anestesiólogo y a un cirujano.
/// </summary>
public static class AnestesiaPrueba
{
    public const string Sala = "SALA-T09";

    public const string EnCurso = "QX-T-0801";
    public const string Terminada = "QX-T-0802";
    public const string Programada = "QX-T-0803";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-0804";

    /// <summary>En curso: se registra dos veces (QX-08.3).</summary>
    public const string DosVeces = "QX-T-0805";

    public const string ExpedienteCaido = "QX-T-0806";

    /// <summary>En curso: el guardado falla a mitad (rollback).</summary>
    public const string Rollback = "QX-T-0807";

    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-000000000801";
    public const string NombreAnestesiologo = "Anestesiólogo de prueba";
    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000000802";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de la anestesia', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, coalesce(v.paciente::uuid, gen_random_uuid()), p.id,
               'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{EnCurso}', NULL), ('{Terminada}', NULL), ('{Programada}', NULL), ('{SinCambios}', NULL),
                     ('{DosVeces}', NULL), ('{ExpedienteCaido}', '{ModulosFalsos.PacienteDocumentoCaido}'),
                     ('{Rollback}', NULL)) AS v (folio, paciente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-10T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-10T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES ('{EnCurso}', 'EN_CURSO', 0), ('{Terminada}', 'TERMINADA', 1), ('{Programada}', 'PROGRAMADA', 2),
                     ('{SinCambios}', 'EN_CURSO', 3), ('{DosVeces}', 'EN_PREPARACION', 4), ('{ExpedienteCaido}', 'EN_CURSO', 5),
                     ('{Rollback}', 'EN_CURSO', 6)) AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{AnestesiologoUuid}', 'ANESTESIOLOGO', '{NombreAnestesiologo}'),
                           ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano de la anestesia')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-08%';
        """;
}
