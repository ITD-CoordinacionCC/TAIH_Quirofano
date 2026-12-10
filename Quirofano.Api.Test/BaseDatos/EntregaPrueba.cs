using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de la entrega a Piso (QX-13), cada escenario con la suya, en la sala
/// SALA-T13. Todas tienen de equipo a una circulante y a un cirujano.
/// </summary>
public static class EntregaPrueba
{
    public const string Sala = "SALA-T13";

    public const string ConReserva = "QX-T-1301";

    /// <summary>Paciente ya hospitalizado: sin reserva de cama (ENV-014).</summary>
    public const string SinReserva = "QX-T-1302";

    public const string ReservaNoExiste = "QX-T-1303";
    public const string ReservaRechazada = "QX-T-1304";
    public const string PisoCaido = "QX-T-1305";
    public const string EnCurso = "QX-T-1306";

    /// <summary>Terminada: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-1307";

    /// <summary>Terminada: se entrega dos veces.</summary>
    public const string DosVeces = "QX-T-1308";

    public const string CirculanteUuid = "0193a5b0-0000-7000-8000-000000001301";
    public const string NombreCirculante = "Circulante de la entrega";
    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000001302";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de la entrega', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, coalesce(v.paciente::uuid, gen_random_uuid()), p.id,
               'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ConReserva}', NULL), ('{SinReserva}', NULL), ('{ReservaNoExiste}', NULL), ('{ReservaRechazada}', NULL),
                     ('{PisoCaido}', '{ModulosFalsos.PacienteEntregaCaida}'), ('{EnCurso}', NULL), ('{SinCambios}', NULL),
                     ('{DosVeces}', NULL)) AS v (folio, paciente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, folio_reserva_cama)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-09T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-09T00:00:00'::timestamp + make_interval(hours => v.hora + 1),
               v.reserva
        FROM (VALUES
            ('{ConReserva}', 'TERMINADA', 0, 'PH-RC-{ConReserva}'), ('{SinReserva}', 'TERMINADA', 1, NULL),
            ('{ReservaNoExiste}', 'TERMINADA', 2, '{ModulosFalsos.ReservaNoExiste}'),
            ('{ReservaRechazada}', 'TERMINADA', 3, '{ModulosFalsos.ReservaRechazada}'),
            ('{PisoCaido}', 'TERMINADA', 4, 'PH-RC-{PisoCaido}'), ('{EnCurso}', 'EN_CURSO', 5, 'PH-RC-{EnCurso}'),
            ('{SinCambios}', 'TERMINADA', 6, 'PH-RC-{SinCambios}'), ('{DosVeces}', 'TERMINADA', 7, 'PH-RC-{DosVeces}')
        ) AS v (folio, estado, hora, reserva)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{CirculanteUuid}', 'CIRCULANTE', '{NombreCirculante}'),
                           ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano de la entrega')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-13%';
        """;
}
