namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página del programa del día (QX-19); el 2026-12-28 solo lo usan estas.</summary>
public static class ProgramaDiaWebPrueba
{
    public const string Fecha = "2026-12-28";
    public const string SalaA = "SALA-WD19";
    public const string SalaB = "SALA-WE19";

    /// <summary>09:00 en SALA-WD19, programada.</summary>
    public const string Primera = "QX-W-1901";

    /// <summary>11:00 en SALA-WE19, suspendida.</summary>
    public const string Suspendida = "QX-W-1902";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaA}', 'Sala web A del programa', 'GENERAL', 'DISPONIBLE'),
            ('{SalaB}', 'Sala web B del programa', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Apendicitis aguda', 'K35.8',
               v.tipo, false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Primera}', 'ELECTIVA'), ('{Suspendida}', 'URGENTE')) AS v (folio, tipo)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{Primera}', '{SalaA}', 'PROGRAMADA', '2026-12-28T09:00:00'),
                     ('{Suspendida}', '{SalaB}', 'SUSPENDIDA', '2026-12-28T11:00:00')) AS v (folio, sala, estado, inicio)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        """;
}
