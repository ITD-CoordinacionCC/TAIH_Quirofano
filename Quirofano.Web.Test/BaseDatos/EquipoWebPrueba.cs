namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página del equipo quirúrgico (QX-05), cada escenario con la suya.</summary>
public static class EquipoWebPrueba
{
    public const string Sala = "SALA-W05";

    /// <summary>Programada, sin equipo: se asigna desde la página.</summary>
    public const string ParaAsignar = "QX-W-0501";

    /// <summary>Programada, sin equipo: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-0502";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web del equipo', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K80.1',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaAsignar}'), ('{SinCambios}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, 'PROGRAMADA', so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{ParaAsignar}', '2026-12-21T09:00:00'), ('{SinCambios}', '2026-12-21T10:00:00')) AS v (folio, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        """;
}
