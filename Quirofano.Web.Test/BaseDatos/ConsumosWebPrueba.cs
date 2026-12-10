namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de consumos (QX-10), cada escenario con la suya.</summary>
public static class ConsumosWebPrueba
{
    public const string Sala = "SALA-WC10";

    /// <summary>En curso: se registra material desde la página.</summary>
    public const string Material = "QX-W-1001";

    /// <summary>Terminada: se registra una unidad de sangre desde la página.</summary>
    public const string Sangre = "QX-W-1002";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-1003";

    public const string EnPreparacion = "QX-W-1004";

    public const string CirculanteUuid = "0193a5b0-0000-7000-8000-00000000a101";
    public const string NombreCirculante = "Circulante web de consumos";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de consumos', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Apendicitis aguda', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Material}'), ('{Sangre}'), ('{SinCambios}'), ('{EnPreparacion}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{Material}', 'EN_CURSO', '2026-12-09T08:00:00'), ('{Sangre}', 'TERMINADA', '2026-12-09T10:00:00'),
                     ('{SinCambios}', 'EN_CURSO', '2026-12-09T12:00:00'), ('{EnPreparacion}', 'EN_PREPARACION', '2026-12-09T14:00:00'))
            AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{CirculanteUuid}', 'CIRCULANTE', '{NombreCirculante}'
        FROM cirugias c
        WHERE c.folio LIKE 'QX-W-10%';
        """;
}
