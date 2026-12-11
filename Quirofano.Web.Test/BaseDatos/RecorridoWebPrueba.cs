namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Una cirugía en el programa de "hoy" de las pruebas (2026-12-10 en la hora del hospital), para elegirla de la lista.</summary>
public static class RecorridoWebPrueba
{
    public const string Sala = "SALA-WR66";
    public const string DeHoy = "QX-W-6601";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web del recorrido', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-{DeHoy}', 'CE', 'REF-{DeHoy}', gen_random_uuid(), id, 'Apendicitis aguda', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM procedimientos WHERE clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT '{DeHoy}', sa.id, 'PROGRAMADA', so.id, '2026-12-10T22:00:00', '2026-12-10T23:00:00'
        FROM salas sa, solicitudes_cirugia so
        WHERE sa.clave_sala = '{Sala}' AND so.folio = 'QX-SOL-{DeHoy}';
        """;
}
