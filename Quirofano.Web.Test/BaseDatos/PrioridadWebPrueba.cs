namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Emergencia de prueba de la Web (QX-21): SALA-WE21 ya tiene una electiva a la misma hora.</summary>
public static class PrioridadWebPrueba
{
    public const string Sala = "SALA-WE21";
    public const string Emergencia = "QX-SOL-W-2101";
    public const string Electiva = "QX-W-2102";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de emergencias', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT v.folio, 'URG', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8', v.tipo, false, v.estado,
               '2026-12-10T07:30:00'
        FROM (VALUES ('{Emergencia}', 'EMERGENCIA', 'SOLICITADA'), ('QX-SOL-W-2102', 'ELECTIVA', 'PROGRAMADA')) AS v (folio, tipo, estado)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT '{Electiva}', sa.id, 'PROGRAMADA', so.id, '2027-03-10T09:00:00', '2027-03-10T10:00:00'
        FROM salas sa, solicitudes_cirugia so
        WHERE sa.clave_sala = '{Sala}' AND so.folio = 'QX-SOL-W-2102';
        """;
}
