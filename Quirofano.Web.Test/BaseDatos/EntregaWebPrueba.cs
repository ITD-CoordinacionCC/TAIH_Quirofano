namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de entrega a recuperación (QX-13), cada escenario con la suya.</summary>
public static class EntregaWebPrueba
{
    public const string Sala = "SALA-WE13";

    /// <summary>Terminada: se entrega desde la página.</summary>
    public const string ParaEntregar = "QX-W-1301";

    /// <summary>Terminada: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-1302";

    /// <summary>En curso: todavía no se puede entregar.</summary>
    public const string EnCurso = "QX-W-1303";

    public const string CirculanteUuid = "0193a5b0-0000-7000-8000-00000000e131";
    public const string NombreCirculante = "Circulante web de la entrega";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de la entrega', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaEntregar}'), ('{SinCambios}'), ('{EnCurso}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, folio_reserva_cama)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour', 'PH-RC-' || v.folio
        FROM (VALUES ('{ParaEntregar}', 'TERMINADA', '2026-12-09T08:00:00'),
                     ('{SinCambios}', 'TERMINADA', '2026-12-09T09:00:00'),
                     ('{EnCurso}', 'EN_CURSO', '2026-12-09T10:00:00')) AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{CirculanteUuid}', 'CIRCULANTE', '{NombreCirculante}'
        FROM cirugias c
        WHERE c.folio LIKE 'QX-W-13%';
        """;
}
