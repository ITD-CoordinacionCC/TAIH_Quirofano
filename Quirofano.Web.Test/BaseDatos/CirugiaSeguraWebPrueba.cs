namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de cirugía segura (QX-07), cada escenario con la suya.</summary>
public static class CirugiaSeguraWebPrueba
{
    public const string Sala = "SALA-W07";

    /// <summary>En preparación, sin fases: se recorre la lista desde la página.</summary>
    public const string ParaFases = "QX-W-0701";

    /// <summary>En curso, con las tres fases y sin conteo: se cuenta y se termina.</summary>
    public const string ParaTerminar = "QX-W-0702";

    /// <summary>En preparación, sin fases: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-0703";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de cirugía segura', 'GENERAL', 'EN_USO');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K80.1',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaFases}'), ('{ParaTerminar}'), ('{SinCambios}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-11T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-11T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES ('{ParaFases}', 'EN_PREPARACION', 1), ('{ParaTerminar}', 'EN_CURSO', 2), ('{SinCambios}', 'EN_PREPARACION', 3))
            AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO fases_cirugia_segura (cirugia_id, fase, responsable, registrada_en)
        SELECT c.id, v.fase, 'prueba-web-semilla', '2026-12-10T01:00:00'
        FROM (VALUES ('ENTRADA'), ('PAUSA_QUIRURGICA'), ('SALIDA')) AS v (fase)
        JOIN cirugias c ON c.folio = '{ParaTerminar}';
        """;
}
