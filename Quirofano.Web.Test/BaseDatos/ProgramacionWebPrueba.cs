namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página para reprogramar, suspender o cancelar (QX-04), cada escenario con la suya.</summary>
public static class ProgramacionWebPrueba
{
    public const string Sala = "SALA-WP04";
    public const string OtraSala = "SALA-WQ04";

    /// <summary>Programada en <see cref="Sala"/> el 20 de diciembre de 08:00 a 09:00.</summary>
    public const string Reprogramar = "QX-W-0401";

    /// <summary>Programada, sin sangre pedida.</summary>
    public const string Suspender = "QX-W-0402";

    /// <summary>Suspendida: solo se cancela.</summary>
    public const string Cancelar = "QX-W-0403";

    /// <summary>Programada: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-0404";

    public const string EnCurso = "QX-W-0405";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{Sala}', 'Sala web de la programación', 'GENERAL', 'DISPONIBLE'),
            ('{OtraSala}', 'Otra sala web de la programación', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Reprogramar}'), ('{Suspender}'), ('{Cancelar}'), ('{SinCambios}'), ('{EnCurso}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{Reprogramar}', 'PROGRAMADA', '2026-12-20T08:00:00'),
                     ('{Suspender}', 'PROGRAMADA', '2026-12-20T10:00:00'),
                     ('{Cancelar}', 'SUSPENDIDA', '2026-12-20T10:00:00'),
                     ('{SinCambios}', 'PROGRAMADA', '2026-12-20T12:00:00'),
                     ('{EnCurso}', 'EN_CURSO', '2026-12-10T01:30:00')) AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        """;
}
