namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de sangre urgente (QX-11), cada escenario con la suya.</summary>
public static class SangreWebPrueba
{
    public const string Sala = "SALA-WS11";

    /// <summary>En curso, con reserva: se pide desde la página.</summary>
    public const string ParaPedir = "QX-W-1101";

    /// <summary>En curso, con reserva: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-1102";

    /// <summary>En curso, sin reserva.</summary>
    public const string SinReserva = "QX-W-1103";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de la sangre', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'URGENTE', v.reserva IS NOT NULL, CASE WHEN v.reserva IS NULL THEN NULL ELSE 'ERITROCITOS' END,
               CASE WHEN v.reserva IS NULL THEN NULL ELSE 2 END, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaPedir}', 'SOL-{ParaPedir}'), ('{SinCambios}', 'SOL-{SinCambios}'), ('{SinReserva}', NULL)) AS v (folio, reserva)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, folio_banco_sangre)
        SELECT v.folio, sa.id, 'EN_CURSO', so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour', v.reserva
        FROM (VALUES ('{ParaPedir}', '2026-12-11T08:00:00', 'SOL-{ParaPedir}'),
                     ('{SinCambios}', '2026-12-11T10:00:00', 'SOL-{SinCambios}'),
                     ('{SinReserva}', '2026-12-11T12:00:00', NULL)) AS v (folio, inicio, reserva)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        """;
}
